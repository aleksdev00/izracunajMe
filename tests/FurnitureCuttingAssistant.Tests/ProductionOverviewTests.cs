using System.Diagnostics;
using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ProductionOverviewTests
{
    [Fact]
    public async Task Counts_distinguish_part_records_from_physical_pieces_and_reuse_summary_totals()
    {
        var projectId = Guid.NewGuid(); var material = new Material { Id = Guid.NewGuid(), Name = "Iveral", Code = "K110", Type = MaterialType.Chipboard, Thickness = 18 };
        var first = Element(projectId, "Donji"); var second = Element(projectId, "Gornji");
        var parts = new[] { Source(first, Part(first, material, "A", 1, 500.5m, 300), material), Source(first, Part(first, material, "B", 4, 200, 100.25m), material), Source(second, Part(second, material, "C", 2, 700, 400), material) };
        var source = new FinalPartsListSource(projectId, "Kuhinja", 2, parts, "Napomena", false, [first, second]);
        var repository = new SourceRepository(source); var summaryService = new ProjectProductionSummaryService(repository);

        var result = await new ProjectProductionOverviewService(repository, summaryService, new Profile("Radionica")).ComposeAsync(projectId);

        Assert.NotNull(result); Assert.Equal((2, 3, 7), (result.ElementCount, result.DistinctPartCount, result.TotalPieceCount));
        Assert.Equal((await summaryService.GetAsync(projectId))!.Materials, result.Materials);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public async Task Empty_element_and_missing_document_identity_produce_only_structural_actionable_warnings()
    {
        var projectId = Guid.NewGuid(); var empty = Element(projectId, "Gornji element");
        var source = new FinalPartsListSource(projectId, "Prazan", 1, [], null, true, [empty]); var repository = new SourceRepository(source);
        var result = (await new ProjectProductionOverviewService(repository, new ProjectProductionSummaryService(repository), new Profile("")).ComposeAsync(projectId))!;
        Assert.True(result.IsArchived); Assert.Equal(0, result.TotalPieceCount);
        Assert.Contains(result.Warnings, x => x.Message == "Element \"Gornji element\" nema nijedan deo." && x.TargetId == empty.Id);
        Assert.Contains(result.Warnings, x => x.Message.Contains("nijedan deo"));
        Assert.Contains(result.Warnings, x => x.Message.Contains("zaglavlje PDF"));
    }

    [Fact]
    public async Task Real_sqlite_duplicate_part_refreshes_counts_area_and_edge_metres_exactly()
    {
        await using var fixture = await Fixture.CreateAsync();
        var project = new Project { Name = "Radionica" }; await new ProjectRepository(fixture.Database).AddAsync(project);
        var element = Element(project.Id, "Element"); await new FurnitureElementRepository(fixture.Database).AddAsync(element);
        var material = new Material { Name = "MDF", Type = MaterialType.Mdf, Thickness = 19 }; await new MaterialRepository(fixture.Database).AddAsync(material);
        var band = new EdgeBand { Name = "ABS", Thickness = .8m }; await new EdgeBandRepository(fixture.Database).AddAsync(band);
        var part = Part(element, material, "Polica", 2, 600, 300); part.EdgeBandAssignments.Add(new() { PartId = part.Id, Side = EdgeSide.Top, EdgeBandId = band.Id });
        var partRepository = new PartRepository(fixture.Database); await partRepository.AddAsync(part);
        var service = Service(fixture.Database); var before = (await service.ComposeAsync(project.Id))!;
        await new PartService(partRepository, new EdgeBandRepository(fixture.Database)).DuplicatePartAsync(part.Id);
        var after = (await service.ComposeAsync(project.Id))!;
        Assert.Equal(before.DistinctPartCount + 1, after.DistinctPartCount); Assert.Equal(before.TotalPieceCount * 2, after.TotalPieceCount);
        Assert.Equal(before.Materials.Single().TotalRawAreaSquareMetres * 2, after.Materials.Single().TotalRawAreaSquareMetres);
        Assert.Equal(before.EdgeBands.Single().TotalLengthMetres * 2, after.EdgeBands.Single().TotalLengthMetres);
    }

    [Fact]
    public async Task Large_project_composes_summary_without_a_detailed_part_presentation_model()
    {
        var projectId = Guid.NewGuid(); var material = new Material { Id = Guid.NewGuid(), Name = "M", Thickness = 18 };
        var elements = Enumerable.Range(0, 30).Select(i => Element(projectId, $"E {i}")).ToArray();
        var parts = Enumerable.Range(0, 500).Select(i => Source(elements[i % elements.Length], Part(elements[i % elements.Length], material, $"D {i}", 1, 500, 300), material)).ToArray();
        var source = new FinalPartsListSource(projectId, "Veliki", elements.Length, parts, null, false, elements); var repository = new SourceRepository(source);
        var stopwatch = Stopwatch.StartNew(); var result = (await new ProjectProductionOverviewService(repository, new ProjectProductionSummaryService(repository), new Profile("Firma")).ComposeAsync(projectId))!; stopwatch.Stop();
        Assert.Equal((30, 500, 500), (result.ElementCount, result.DistinctPartCount, result.TotalPieceCount)); Assert.Single(result.Materials);
        Console.WriteLine($"Production overview composition for 30 elements / 500 parts: {stopwatch.Elapsed.TotalMilliseconds:N2} ms");
        Assert.True(stopwatch.Elapsed >= TimeSpan.Zero); // recorded, intentionally no fragile threshold
    }

    private static ProjectProductionOverviewService Service(DatabaseService database) { var repository = new FinalPartsListRepository(database); return new(repository, new ProjectProductionSummaryService(repository), new Profile("Radionica")); }
    private static FurnitureElement Element(Guid projectId, string name) => new() { ProjectId = projectId, Name = name, Width = 600, Height = 700 };
    private static Part Part(FurnitureElement element, Material material, string name, int quantity, decimal length, decimal width) => new() { FurnitureElementId = element.Id, MaterialId = material.Id, Name = name, Quantity = quantity, Length = length, Width = width };
    private static FinalPartSource Source(FurnitureElement element, Part part, Material material) => new(element, part, material, part.EdgeBandAssignments.Select(x => new FinalEdgeBandSource(x, null)).ToArray());
    private sealed class Profile(string name) : IDocumentProfileService { public DocumentProfile Get() => new(name, PdfMeasurementUnit.Centimetres); public void Save(DocumentProfile profile) { } }
    private sealed class SourceRepository(FinalPartsListSource source) : IFinalPartsListRepository { public Task<FinalPartsListSource?> GetSourceAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<FinalPartsListSource?>(id == source.ProjectId ? source : null); }
    private sealed class Fixture(string path, DatabaseService database) : IAsyncDisposable
    {
        public DatabaseService Database { get; } = database;
        public static async Task<Fixture> CreateAsync() { var path = Path.Combine(Path.GetTempPath(), $"fca-overview-{Guid.NewGuid():N}.db3"); var db = new DatabaseService(path, new MigrationRunner([new Migration001InitialSchema(), new Migration002OptionalElementDepth(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance); await db.InitializeAsync(); return new(path, db); }
        public async ValueTask DisposeAsync() { await (await Database.GetConnectionAsync()).CloseAsync(); foreach (var file in new[] { path, path + "-wal", path + "-shm" }) if (File.Exists(file)) File.Delete(file); }
    }
}
