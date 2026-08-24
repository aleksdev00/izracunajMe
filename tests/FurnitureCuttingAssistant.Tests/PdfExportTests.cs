using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Services;
using PdfSharp.Pdf.IO;

namespace FurnitureCuttingAssistant.Tests;

public sealed class PdfExportTests
{
    [Fact]
    public async Task ExportCreatesNonEmptyPdfFromExistingFinalList()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"pdf-{Guid.NewGuid():N}");
        try
        {
            var service = Service();
            var list = List();
            var path = await service.ExportAsync(list, Summary(list.ProjectId), Profile(), directory);
            Assert.True(File.Exists(path));
            Assert.True(new FileInfo(path).Length > 500);
            Assert.Equal("IzracunajMe_Kuhinja_Petrovic_2026-08-23.pdf", Path.GetFileName(path));
            using var document = PdfReader.Open(path, PdfDocumentOpenMode.Import);
            Assert.Equal("Krojna lista — Kuhinja Petrović", document.Info.Title);
            Assert.Equal("DC Forma — Petar Petrović", document.Info.Author);
            Assert.True(document.PageCount > 0);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task EmptyListIsRejected()
    {
        var empty = new FinalPartsList(Guid.NewGuid(), "Prazno", 0, 0, 0, []);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Service().ExportAsync(empty, Summary(empty.ProjectId), Profile(), Path.GetTempPath()));
    }

    [Fact]
    public async Task EmptyDocumentIdentityIsRejectedBeforePdfIsProduced()
    {
        var list = List();
        await Assert.ThrowsAsync<InvalidOperationException>(() => Service().ExportAsync(
            list, Summary(list.ProjectId), new DocumentProfile(string.Empty, PdfMeasurementUnit.Centimetres), Path.GetTempPath()));
    }

    [Theory]
    [InlineData("Kuhinja Petrović", "IzracunajMe_Kuhinja_Petrovic_2026-08-23.pdf")]
    [InlineData("  Moj / projekat  ", "IzracunajMe_Moj___projekat_2026-08-23.pdf")]
    public void FileNameIsSafeAndMeaningful(string project, string expected) =>
        Assert.Equal(expected, PdfExportService.CreateSafeFileName(project, new DateTimeOffset(2026, 8, 23, 10, 0, 0, TimeSpan.Zero)));

    [Fact]
    public void SourceModelPreservesGroupingPartQuantityDimensionsAndExactEdges()
    {
        var list = List(); var group = Assert.Single(list.MaterialGroups); var part = Assert.Single(group.Parts);
        Assert.Equal("K110SM Bela", group.MaterialName);
        Assert.Equal((564m, 280m, 2), (part.Length, part.Width, part.Quantity));
        Assert.Equal([EdgeSide.Top, EdgeSide.Right], part.EdgeBands.Select(x => x.Side));
        Assert.Equal(["ABS Bela 0,8", "ABS Bela 2"], part.EdgeBands.Select(x => x.EdgeBandName));
    }

    [Theory]
    [InlineData(600, PdfMeasurementUnit.Centimetres, "60")]
    [InlineData(601, PdfMeasurementUnit.Centimetres, "60,1")]
    [InlineData(782, PdfMeasurementUnit.Centimetres, "78,2")]
    [InlineData(510, PdfMeasurementUnit.Centimetres, "51")]
    [InlineData(600, PdfMeasurementUnit.Millimetres, "600")]
    [InlineData(601, PdfMeasurementUnit.Millimetres, "601")]
    [InlineData(600.25, PdfMeasurementUnit.Millimetres, "600,25")]
    [InlineData(600.25, PdfMeasurementUnit.Centimetres, "60,025")]
    public void DimensionFormattingIsPresentationOnly(decimal stored, PdfMeasurementUnit unit, string expected) =>
        Assert.Equal(expected, PdfExportService.FormatDimension(stored, unit));

    [Fact]
    public async Task LargeWorkshopListCreatesMultipleValidPagesWithFooterMechanism()
    {
        var directory = Path.Combine(Path.GetTempPath(), $"pdf-multi-{Guid.NewGuid():N}");
        try
        {
            var seed = List(); var group = seed.MaterialGroups.Single();
            var parts = Enumerable.Range(1, 55).Select(i => group.Parts[0] with { PartId = Guid.NewGuid(), PartName = $"Deo {i} čćžšđ", Length = 600 + i }).ToArray();
            var list = seed with { DistinctPartCount = parts.Length, TotalPieceCount = parts.Sum(x => x.Quantity), MaterialGroups = [group with { Parts = parts }] };
            var path = await Service().ExportAsync(list, Summary(list.ProjectId, parts.Length * 2), Profile(), directory);
            using var document = PdfReader.Open(path, PdfDocumentOpenMode.Import);
            Assert.True(document.PageCount > 1); Assert.True(new FileInfo(path).Length > 1000);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    private static PdfExportService Service() => new(
        _ => File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "OpenSans-Regular.ttf")),
        new FixedTimeProvider(new DateTimeOffset(2026, 8, 23, 12, 30, 0, TimeSpan.FromHours(2))));

    private static FinalPartsList List()
    {
        var material = Guid.NewGuid(); var element = Guid.NewGuid(); var part = Guid.NewGuid();
        return new(Guid.NewGuid(), "Kuhinja Petrović", 1, 1, 2,
        [new(material, "K110SM Bela", "K110SM", MaterialType.Chipboard, 18,
        [new(part, element, "V1 — Viseći element", "Stranica", 2, 564, 280,
        [new(EdgeSide.Top, Guid.NewGuid(), "ABS Bela 0,8", null, EdgeBandType.Abs, 0.8m), new(EdgeSide.Right, Guid.NewGuid(), "ABS Bela 2", null, EdgeBandType.Abs, 2)])])],
        "Okov pripremiti posebno — čćžšđ.");
    }

    private static DocumentProfile Profile() => new("DC Forma — Petar Petrović", PdfMeasurementUnit.Centimetres);
    private static ProjectProductionSummary Summary(Guid projectId, int pieces = 2) => new(projectId,
        [new(Guid.NewGuid(), "K110SM Bela", 18, 1, pieces, 0.31584m)],
        [new(Guid.NewGuid(), "ABS Bela 0,8", 0.8m, 1.128m), new(Guid.NewGuid(), "ABS Bela 2", 2, 0.56m)]);

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now.ToUniversalTime(); public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(2), "test", "test"); }
}
