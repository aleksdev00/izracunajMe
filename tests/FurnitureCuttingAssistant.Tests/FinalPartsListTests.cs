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

public sealed class FinalPartsListTests
{
    [Fact]
    public async Task Empty_project_produces_an_empty_derived_list()
    {
        var project = new Project { Id = Guid.NewGuid(), Name = "Prazan projekat" };
        var service = new FinalPartsListService(new StubRepository(new(project.Id, project.Name, 0, [])));

        var list = await service.ComposeAsync(project.Id);

        Assert.NotNull(list);
        Assert.Equal("Prazan projekat", list.ProjectName);
        Assert.Equal(0, list.ElementCount);
        Assert.Equal(0, list.DistinctPartCount);
        Assert.Equal(0, list.TotalPieceCount);
        Assert.Empty(list.MaterialGroups);
    }

    [Fact]
    public async Task Composition_groups_by_material_without_merging_and_preserves_context_order_decimals_and_edges()
    {
        var projectId = Guid.NewGuid();
        var firstMaterial = new Material { Id = Guid.NewGuid(), Name = "Beli HDF", Code = "BELA", Type = MaterialType.HdfHardboard, Thickness = 3, IsActive = false };
        var secondMaterial = new Material { Id = Guid.NewGuid(), Name = "K110SM Bela", Code = "K110SM", Type = MaterialType.Chipboard, Thickness = 18 };
        var firstElement = Element(projectId, "V1 — Viseći element", 0, 1);
        var secondElement = Element(projectId, "D1 — Donji element", 1, 2);
        var thinBand = new EdgeBand { Id = Guid.NewGuid(), Name = "ABS Bela", Type = EdgeBandType.Abs, Thickness = .8m, IsActive = false };
        var thickBand = new EdgeBand { Id = Guid.NewGuid(), Name = "ABS Bela", Type = EdgeBandType.Abs, Thickness = 2 };
        var shelf = Part(firstElement, secondMaterial, "Polica", 3, 564.5m, 280, 1, 11);
        var sameDimensionsButDistinct = Part(secondElement, secondMaterial, "Polica", 2, 564.5m, 280, 0, 12);
        var back = Part(firstElement, firstMaterial, "Leđa", 1, 700, 564, 0, 10);
        var sources = new[]
        {
            Source(secondElement, sameDimensionsButDistinct, secondMaterial, []),
            Source(firstElement, shelf, secondMaterial,
            [Edge(shelf, EdgeSide.Right, thickBand), Edge(shelf, EdgeSide.Top, thinBand)]),
            Source(firstElement, back, firstMaterial, [])
        };
        var service = new FinalPartsListService(new StubRepository(new(projectId, "Kuhinja", 2, sources)));

        var list = (await service.ComposeAsync(projectId))!;

        Assert.Equal(2, list.ElementCount);
        Assert.Equal(3, list.DistinctPartCount);
        Assert.Equal(6, list.TotalPieceCount);
        Assert.Equal(["Beli HDF", "K110SM Bela"], list.MaterialGroups.Select(x => x.MaterialName));
        Assert.False(list.MaterialGroups[0].MaterialType is null); // inactive metadata remains readable
        var chipboardParts = list.MaterialGroups[1].Parts;
        Assert.Equal(2, chipboardParts.Count); // no automatic merge
        Assert.Equal([firstElement.Name, secondElement.Name], chipboardParts.Select(x => x.ElementName));
        Assert.Equal(564.5m, chipboardParts[0].Length);
        Assert.Equal([EdgeSide.Top, EdgeSide.Right], chipboardParts[0].EdgeBands.Select(x => x.Side));
        Assert.Equal([thinBand.Id, thickBand.Id], chipboardParts[0].EdgeBands.Select(x => x.EdgeBandId));
        Assert.Equal(.8m, chipboardParts[0].EdgeBands[0].EdgeBandThickness);
        Assert.Equal(2, chipboardParts[0].EdgeBands[1].EdgeBandThickness);
    }

