using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Calculations;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ReleaseGoldenPathTests
{
    [Fact]
    public async Task Complete_v1_workflow_round_trips_and_preserves_global_catalogs()
    {
        var path = Path.Combine(Path.GetTempPath(), $"izracunaj-me-v1-{Guid.NewGuid():N}.db3");
        DatabaseService? database = null;
        try
        {
            database = CreateDatabase(path);
            await database.InitializeAsync();
            var services = CreateServices(database);

            var project = (await services.Projects.CreateProjectAsync(new Project { Name = "Test projekat" })).Value!;
            var chipboard = (await services.Materials.CreateMaterialAsync(new Material { Name = "Iverica Bela", Type = MaterialType.Chipboard, Thickness = 18m, IsCustom = true })).Value!;
            var hdf = (await services.Materials.CreateMaterialAsync(new Material { Name = "HDF Beli", Type = MaterialType.HdfHardboard, Thickness = 3m, IsCustom = true })).Value!;
            await services.Materials.AddMaterialToProjectAsync(project.Id, chipboard.Id);
            await services.Materials.AddMaterialToProjectAsync(project.Id, hdf.Id);
            var thinBand = (await services.EdgeBands.CreateEdgeBandAsync(new EdgeBand { Name = "ABS Bela 0,8", Type = EdgeBandType.Abs, Thickness = 0.8m, IsCustom = true })).Value!;
            var thickBand = (await services.EdgeBands.CreateEdgeBandAsync(new EdgeBand { Name = "ABS Bela 2", Type = EdgeBandType.Abs, Thickness = 2m, IsCustom = true })).Value!;
            var element = (await services.Elements.CreateElementAsync(new FurnitureElement { ProjectId = project.Id, Name = "Proizvoljan element", Width = 600m, Height = 700m, Depth = 300m })).Value!;
            var shelf = (await services.Parts.CreatePartAsync(new Part { FurnitureElementId = element.Id, Name = "Polica", Quantity = 2, Length = 564m, Width = 280m, MaterialId = chipboard.Id })).Value!;
            var back = (await services.Parts.CreatePartAsync(new Part { FurnitureElementId = element.Id, Name = "Poleđina", Quantity = 1, Length = 700m, Width = 600m, MaterialId = hdf.Id })).Value!;
            await services.EdgeBands.SetEdgeBandAsync(shelf.Id, EdgeSide.Top, thinBand.Id);
            await services.EdgeBands.SetEdgeBandAsync(shelf.Id, EdgeSide.Right, thickBand.Id);

            await services.Parts.UpdatePartAsync(shelf.Id, new Part { Name = shelf.Name, Quantity = shelf.Quantity, Length = 560m, Width = 275m, MaterialId = shelf.MaterialId });
            var duplicate = (await services.Parts.DuplicatePartAsync(shelf.Id)).Value!;
            await services.EdgeBands.SetEdgeBandAsync(duplicate.Id, EdgeSide.Top, thickBand.Id);
            Assert.Equal(thinBand.Id, (await services.EdgeBands.GetAssignmentsAsync(shelf.Id)).Single(x => x.Side == EdgeSide.Top).EdgeBandId);

            var finalList = await services.FinalList.ComposeAsync(project.Id);
            Assert.NotNull(finalList);
            Assert.Equal(3, finalList.DistinctPartCount);
            Assert.Equal(5, finalList.TotalPieceCount);
            Assert.Equal(2, finalList.MaterialGroups.Count);
            var shelfItem = finalList.MaterialGroups.SelectMany(x => x.Parts).Single(x => x.PartId == shelf.Id);
            Assert.Equal((560m, 275m, 2), (shelfItem.Length, shelfItem.Width, shelfItem.Quantity));
            Assert.Equal(new[] { EdgeSide.Top, EdgeSide.Right }, shelfItem.EdgeBands.Select(x => x.Side));

            var calculation = new InternalDimensionCalculator().Calculate(650m, 18m, 25m);
            Assert.True(calculation.IsSuccess);
            Assert.Equal(607m, calculation.Value);
            Assert.Equal(560m, (await services.Parts.GetPartAsync(shelf.Id))!.Length);

            await (await database.GetConnectionAsync()).CloseAsync();
            database = CreateDatabase(path);
            await database.InitializeAsync();
            services = CreateServices(database);
            Assert.Equal(3, (await services.Parts.GetPartsAsync(element.Id)).Count);
            Assert.Equal(2, (await services.EdgeBands.GetAssignmentsAsync(shelf.Id)).Count);

            await services.Parts.DeletePartAsync(duplicate.Id);
            Assert.NotNull(await services.Parts.GetPartAsync(shelf.Id));
            await services.Projects.DeleteProjectAsync(project.Id);
            Assert.Null(await services.Projects.GetProjectAsync(project.Id));
            Assert.Empty(await services.Elements.GetElementsAsync(project.Id));
            Assert.Empty(await services.Parts.GetPartsAsync(element.Id));
            Assert.NotNull(await services.Materials.GetMaterialAsync(chipboard.Id));
            Assert.NotNull(await services.Materials.GetMaterialAsync(hdf.Id));
            Assert.NotNull(await services.EdgeBands.GetEdgeBandAsync(thinBand.Id));
            Assert.NotNull(await services.EdgeBands.GetEdgeBandAsync(thickBand.Id));
            _ = back;
        }
        finally
        {
            if (database is not null) await (await database.GetConnectionAsync()).CloseAsync();
            foreach (var file in new[] { path, path + "-wal", path + "-shm" }) if (File.Exists(file)) File.Delete(file);
        }
    }

    private static DatabaseService CreateDatabase(string path) => new(path, new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);

    private static Services CreateServices(DatabaseService database)
    {
        var projects = new ProjectRepository(database);
        var elements = new FurnitureElementRepository(database);
        var parts = new PartRepository(database);
        var materials = new MaterialRepository(database);
        var edgeBands = new EdgeBandRepository(database);
        return new(
            new ProjectService(projects, elements),
            new MaterialService(materials, projects),
            new FurnitureElementService(elements),
            new PartService(parts),
            new EdgeBandService(edgeBands, parts),
            new FinalPartsListService(new FinalPartsListRepository(database)));
    }

    private sealed record Services(
        ProjectService Projects,
        MaterialService Materials,
        FurnitureElementService Elements,
        PartService Parts,
        EdgeBandService EdgeBands,
        FinalPartsListService FinalList);
}
