using SkyCD.SDK.Capabilities.Properties;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SkyCD.SDK.Capabilities.Media;
using SkyCD.Plugin.Metadata.OpenOffice.Exceptions;
using Xunit;
using SkyCD.Plugin.Metadata.OpenOffice.Models;
using SkyCD.TestSupport;

namespace SkyCD.Plugin.Metadata.OpenOffice.Tests;

public class OpenOfficeMetadataPluginTests
{
    [Fact]
    public void Descriptor_ClaimsOpenOfficePackagesAndAVersionedSchema()
    {
        var descriptor = new OpenOfficeMetadataPlugin();

        Assert.Contains(".odt", descriptor.SupportedExtensions);
        Assert.Contains(".ods", descriptor.SupportedExtensions);
        Assert.Contains(".odp", descriptor.SupportedExtensions);
        Assert.Contains(".sxw", descriptor.SupportedExtensions);
        Assert.DoesNotContain(".otf", descriptor.SupportedExtensions);
        Assert.DoesNotContain(".otc", descriptor.SupportedExtensions);
        Assert.Contains("application/vnd.oasis.opendocument.text", descriptor.SupportedContentTypes);
        Assert.Contains("application/vnd.sun.xml.writer", descriptor.SupportedContentTypes);
        Assert.Equal(OpenOfficeSchema.MetadataSchemaId, descriptor.OutputSchemaId);
        Assert.Equal(1, descriptor.OutputSchemaVersion);
    }