    [Fact]
    public async Task Missing_catalog_metadata_uses_controlled_fallbacks()
    {
        var projectId = Guid.NewGuid();
        var element = Element(projectId, "E", 0, 1);
        var part = new Part { Id = Guid.NewGuid(), FurnitureElementId = element.Id, MaterialId = Guid.NewGuid(), Name = "Deo", Quantity = 1, Length = 1, Width = 1 };
        var assignment = new EdgeBandAssignment { PartId = part.Id, Side = EdgeSide.Left, EdgeBandId = Guid.NewGuid() };
        var source = Source(element, part, null, [new(assignment, null)]);

        var list = (await new FinalPartsListService(new StubRepository(new(projectId, "P", 1, [source]))).ComposeAsync(projectId))!;

        Assert.Equal("Nepoznat materijal", list.MaterialGroups.Single().MaterialName);
        Assert.Equal("Nepoznat kant", list.MaterialGroups.Single().Parts.Single().EdgeBands.Single().EdgeBandName);
        Assert.Equal(EdgeSide.Left, list.MaterialGroups.Single().Parts.Single().EdgeBands.Single().Side);
    }

    [Fact]
    public async Task Every_new_composition_reflects_part_edits_and_deletes()
    {
        var projectId = Guid.NewGuid();
        var material = new Material { Id = Guid.NewGuid(), Name = "Materijal", Thickness = 18 };
        var element = Element(projectId, "E", 0, 1);
        var part = Part(element, material, "Pre izmene", 2, 500, 300, 0, 1);
        var repository = new StubRepository(new(projectId, "P", 1, [Source(element, part, material, [])]));
        var service = new FinalPartsListService(repository);

        part.Name = "Posle izmene"; part.Length = 510.25m; part.Quantity = 4;
        var edited = (await service.ComposeAsync(projectId))!;
        Assert.Equal("Posle izmene", edited.MaterialGroups.Single().Parts.Single().PartName);
        Assert.Equal(510.25m, edited.MaterialGroups.Single().Parts.Single().Length);
        Assert.Equal(4, edited.TotalPieceCount);

        repository.Source = new(projectId, "P", 1, []);
        var deleted = (await service.ComposeAsync(projectId))!;
        Assert.Empty(deleted.MaterialGroups);
        Assert.Equal(0, deleted.DistinctPartCount);
    }

    [Fact]
    public async Task Real_sqlite_final_list_round_trips_reopens_and_remains_derived_after_edit()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fca-final-list-{Guid.NewGuid():N}.db3");
        DatabaseService? database = null;
        try
        {
            database = CreateDatabase(path); await database.InitializeAsync();
            var project = new Project { Name = "Test Kuhinja" }; await new ProjectRepository(database).AddAsync(project);
            var materialRepo = new MaterialRepository(database);
            var chipboard = new Material { Name = "K110SM Bela", Code = "K110SM", Type = MaterialType.Chipboard, Thickness = 18 };
            var hdf = new Material { Name = "Beli HDF", Type = MaterialType.HdfHardboard, Thickness = 3 };
            await materialRepo.AddAsync(chipboard); await materialRepo.AddAsync(hdf);
            await materialRepo.AddToProjectAsync(new() { ProjectId = project.Id, MaterialId = chipboard.Id });
            await materialRepo.AddToProjectAsync(new() { ProjectId = project.Id, MaterialId = hdf.Id, SortOrder = 1 });
            var elementRepo = new FurnitureElementRepository(database);
            var v1 = Element(project.Id, "V1 — Viseći element", 0, 1); var d1 = Element(project.Id, "D1 — Donji element", 1, 2);
            await elementRepo.AddAsync(v1); await elementRepo.AddAsync(d1);
            var partRepo = new PartRepository(database);
            var side = Part(v1, chipboard, "Stranica", 2, 700, 300, 0, 1);
            var shelf = Part(v1, chipboard, "Polica", 3, 564.5m, 280, 1, 2);
            var back = Part(d1, hdf, "Leđa", 1, 700, 564, 0, 3);
            await partRepo.AddAsync(side); await partRepo.AddAsync(shelf); await partRepo.AddAsync(back);
            var edgeRepo = new EdgeBandRepository(database);
            var thin = new EdgeBand { Name = "ABS Bela", Type = EdgeBandType.Abs, Thickness = .8m };
            var thick = new EdgeBand { Name = "ABS Bela", Type = EdgeBandType.Abs, Thickness = 2 };
            await edgeRepo.AddAsync(thin); await edgeRepo.AddAsync(thick);
            await partRepo.SetEdgeBandAsync(shelf.Id, EdgeSide.Top, thin.Id);
            await partRepo.SetEdgeBandAsync(shelf.Id, EdgeSide.Right, thick.Id);
            await materialRepo.DeactivateAsync(hdf.Id); await edgeRepo.DeactivateAsync(thin.Id);
            var service = new FinalPartsListService(new FinalPartsListRepository(database));
            var before = (await service.ComposeAsync(project.Id))!;
            Assert.Equal((2, 3, 6), (before.ElementCount, before.DistinctPartCount, before.TotalPieceCount));
            Assert.Equal(["Beli HDF", "K110SM Bela"], before.MaterialGroups.Select(x => x.MaterialName));
            Assert.Equal([EdgeSide.Top, EdgeSide.Right], before.MaterialGroups[1].Parts[1].EdgeBands.Select(x => x.Side));
            var connection = await database.GetConnectionAsync();
            Assert.Equal(0, await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM sqlite_master WHERE type='table' AND name LIKE '%final%parts%'"));
            var signature = Signature(before);
            await CloseAsync(database);

            database = CreateDatabase(path); await database.InitializeAsync();
            service = new FinalPartsListService(new FinalPartsListRepository(database));
            Assert.Equal(signature, Signature((await service.ComposeAsync(project.Id))!));
            partRepo = new PartRepository(database);
            var edited = (await partRepo.GetByIdAsync(shelf.Id))!; edited.Length = 560.25m; edited.Quantity = 4; await partRepo.UpdateAsync(edited);
            var afterEdit = (await service.ComposeAsync(project.Id))!;
            Assert.Equal(7, afterEdit.TotalPieceCount);
            Assert.Equal(560.25m, afterEdit.MaterialGroups[1].Parts[1].Length);
            await partRepo.DeleteAsync(side.Id);
            var afterDelete = (await service.ComposeAsync(project.Id))!;
            Assert.Equal(2, afterDelete.DistinctPartCount);
            Assert.DoesNotContain(afterDelete.MaterialGroups.SelectMany(x => x.Parts), x => x.PartId == side.Id);
        }
        finally
        {
            if (database is not null) await CloseAsync(database);
            foreach (var file in new[] { path, path + "-wal", path + "-shm" }) if (File.Exists(file)) File.Delete(file);
        }
    }

