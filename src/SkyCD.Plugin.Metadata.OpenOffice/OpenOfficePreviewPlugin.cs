using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.OpenOffice.Models;
using SkyCD.Plugin.Metadata.OpenOffice.Parsing;

namespace SkyCD.Plugin.Metadata.OpenOffice;

/// <summary>
/// Publishes the preview picture an OpenDocument or legacy OpenOffice.org package embeds for browsing.
/// </summary>
/// <remarks>
/// OpenOffice and LibreOffice store the preview as <c>Thumbnails/thumbnail.png</c>, so the capability copies those
/// bytes instead of rendering anything. A package without a usable picture, a protected package and an
/// unreadable source all return an empty artifact list, which the host records as an explicit "no preview",
/// so the metadata capability's result is never put at risk by the preview.
/// </remarks>
public sealed class OpenOfficePreviewPlugin : IMetadataGatherer
{
    public string SourceId => OutputSchemaId;
    public string DisplayName => "OpenOffice Preview";
    public MetadataGatheringScope Scopes => MetadataGatheringScope.File;
    public bool IsSupported(MetadataTarget target, MetadataGatheringInput input,
        IDictionary<string, object> properties) => input.FileName is not null;

    Task<MetadataGatheringResult> IMetadataGatherer.GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, CancellationToken cancellationToken) =>
        Task.FromResult(MetadataGatheringResult.Skip(SourceId));

    private readonly OpenOfficePluginOptions options;

    public OpenOfficePreviewPlugin()
        : this(OpenOfficePluginOptions.Default)
    {
    }

    public OpenOfficePreviewPlugin(OpenOfficePluginOptions options)
    {
        this.options = options ?? throw new ArgumentNullException(nameof(options));
    }

    public string OutputSchemaId => OpenOfficeSchema.PreviewSchemaId;
    public int OutputSchemaVersion => OpenOfficeSchema.PreviewSchemaVersion;
    public IReadOnlyList<string> OutputPropertyKeys => OpenOfficeSchema.PreviewPropertyKeys;
    public IReadOnlyDictionary<string, string>? OutputUnits => null;
    public IReadOnlyList<string> SupportedExtensions => OpenOfficeSchema.Extensions;
    public IReadOnlyList<string> SupportedContentTypes => OpenOfficeSchema.ContentTypes;
    public int GatheringPriority => 0;
    public bool IsOptIn => false;

    public async Task<MetadataGatheringResult> GatherAsync(MetadataTarget target,
        IDictionary<string, object> properties, MetadataGatheringInput input, CancellationToken cancellationToken)
    {
        if (!IsSupported(target, input, properties))
            return MetadataGatheringResult.Skip(SourceId);

        byte[] data;
        try
        {
            data = await OpenOfficeSourceReader
                .ReadAllAsync(input, properties, options.MaxSourceBytes, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            // A source that cannot be read costs the preview, never the metadata the other capability publishes.
            return MetadataGatheringResult.Skip(SourceId);
        }

        cancellationToken.ThrowIfCancellationRequested();
        input.Progress?.Report(new MediaProgress(0.5));

        OpenOfficeThumbnail? thumbnail;
        try
        {
            thumbnail = OpenOfficeThumbnailReader.Read(data, options, cancellationToken);
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return MetadataGatheringResult.Skip(SourceId);
        }

        input.Progress?.Report(new MediaProgress(1));

        if (thumbnail is null)
            return MetadataGatheringResult.Skip(SourceId);

        properties[KnownPropertyKeys.Thumbnail] = new MediaPreviewArtifact(thumbnail.ContentType, thumbnail.Data);
        return MetadataGatheringResult.Success(SourceId);
    }
}