    [Fact]
    public async Task FullMetadata_IsPublishedFieldByField()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument());

        Assert.Equal("odf", Text(result, OpenOfficeSchema.Container));
        Assert.Equal("text", Text(result, OpenOfficeSchema.DocumentType));
        Assert.Equal("1.2", Text(result, OpenOfficeSchema.FormatVersion));
        Assert.False(Boolean(result, OpenOfficeSchema.IsEncrypted));
        Assert.Equal("Annual Report", Text(result, OpenOfficeSchema.Title));
        Assert.Equal("Budget", Text(result, OpenOfficeSchema.Subject));
        Assert.Equal("Line one\nLine two", Text(result, OpenOfficeSchema.Description));
        Assert.Equal("A. Writer", Text(result, OpenOfficeSchema.Author));
        Assert.Equal("Initial Writer", Text(result, OpenOfficeSchema.InitialCreator));
        Assert.Equal("finance, annual", Text(result, OpenOfficeSchema.Keywords));
        Assert.Equal("LibreOffice/7.6.4.1", Text(result, OpenOfficeSchema.Generator));
        Assert.Equal("en-GB", Text(result, OpenOfficeSchema.Language));
        Assert.Equal("Internal use only", Text(result, OpenOfficeSchema.Rights));
        Assert.Equal("SkyCD Publishing", Text(result, OpenOfficeSchema.Publisher));
        Assert.Equal("Editor", Text(result, OpenOfficeSchema.Contributor));
        Assert.Equal("DOC-2024-17", Text(result, OpenOfficeSchema.Identifier));
        Assert.Equal("Intranet", Text(result, OpenOfficeSchema.Source));
        Assert.Equal("Series A", Text(result, OpenOfficeSchema.Relation));
        Assert.Equal("2024", Text(result, OpenOfficeSchema.Coverage));
        Assert.Equal("Report", Text(result, OpenOfficeSchema.Type));
        Assert.Equal("application/vnd.oasis.opendocument.text", Text(result, OpenOfficeSchema.Format));

        // The template's nested date must not be merged into its name.
        Assert.Equal("Report template", Text(result, OpenOfficeSchema.Template));
        Assert.Equal("Print Office", Text(result, OpenOfficeSchema.PrintedBy));

        Assert.Equal(new DateTimeOffset(2024, 3, 1, 12, 30, 15, TimeSpan.Zero),
            Timestamp(result, OpenOfficeSchema.CreatedAt));
        Assert.Equal(new DateTimeOffset(2024, 6, 4, 8, 9, 10, TimeSpan.FromHours(2)),
            Timestamp(result, OpenOfficeSchema.ModifiedAt));

        // The stored print date carries no offset; it is published as a nominal zero-offset time.
        Assert.Equal(new DateTimeOffset(2024, 7, 5, 10, 11, 12, TimeSpan.Zero),
            Timestamp(result, OpenOfficeSchema.PrintedAt));

        Assert.Equal(7L, Integer(result, OpenOfficeSchema.EditingCycles));
        Assert.Equal(150L, Integer(result, OpenOfficeSchema.EditingTimeMinutes));
        Assert.Equal(10L, Integer(result, OpenOfficeSchema.PageCount));
        Assert.Equal(2L, Integer(result, OpenOfficeSchema.TableCount));
        Assert.Equal(3L, Integer(result, OpenOfficeSchema.ImageCount));
        Assert.Equal(4L, Integer(result, OpenOfficeSchema.ObjectCount));
        Assert.Equal(55L, Integer(result, OpenOfficeSchema.ParagraphCount));
        Assert.Equal(1200L, Integer(result, OpenOfficeSchema.WordCount));
        Assert.Equal(7000L, Integer(result, OpenOfficeSchema.CharacterCount));
        Assert.Equal(0L, Integer(result, OpenOfficeSchema.CellCount));
        Assert.Equal(0L, Integer(result, OpenOfficeSchema.SheetCount));

        AssertSchemaConformance(result);
    }

    [Fact]
    public async Task LegacyOpenOfficePackage_UsesItsNamespacesAndGeneration()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.LegacyDocument(), ".sxw",
            OpenOfficeFixtures.LegacyWriterContentType);

        Assert.Equal("openoffice", Text(result, OpenOfficeSchema.Container));
        Assert.Equal("text", Text(result, OpenOfficeSchema.DocumentType));
        Assert.Equal("1.0", Text(result, OpenOfficeSchema.FormatVersion));
        Assert.False(Boolean(result, OpenOfficeSchema.IsEncrypted));
        Assert.Equal("Legacy Report", Text(result, OpenOfficeSchema.Title));
        Assert.Equal("A. Writer", Text(result, OpenOfficeSchema.Author));
        Assert.Equal(150L, Integer(result, OpenOfficeSchema.EditingTimeMinutes));
        Assert.Equal(new DateTimeOffset(2024, 3, 1, 12, 30, 15, TimeSpan.Zero),
            Timestamp(result, OpenOfficeSchema.CreatedAt));
        AssertSchemaConformance(result);
    }

    [Fact]
    public async Task SpreadsheetContentType_DeterminesTheDocumentType()
    {
        var result = await ExtractAsync(
            OpenOfficeFixtures.OdfDocument(contentType: OpenOfficeFixtures.OdfSpreadsheetContentType),
            ".ods", OpenOfficeFixtures.OdfSpreadsheetContentType);

        Assert.Equal("spreadsheet", Text(result, OpenOfficeSchema.DocumentType));
        Assert.Equal("odf", Text(result, OpenOfficeSchema.Container));
    }

    [Fact]
    public async Task PackageWithoutMetadata_PublishesContainerFactsOnly()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(includeMetadata: false));

        Assert.Equal("odf", Text(result, OpenOfficeSchema.Container));
        Assert.Equal("text", Text(result, OpenOfficeSchema.DocumentType));
        Assert.False(Boolean(result, OpenOfficeSchema.IsEncrypted));
        Assert.Equal(3, result.Count);
        Assert.Null(Text(result, OpenOfficeSchema.Title));
        Assert.Null(Text(result, OpenOfficeSchema.FormatVersion));
        AssertSchemaConformance(result);
    }

    [Fact]
    public async Task MissingMimeType_FallsBackToTheExtension()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(includeMimeType: false));

        Assert.Equal("odf", Text(result, OpenOfficeSchema.Container));
        Assert.Equal("text", Text(result, OpenOfficeSchema.DocumentType));
        Assert.Equal("Annual Report", Text(result, OpenOfficeSchema.Title));
    }

    [Fact]
    public async Task EmptyMetadataElement_IsTreatedAsMissingMetadata()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(OpenOfficeFixtures.OdfMetadata(string.Empty)));

        Assert.Equal("odf", Text(result, OpenOfficeSchema.Container));
        Assert.Equal("1.2", Text(result, OpenOfficeSchema.FormatVersion));
        Assert.Equal(4, result.Count);
        Assert.Null(Text(result, OpenOfficeSchema.Title));
        AssertSchemaConformance(result);
    }

    [Fact]
    public async Task BlankAndInvalidValues_AreOmittedRatherThanGuessed()
    {
        const string body = """
            <dc:title>   </dc:title>
            <dc:subject>First</dc:subject>
            <dc:subject>Second</dc:subject>
            <dc:date>not-a-date</dc:date>
            <meta:creation-date>2024-13-45T99:99:99Z</meta:creation-date>
            <meta:editing-cycles>-2</meta:editing-cycles>
            <meta:editing-duration>nonsense</meta:editing-duration>
            <meta:document-statistic meta:page-count="-1" meta:word-count="abc" meta:character-count="42"/>
            """;

        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(OpenOfficeFixtures.OdfMetadata(body)));

        Assert.Null(Text(result, OpenOfficeSchema.Title));
        Assert.Equal("First", Text(result, OpenOfficeSchema.Subject));
        Assert.Null(Timestamp(result, OpenOfficeSchema.ModifiedAt));
        Assert.Null(Timestamp(result, OpenOfficeSchema.CreatedAt));
        Assert.Null(Integer(result, OpenOfficeSchema.EditingCycles));
        Assert.Null(Integer(result, OpenOfficeSchema.EditingTimeMinutes));
        Assert.Null(Integer(result, OpenOfficeSchema.PageCount));
        Assert.Null(Integer(result, OpenOfficeSchema.WordCount));
        Assert.Equal(42L, Integer(result, OpenOfficeSchema.CharacterCount));
        AssertSchemaConformance(result);
    }

    [Fact]
    public async Task RepeatedField_FirstNonBlankValueWins()
    {
        const string body = """
            <dc:title>   </dc:title>
            <dc:title>Second</dc:title>
            <dc:title>Third</dc:title>
            """;

        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(OpenOfficeFixtures.OdfMetadata(body)));

        Assert.Equal("Second", Text(result, OpenOfficeSchema.Title));
    }

    [Fact]
    public async Task DurationWithoutMinutes_IsPublishedAsZero()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(
            OpenOfficeFixtures.OdfMetadata("<meta:editing-duration>PT45S</meta:editing-duration>")));

        Assert.Equal(0L, Integer(result, OpenOfficeSchema.EditingTimeMinutes));
    }

    [Fact]
    public async Task PredefinedEntities_AreDecoded()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(
            OpenOfficeFixtures.OdfMetadata("<dc:title>Research &amp; Development</dc:title>")));

        Assert.Equal("Research & Development", Text(result, OpenOfficeSchema.Title));
    }

    [Fact]
    public async Task PlainManifest_KeepsThePackageUnencrypted()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(manifestXml: OpenOfficeFixtures.Manifest(false)));

        Assert.False(Boolean(result, OpenOfficeSchema.IsEncrypted));
        Assert.Equal("Annual Report", Text(result, OpenOfficeSchema.Title));
    }

    [Fact]
    public async Task EncryptedManifestWithReadableMetadata_MarksThePackage()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(manifestXml: OpenOfficeFixtures.Manifest(true)));

        Assert.True(Boolean(result, OpenOfficeSchema.IsEncrypted));
        Assert.Equal("Annual Report", Text(result, OpenOfficeSchema.Title));
    }

    [Fact]
    public async Task DamagedManifest_DoesNotSuppressReadableMetadata()
    {
        var result = await ExtractAsync(OpenOfficeFixtures.OdfDocument(manifestXml: "<manifest:manifest"));

        Assert.False(Boolean(result, OpenOfficeSchema.IsEncrypted));
        Assert.Equal("Annual Report", Text(result, OpenOfficeSchema.Title));
    }

    [Fact]
    public async Task EncryptedPackageWithoutReadableMetadata_ReportsAuthenticationRequired()
    {
        var document = OpenOfficeFixtures.OdfDocument(
            includeMetadata: false,
            manifestXml: OpenOfficeFixtures.Manifest(true));

        await Assert.ThrowsAnyAsync<OpenOfficeAuthenticationRequiredException>(() => ExtractAsync(document));
    }

    [Fact]
    public async Task EncryptedPackageWithDamagedMetadata_ReportsAuthenticationRequired()
    {
        var document = OpenOfficeFixtures.OdfDocument(
            OpenOfficeFixtures.TruncatedMetadata(),
            manifestXml: OpenOfficeFixtures.Manifest(true));

        await Assert.ThrowsAnyAsync<OpenOfficeAuthenticationRequiredException>(() => ExtractAsync(document));
    }

    [Fact]
    public async Task MetadataWithoutTheExpectedRoot_IsRejectedAsUnreadable()
    {
        var document = OpenOfficeFixtures.OdfDocument(
            OpenOfficeFixtures.MetadataWithoutRoot("<dc:title>Odd</dc:title>"));

        await Assert.ThrowsAnyAsync<OpenOfficeDecodeException>(() => ExtractAsync(document));
    }

    [Fact]
    public async Task MalformedMetadata_IsRejectedAsUnreadable()
    {
        var document = OpenOfficeFixtures.OdfDocument(OpenOfficeFixtures.TruncatedMetadata());

        await Assert.ThrowsAnyAsync<OpenOfficeDecodeException>(() => ExtractAsync(document));
    }

    [Fact]
    public async Task ExternalEntity_IsRejectedWithoutBeingResolved()
    {
        var document = OpenOfficeFixtures.OdfDocument(OpenOfficeFixtures.ExternalEntityMetadata());

        await Assert.ThrowsAnyAsync<OpenOfficeDecodeException>(() => ExtractAsync(document));
    }

    [Fact]
    public async Task EmptySource_IsRejectedAsUnreadable()
    {
        await Assert.ThrowsAnyAsync<OpenOfficeDecodeException>(() => ExtractAsync([]));
    }

    [Fact]
    public async Task NonZipSource_IsRejectedAsUnreadable()
    {
        await Assert.ThrowsAnyAsync<OpenOfficeDecodeException>(() => ExtractAsync(OpenOfficeFixtures.NotAZip()));
    }

    [Fact]
    public async Task TruncatedPackage_IsRejectedAsUnreadable()
    {
        var document = OpenOfficeFixtures.Truncated(OpenOfficeFixtures.OdfDocument());

        await Assert.ThrowsAnyAsync<OpenOfficeDecodeException>(() => ExtractAsync(document));
    }

    [Fact]
    public async Task OversizedSource_IsRejectedBeforeAnyRead()
    {
        var document = OpenOfficeFixtures.OdfDocument();
        var source = new ByteArrayMetadataStream(document);

        var exception = await Assert.ThrowsAsync<OpenOfficeSourceTooLargeException>(() =>
            OpenOfficeMetadataPluginTests.GatherAsync(new OpenOfficeMetadataPlugin(new OpenOfficePluginOptions(maxSourceBytes: 100)), ".odt", null, source, null, CancellationToken.None));

        Assert.Contains(document.Length.ToString(), exception.Message, StringComparison.Ordinal);
        Assert.Equal(0, source.ChargedBytes);
        Assert.Equal(0, source.ReadCount);
    }

    [Fact]
    public async Task OversizedMetadata_IsSkippedAndContainerFactsStand()
    {
        var metadata = OpenOfficeFixtures.OdfMetadata(
            $"<dc:title>{new string('x', 2048)}</dc:title>");
        var document = OpenOfficeFixtures.OdfDocument(metadata);

        var result = await ExtractAsync(document, options: new OpenOfficePluginOptions(maxMetadataBytes: 256));

        Assert.Equal("odf", Text(result, OpenOfficeSchema.Container));
        Assert.Equal("text", Text(result, OpenOfficeSchema.DocumentType));
        Assert.False(Boolean(result, OpenOfficeSchema.IsEncrypted));
        Assert.Equal(3, result.Count);
        Assert.Null(Text(result, OpenOfficeSchema.Title));
        AssertSchemaConformance(result);
    }

    [Fact]
    public async Task Cancellation_BeforeReading_ChargesNothing()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        var document = OpenOfficeFixtures.OdfDocument();
        var source = new ByteArrayMetadataStream(document);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            OpenOfficeMetadataPluginTests.GatherAsync(new OpenOfficeMetadataPlugin(), ".odt", null, source, null, cancellation.Token));

        Assert.Equal(0, source.ChargedBytes);
        Assert.Equal(0, source.ReadCount);
    }

    [Fact]
    public async Task Source_IsReadOnceAndChargedExactlyOnce()
    {
        var document = OpenOfficeFixtures.OdfDocument();
        var source = new ByteArrayMetadataStream(document);

        await OpenOfficeMetadataPluginTests.GatherAsync(new OpenOfficeMetadataPlugin(), ".odt", null, source, null, CancellationToken.None);

        Assert.Equal(document.Length, source.ChargedBytes);
        Assert.Equal(1, source.ReadCount);
    }

    [Fact]
    public async Task Progress_ReportsCompletion()
    {
        var progress = new CollectingProgress();
        var document = OpenOfficeFixtures.OdfDocument();
        var source = new ByteArrayMetadataStream(document);

        await OpenOfficeMetadataPluginTests.GatherAsync(new OpenOfficeMetadataPlugin(), ".odt", null, source, progress, CancellationToken.None);

        Assert.NotEmpty(progress.Reports);
        Assert.Equal(1, progress.Reports[^1]);
    }

    private static async Task<Dictionary<string, object>> ExtractAsync(
        byte[] document,
        string extension = ".odt",
        string? contentType = null,
        OpenOfficePluginOptions? options = null)
    {
        var source = new ByteArrayMetadataStream(document);
        var plugin = options is null ? new OpenOfficeMetadataPlugin() : new OpenOfficeMetadataPlugin(options);
        return await OpenOfficeMetadataPluginTests.GatherAsync(plugin, extension, contentType, source, null, CancellationToken.None);
    }

    private static string? Text(Dictionary<string, object> result, string key) =>
        result.GetValueOrDefault(key) as string;

    private static bool? Boolean(Dictionary<string, object> result, string key) =>
        result.GetValueOrDefault(key) as bool?;

    private static long? Integer(Dictionary<string, object> result, string key) =>
        result.TryGetValue(key, out var value) ? Convert.ToInt64(value) : null;

    private static DateTimeOffset? Timestamp(Dictionary<string, object> result, string key) =>
        result.GetValueOrDefault(key) as DateTimeOffset?;

    private static void AssertSchemaConformance(Dictionary<string, object> result)
    {
        var fields = new OpenOfficeMetadataPlugin().OutputPropertyKeys
            .ToHashSet(StringComparer.Ordinal);

        Assert.All(result.Keys, key => Assert.True(fields.Contains(key), $"Unknown key {key}."));
    }

    internal static async Task<Dictionary<string, object>> GatherAsync(IMetadataGatherer gatherer, string extension,
        string? contentType, ByteArrayMetadataStream source, IProgress<MediaProgress>? progress, CancellationToken token)
    {
        using (source)
        using (var input = new MetadataGatheringInput("fixture" + extension, source) { Progress = progress })
        {
            var properties = new Dictionary<string, object>();
            if (contentType is not null) properties[KnownPropertyKeys.MimeType] = contentType;
            await gatherer.GatherAsync(MetadataTarget.FilePath("fixture" + extension), properties, input, token);
            properties.Remove(KnownPropertyKeys.MimeType);
            return properties;
        }
    }

    internal static async Task<MediaPreviewArtifact?> GetPreviewAsync(OpenOfficePreviewPlugin gatherer,
        string extension, string? contentType, ByteArrayMetadataStream source, IProgress<MediaProgress>? progress,
        CancellationToken token)
    {
        var properties = await GatherAsync(gatherer, extension, contentType, source, progress, token);
        return properties.GetValueOrDefault(KnownPropertyKeys.Thumbnail) as MediaPreviewArtifact;
    }

    private sealed class CollectingProgress : IProgress<MediaProgress>
    {
        public List<double> Reports { get; } = [];

        public void Report(MediaProgress value) => Reports.Add(value.Fraction);
    }
}