    private static FurnitureElement Element(Guid projectId, string name, int sort, int seconds) => new() { Id = Guid.NewGuid(), ProjectId = projectId, Name = name, Width = 600, Height = 700, Depth = 300, SortOrder = sort, CreatedAt = DateTimeOffset.UnixEpoch.AddSeconds(seconds), UpdatedAt = DateTimeOffset.UnixEpoch.AddSeconds(seconds) };
    private static Part Part(FurnitureElement element, Material material, string name, int quantity, decimal length, decimal width, int sort, int seconds) => new() { Id = Guid.NewGuid(), FurnitureElementId = element.Id, MaterialId = material.Id, Name = name, Quantity = quantity, Length = length, Width = width, SortOrder = sort, CreatedAt = DateTimeOffset.UnixEpoch.AddSeconds(seconds), UpdatedAt = DateTimeOffset.UnixEpoch.AddSeconds(seconds) };
    private static FinalPartSource Source(FurnitureElement element, Part part, Material? material, IReadOnlyList<FinalEdgeBandSource> edges) => new(element, part, material, edges);
    private static FinalEdgeBandSource Edge(Part part, EdgeSide side, EdgeBand band) => new(new() { PartId = part.Id, Side = side, EdgeBandId = band.Id }, band);
    private static string Signature(FinalPartsList list) => string.Join("|", list.MaterialGroups.SelectMany(g => g.Parts.Select(p => $"{g.MaterialName}:{p.ElementName}:{p.PartName}:{p.Quantity}:{p.Length}:{p.Width}:{string.Join(',', p.EdgeBands.Select(e => $"{e.Side}-{e.EdgeBandName}-{e.EdgeBandThickness}"))}")));
    private static DatabaseService CreateDatabase(string path) => new(path, new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
    private static async Task CloseAsync(DatabaseService database) => await (await database.GetConnectionAsync()).CloseAsync();

    private sealed class StubRepository(FinalPartsListSource? source) : IFinalPartsListRepository
    {
        public FinalPartsListSource? Source { get; set; } = source;
        public Task<FinalPartsListSource?> GetSourceAsync(Guid projectId, CancellationToken cancellationToken = default) => Task.FromResult(Source?.ProjectId == projectId ? Source : null);
    }
}
