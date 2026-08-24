using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Application.Models;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ProjectProductionPhaseTests
{
    [Fact]
    public async Task Real_sqlite_summary_duplicate_independence_and_reopen_workflow_is_exact()
    {
        var path = Path.Combine(Path.GetTempPath(), $"fca-production-{Guid.NewGuid():N}.db3");
        DatabaseService? database = null;
        try
        {
            database = CreateDatabase(path); await database.InitializeAsync();
            var projectRepository = new ProjectRepository(database); var elementRepository = new FurnitureElementRepository(database);
            var materialRepository = new MaterialRepository(database); var bandRepository = new EdgeBandRepository(database); var partRepository = new PartRepository(database);
            var project = new Project { Name = "Radionica" }; await projectRepository.AddAsync(project);
            var element = new FurnitureElement { ProjectId = project.Id, Name = "Element A", Width = 600, Height = 700, Depth = 300, Note = "meta" }; await elementRepository.AddAsync(element);
            var materialA = new Material { Name = "Iveral Bela", Thickness = 18, IsActive = true };
            var materialB = new Material { Name = "MDF", Thickness = 19.5m, IsActive = true };
            var bandA = new EdgeBand { Name = "ABS Bela", Thickness = .8m, IsActive = true };
            var bandB = new EdgeBand { Name = "ABS Crna", Thickness = 2, IsActive = true };
            await materialRepository.AddAsync(materialA); await materialRepository.AddAsync(materialB); await bandRepository.AddAsync(bandA); await bandRepository.AddAsync(bandB);
            var part1 = Part(element.Id, "Part 1", 600.5m, 300.25m, 4, materialA.Id,
                (EdgeSide.Top, bandA.Id), (EdgeSide.Bottom, bandA.Id), (EdgeSide.Left, bandB.Id), (EdgeSide.Right, bandB.Id));
            var part2 = Part(element.Id, "Part 2", 400, 200, 2, materialB.Id, (EdgeSide.Left, bandB.Id));
            await partRepository.AddAsync(part1); await partRepository.AddAsync(part2);
            await materialRepository.DeactivateAsync(materialA.Id); await bandRepository.DeactivateAsync(bandA.Id);

            var summaryService = Summary(database); var summary = (await summaryService.GetAsync(project.Id))!;
            var a = Assert.Single(summary.Materials, x => x.MaterialId == materialA.Id);
            Assert.Equal(1, a.DistinctPartCount); Assert.Equal(4, a.PhysicalPieceCount); Assert.Equal(0.7212005m, a.TotalRawAreaSquareMetres);
            var b = Assert.Single(summary.Materials, x => x.MaterialId == materialB.Id);
            Assert.Equal(0.16m, b.TotalRawAreaSquareMetres);
            Assert.Equal(4.804m, Assert.Single(summary.EdgeBands, x => x.EdgeBandId == bandA.Id).TotalLengthMetres);
            Assert.Equal(2.802m, Assert.Single(summary.EdgeBands, x => x.EdgeBandId == bandB.Id).TotalLengthMetres);

            await partRepository.SetEdgeBandAsync(part2.Id, EdgeSide.Left, bandA.Id);
            summary = (await summaryService.GetAsync(project.Id))!;
            Assert.Equal(5.204m, Assert.Single(summary.EdgeBands, x => x.EdgeBandId == bandA.Id).TotalLengthMetres);
            Assert.Equal(2.402m, Assert.Single(summary.EdgeBands, x => x.EdgeBandId == bandB.Id).TotalLengthMetres);
            await partRepository.RemoveEdgeBandAsync(part2.Id, EdgeSide.Left);

            var elementService = new FurnitureElementService(elementRepository);
            var duplicate = (await elementService.DuplicateElementAsync(element.Id)).Value!;
            Assert.NotEqual(element.Id, duplicate.Id); Assert.Equal("Element A - kopija", duplicate.Name); Assert.Equal(element.Note, duplicate.Note);
            Assert.Equal(2, duplicate.Parts.Count); Assert.All(duplicate.Parts, p => Assert.Equal(duplicate.Id, p.FurnitureElementId));
            Assert.Empty(duplicate.Parts.Select(x => x.Id).Intersect([part1.Id, part2.Id]));
            Assert.All(duplicate.Parts.SelectMany(x => x.EdgeBandAssignments), assignment => Assert.Contains(assignment.PartId, duplicate.Parts.Select(x => x.Id)));
            Assert.All(duplicate.Parts.SelectMany(x => x.EdgeBandAssignments), assignment => Assert.DoesNotContain(assignment.PartId, new[] { part1.Id, part2.Id }));
            var doubled = (await summaryService.GetAsync(project.Id))!;
            Assert.Equal(1.442401m, Assert.Single(doubled.Materials, x => x.MaterialId == materialA.Id).TotalRawAreaSquareMetres);
            Assert.Equal(9.608m, Assert.Single(doubled.EdgeBands, x => x.EdgeBandId == bandA.Id).TotalLengthMetres);

            var copiedPart = duplicate.Parts.Single(x => x.Name == "Part 1"); copiedPart.Quantity = 1; copiedPart.Length = 500; await partRepository.UpdateAsync(copiedPart);
            Assert.Equal(4, (await partRepository.GetByIdAsync(part1.Id))!.Quantity);
            var changed = (await summaryService.GetAsync(project.Id))!;
            Assert.Equal(0.8713255m, Assert.Single(changed.Materials, x => x.MaterialId == materialA.Id).TotalRawAreaSquareMetres);

            await (await database.GetConnectionAsync()).CloseAsync(); database = CreateDatabase(path); await database.InitializeAsync();
            var reopenedElements = await new FurnitureElementRepository(database).GetByProjectIdAsync(project.Id); Assert.Equal(2, reopenedElements.Count);
            var reopenedDuplicateParts = await new PartRepository(database).GetByElementIdAsync(duplicate.Id); Assert.Equal(2, reopenedDuplicateParts.Count);
            Assert.All(reopenedDuplicateParts.SelectMany(x => x.EdgeBandAssignments), x => Assert.Contains(x.PartId, reopenedDuplicateParts.Select(p => p.Id)));
            var reopenedSummary = (await Summary(database).GetAsync(project.Id))!;
            Assert.Equal(changed.Materials, reopenedSummary.Materials); Assert.Equal(changed.EdgeBands, reopenedSummary.EdgeBands);
            await new FurnitureElementRepository(database).DeleteAsync(duplicate.Id);
            Assert.NotNull(await new FurnitureElementRepository(database).GetByIdAsync(element.Id));
            Assert.NotNull(await new PartRepository(database).GetByIdAsync(part1.Id));
        }
        finally
        {
            if (database is not null) await (await database.GetConnectionAsync()).CloseAsync();
            foreach (var file in new[] { path, path + "-wal", path + "-shm" }) if (File.Exists(file)) File.Delete(file);
        }
    }

    [Theory]
    [InlineData(EdgeSide.Top, 2.4)]
    [InlineData(EdgeSide.Bottom, 2.4)]
    [InlineData(EdgeSide.Left, 1.2)]
    [InlineData(EdgeSide.Right, 1.2)]
    public async Task Canonical_side_formula_uses_length_for_top_bottom_and_width_for_left_right(EdgeSide side, decimal expectedMetres)
    {
        var projectId=Guid.NewGuid();var element=new FurnitureElement{ProjectId=projectId,Name="E",Width=1,Height=1};var material=new Material{Name="M",Thickness=18};var band=new EdgeBand{Name="B",Thickness=.8m};
        var part=Part(element.Id,"P",600,300,4,material.Id,(side,band.Id));
        var source=new FinalPartsListSource(projectId,"P",1,[new FinalPartSource(element,part,material,[new FinalEdgeBandSource(part.EdgeBandAssignments.Single(),band)])]);
        var summary=await new ProjectProductionSummaryService(new SourceRepository(source)).GetAsync(projectId);
        Assert.Equal(expectedMetres,Assert.Single(summary!.EdgeBands).TotalLengthMetres);
    }

    [Fact]
    public async Task Empty_project_has_no_material_or_edge_band_totals()
    {
        await using var fixture = await DbFixture.CreateAsync(); var project = new Project { Name = "Empty" }; await new ProjectRepository(fixture.Database).AddAsync(project);
        var summary = await Summary(fixture.Database).GetAsync(project.Id); Assert.NotNull(summary); Assert.Empty(summary.Materials); Assert.Empty(summary.EdgeBands);
    }

    private static Part Part(Guid elementId, string name, decimal length, decimal width, int quantity, Guid materialId, params (EdgeSide Side, Guid BandId)[] edges)
    {
        var part = new Part { FurnitureElementId = elementId, Name = name, Length = length, Width = width, Quantity = quantity, MaterialId = materialId };
        part.EdgeBandAssignments = edges.Select(x => new EdgeBandAssignment { PartId = part.Id, Side = x.Side, EdgeBandId = x.BandId }).ToList(); return part;
    }
    private static ProjectProductionSummaryService Summary(DatabaseService database) => new(new FinalPartsListRepository(database));
    private static DatabaseService CreateDatabase(string path) => new(path, new MigrationRunner([new Migration001InitialSchema(), new Migration002OptionalElementDepth(), new Migration003ProjectArchive()]), NullLogger<DatabaseService>.Instance);
    private sealed class SourceRepository(FinalPartsListSource source):IFinalPartsListRepository { public Task<FinalPartsListSource?> GetSourceAsync(Guid projectId,CancellationToken cancellationToken=default)=>Task.FromResult<FinalPartsListSource?>(projectId==source.ProjectId?source:null); }
    private sealed class DbFixture(string path, DatabaseService database) : IAsyncDisposable
    {
        public DatabaseService Database { get; } = database;
        public static async Task<DbFixture> CreateAsync() { var path=Path.Combine(Path.GetTempPath(),$"fca-production-empty-{Guid.NewGuid():N}.db3");var db=CreateDatabase(path);await db.InitializeAsync();return new(path,db); }
        public async ValueTask DisposeAsync(){await(await Database.GetConnectionAsync()).CloseAsync();foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);}
    }
}
