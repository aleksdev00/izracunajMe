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
            var path = await service.ExportAsync(List(), directory);
            Assert.True(File.Exists(path));
            Assert.True(new FileInfo(path).Length > 500);
            Assert.Equal("IzracunajMe_Kuhinja_Petrovic_2026-08-23.pdf", Path.GetFileName(path));
            using var document = PdfReader.Open(path, PdfDocumentOpenMode.Import);
            Assert.Equal("Izračunaj me — Kuhinja Petrović", document.Info.Title);
            Assert.True(document.PageCount > 0);
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }

    [Fact]
    public async Task EmptyListIsRejected()
    {
        var empty = new FinalPartsList(Guid.NewGuid(), "Prazno", 0, 0, 0, []);
        await Assert.ThrowsAsync<InvalidOperationException>(() => Service().ExportAsync(empty, Path.GetTempPath()));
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

    private static PdfExportService Service() => new(
        _ => File.ReadAllBytesAsync(Path.Combine(AppContext.BaseDirectory, "OpenSans-Regular.ttf")),
        new FixedTimeProvider(new DateTimeOffset(2026, 8, 23, 12, 30, 0, TimeSpan.FromHours(2))));

    private static FinalPartsList List()
    {
        var material = Guid.NewGuid(); var element = Guid.NewGuid(); var part = Guid.NewGuid();
        return new(Guid.NewGuid(), "Kuhinja Petrović", 1, 1, 2,
        [new(material, "K110SM Bela", "K110SM", MaterialType.Chipboard, 18,
        [new(part, element, "V1 — Viseći element", "Stranica", 2, 564, 280,
        [new(EdgeSide.Top, Guid.NewGuid(), "ABS Bela 0,8", null, EdgeBandType.Abs, 0.8m), new(EdgeSide.Right, Guid.NewGuid(), "ABS Bela 2", null, EdgeBandType.Abs, 2)])])]);
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider { public override DateTimeOffset GetUtcNow() => now.ToUniversalTime(); public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(2), "test", "test"); }
}
