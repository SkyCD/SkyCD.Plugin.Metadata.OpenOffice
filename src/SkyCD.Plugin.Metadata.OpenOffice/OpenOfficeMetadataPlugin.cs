using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.OpenOffice.Exceptions;
using SkyCD.Plugin.Metadata.OpenOffice.Models;
using SkyCD.Plugin.Metadata.OpenOffice.Parsing;

namespace SkyCD.Plugin.Metadata.OpenOffice;

/// <summary>
/// Extracts document metadata from OpenDocument and legacy OpenOffice.org packages without altering them.
/// </summary>
/// <remarks>
/// The plugin holds bytes through the host's bounded source, never a path, so nothing in a package can make
/// it open another file. It reads the declared MIME type, the package manifest and <c>meta.xml</c> only; the
/// manifest is used to distinguish an encrypted package from a damaged one, and no credential is ever
/// requested, guessed, stored or used. Fields the package does not carry are omitted rather than published
/// as empty strings, so "unknown" stays distinguishable from "none".
/// </remarks>
public sealed class OpenOfficeMetadataPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "Open Office Metadata";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private const int MaxContentTypeBytes = 4096;

    private readonly OpenOfficePluginOptions options;

    public OpenOfficeMetadataPlugin()
        : this(OpenOfficePluginOptions.Default)
    {
    }

    public OpenOfficeMetadataPlugin(OpenOfficePluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public string OutputSchemaId => OpenOfficeSchema.MetadataSchemaId;
    public int OutputSchemaVersion => OpenOfficeSchema.MetadataSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => OpenOfficeSchema.MetadataPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => OpenOfficeSchema.MetadataUnits;
    public IReadOnlyList<string> SupportedExtensions => OpenOfficeSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => OpenOfficeSchema.ContentTypes;
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
            return MetadataGatheringResult.Skip(SourceId);

        try
        {
            var data = await OpenOfficeSourceReader
                .ReadAllAsync(input, properties, options.MaxSourceBytes, cancellationToken)
                .ConfigureAwait(false);
            input.Progress?.Report(new MediaProgress(0.3));

            using var package = OpenOfficePackage.Open(data, options);
            cancellationToken.ThrowIfCancellationRequested();

            var contentType = package.TryReadContentType(MaxContentTypeBytes);
            var encrypted = package.DeclaresEncryption(options.MaxMetadataBytes);
            var metadataBytes = package.TryReadMetadata(options.MaxMetadataBytes);
            input.Progress?.Report(new MediaProgress(0.6));

            var metadata = ReadMetadata(metadataBytes, encrypted, cancellationToken);
            input.Progress?.Report(new MediaProgress(0.9));

            WriteProperties(properties, input.FileExtension, contentType, encrypted, metadata);
            input.Progress?.Report(new MediaProgress(1));
            return MetadataGatheringResult.Success(SourceId);
        }
        catch (Exception exception) when (exception is OpenOfficeDecodeException
                                              or OpenOfficeAuthenticationRequiredException
                                              or OpenOfficeSourceTooLargeException
                                              or OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new OpenOfficeDocumentParseException(exception);
        }
    }

    private static OpenOfficeMetadata? ReadMetadata(
        byte[]? metadataBytes,
        bool encrypted,
        CancellationToken cancellationToken)
    {
        if (metadataBytes is null)
        {
            // A readable manifest that declares encryption and no readable metadata is a protected package;
            // an ordinary package without meta.xml still publishes the container facts below.
            if (encrypted)
            {
                throw new OpenOfficeEncryptedMetadataException();
            }

            return null;
        }

        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            return OpenOfficeMetaReader.Read(metadataBytes, metadataBytes.Length);
        }
        catch (OpenOfficeDecodeException exception) when (encrypted)
        {
            throw new OpenOfficeEncryptedMetadataReadException(exception);
        }
    }

    private static void WriteProperties(
        IDictionary<string, object> properties,
        string? extension,
        string? contentType,
        bool encrypted,
        OpenOfficeMetadata? metadata)
    {
        AddText(properties, OpenOfficeSchema.Container,
            OpenOfficeDocumentTypes.ResolveContainer(contentType, extension is null ? null : "." + extension));
        AddText(properties, OpenOfficeSchema.DocumentType,
            OpenOfficeDocumentTypes.ResolveDocumentType(contentType, extension is null ? null : "." + extension));
        AddText(properties, OpenOfficeSchema.FormatVersion, metadata?.FormatVersion);
        properties[OpenOfficeSchema.IsEncrypted] = encrypted;

        if (metadata is not null)
        {
            foreach (var (key, value) in metadata.Values)
                properties[key] = value;
        }

    }

    private static void AddText(IDictionary<string, object> properties, string key, string? text)
    {
        if (!string.IsNullOrWhiteSpace(text))
        {
            properties[key] = text.Trim();
        }
    }
}
