using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Services;
using Microsoft.Extensions.Logging.Abstractions;
using PdfSharp.Pdf.IO;
using FurnitureCuttingAssistant.Features.Parts;

namespace FurnitureCuttingAssistant.Tests;

public sealed class FastPartEntryPhaseTests
{
    [Fact]
    public void Save_and_next_state_preserves_only_material_and_quantity_adjustment_stops_at_one()
    {
        var materialId=Guid.NewGuid();var next=FastPartEntryState.Next(materialId);
        Assert.Equal(materialId,next.MaterialId);Assert.Equal(string.Empty,next.Name);Assert.Equal("1",next.QuantityText);
        Assert.Equal(string.Empty,next.LengthText);Assert.Equal(string.Empty,next.WidthText);Assert.Equal(string.Empty,next.Note);
        Assert.Equal("1",PartQuantityAdjustment.Decrement("1"));Assert.Equal("1",PartQuantityAdjustment.Decrement("0"));
        Assert.Equal("2",PartQuantityAdjustment.Increment("1"));Assert.Equal("3",PartQuantityAdjustment.Increment("2"));
    }

    [Fact]
    public async Task Duplicate_names_are_normalized_and_deterministic()
    {
        var path=TempPath();DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();
            var graph=await SeedAsync(database);var service=new PartService(graph.Parts,graph.Bands);
            var first=(await service.DuplicatePartAsync(graph.Part.Id)).Value!;
            var second=(await service.DuplicatePartAsync(graph.Part.Id)).Value!;
            var third=(await service.DuplicatePartAsync(first.Id)).Value!;
            Assert.Equal("Polica - kopija",first.Name);
            Assert.Equal("Polica - kopija 2",second.Name);
            Assert.Equal("Polica - kopija 3",third.Name);
            Assert.Equal([0,1,2,3],(await service.GetPartsAsync(graph.Element.Id)).Select(x=>x.SortOrder));
        }
        finally{await CleanupAsync(database,path);}
    }

    [Fact]
    public async Task Real_sqlite_duplicate_preserves_historical_graph_totals_final_list_and_pdf_after_reopen()
    {
        var path=TempPath();var pdfDirectory=Path.Combine(Path.GetTempPath(),$"fca-fast-pdf-{Guid.NewGuid():N}");DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();
            var graph=await SeedAsync(database);await graph.Materials.DeactivateAsync(graph.Material.Id);await graph.Bands.DeactivateAsync(graph.Thin.Id);
            var service=new PartService(graph.Parts,graph.Bands);var duplicate=(await service.DuplicatePartAsync(graph.Part.Id)).Value!;

            Assert.NotEqual(graph.Part.Id,duplicate.Id);Assert.Equal(graph.Element.Id,duplicate.FurnitureElementId);
            Assert.Equal((graph.Part.Quantity,graph.Part.Length,graph.Part.Width,graph.Part.MaterialId,graph.Part.Note),(duplicate.Quantity,duplicate.Length,duplicate.Width,duplicate.MaterialId,duplicate.Note));
            Assert.Equal(4,duplicate.EdgeBandAssignments.Count);Assert.All(duplicate.EdgeBandAssignments,x=>Assert.Equal(duplicate.Id,x.PartId));
            Assert.Empty(graph.Part.EdgeBandAssignments.Select(x=>x.Id).Intersect(duplicate.EdgeBandAssignments.Select(x=>x.Id)));
            Assert.Equal(Map(graph.Part),Map(duplicate));

            var summary=(await new ProjectProductionSummaryService(new FinalPartsListRepository(database)).GetAsync(graph.Project.Id))!;
            var usage=Assert.Single(summary.Materials);Assert.Equal(4,usage.PhysicalPieceCount);Assert.Equal(1.2m,usage.TotalRawAreaSquareMetres);
            Assert.Equal(8.8m,summary.EdgeBands.Sum(x=>x.TotalLengthMetres));
            var final=(await new FinalPartsListService(new FinalPartsListRepository(database)).ComposeAsync(graph.Project.Id))!;
            Assert.Equal(2,final.DistinctPartCount);Assert.Equal(4,final.TotalPieceCount);Assert.Equal(2,final.MaterialGroups.Single().Parts.Count);

            var changed=await service.GetPartAsync(duplicate.Id);changed!.Quantity=3;
            Assert.True((await service.UpdatePartWithEdgeBandsAsync(changed.Id,changed,new Dictionary<EdgeSide,Guid>{{EdgeSide.Top,graph.Thick.Id},{EdgeSide.Right,graph.Thin.Id},{EdgeSide.Bottom,graph.Thick.Id}})).IsSuccess);
            var original=(await service.GetPartAsync(graph.Part.Id))!;Assert.Equal(2,original.Quantity);Assert.Equal(4,original.EdgeBandAssignments.Count);Assert.Equal(graph.Thin.Id,original.EdgeBandAssignments.Single(x=>x.Side==EdgeSide.Top).EdgeBandId);

            Directory.CreateDirectory(pdfDirectory);var font=File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory,"OpenSans-Regular.ttf"));
            var changedFinal=(await new FinalPartsListService(new FinalPartsListRepository(database)).ComposeAsync(graph.Project.Id))!;
            var changedSummary=(await new ProjectProductionSummaryService(new FinalPartsListRepository(database)).GetAsync(graph.Project.Id))!;
            var pdf=await new PdfExportService(_=>Task.FromResult(font)).ExportAsync(changedFinal,changedSummary,new("Radionica",Core.Application.Models.PdfMeasurementUnit.Millimetres),pdfDirectory);
            Assert.True(new FileInfo(pdf).Length>500);using(var document=PdfReader.Open(pdf,PdfDocumentOpenMode.Import))Assert.True(document.PageCount>0);

            await CloseAsync(database);database=CreateDatabase(path);await database.InitializeAsync();
            var reopened=await new PartRepository(database).GetByElementIdAsync(graph.Element.Id);Assert.Equal(2,reopened.Count);
            Assert.Equal(2,reopened.Single(x=>x.Id==graph.Part.Id).Quantity);Assert.Equal(3,reopened.Single(x=>x.Id==duplicate.Id).Quantity);
            Assert.Equal(4,reopened.Single(x=>x.Id==graph.Part.Id).EdgeBandAssignments.Count);Assert.Equal(3,reopened.Single(x=>x.Id==duplicate.Id).EdgeBandAssignments.Count);
        }
        finally{await CleanupAsync(database,path);if(Directory.Exists(pdfDirectory))Directory.Delete(pdfDirectory,true);}
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public async Task Duplicate_supports_no_one_or_all_edge_assignments(int assignmentCount)
    {
        var path=TempPath();DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();var graph=await SeedAsync(database);
            var part=await graph.Parts.GetByIdAsync(graph.Part.Id);part!.EdgeBandAssignments=part.EdgeBandAssignments.Take(assignmentCount).ToList();await graph.Parts.UpdateAsync(part);
            var duplicate=(await new PartService(graph.Parts,graph.Bands).DuplicatePartAsync(part.Id)).Value!;
            Assert.Equal(assignmentCount,duplicate.EdgeBandAssignments.Count);Assert.Equal(Map(part),Map(duplicate));
        }
        finally{await CleanupAsync(database,path);}
    }

    [Fact]
    public async Task Assignment_insert_failure_rolls_back_duplicate_part_and_partial_assignments()
    {
        var path=TempPath();DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();var graph=await SeedAsync(database);var connection=await database.GetConnectionAsync();
            await connection.ExecuteAsync($"CREATE TRIGGER fail_duplicate_assignment BEFORE INSERT ON edge_band_assignments WHEN NEW.part_id <> '{graph.Part.Id:D}' AND NEW.side = 'right' BEGIN SELECT RAISE(ABORT, 'injected assignment failure'); END");
            await Assert.ThrowsAnyAsync<Exception>(()=>new PartService(graph.Parts,graph.Bands).DuplicatePartAsync(graph.Part.Id));
            Assert.Single(await graph.Parts.GetByElementIdAsync(graph.Element.Id));
            Assert.Equal(4,await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM edge_band_assignments"));
        }
        finally{await CleanupAsync(database,path);}
    }

    private static IReadOnlyList<(EdgeSide Side,Guid Band)> Map(Part part)=>part.EdgeBandAssignments.OrderBy(x=>x.Side).Select(x=>(x.Side,x.EdgeBandId)).ToArray();
    private static string TempPath()=>Path.Combine(Path.GetTempPath(),$"fca-fast-part-{Guid.NewGuid():N}.db3");
    private static DatabaseService CreateDatabase(string path)=>new(path,new MigrationRunner([new Migration001InitialSchema(),new Migration002OptionalElementDepth(),new Migration003ProjectArchive()]),NullLogger<DatabaseService>.Instance);
    private static async Task CloseAsync(DatabaseService database)=>await(await database.GetConnectionAsync()).CloseAsync();
    private static async Task CleanupAsync(DatabaseService? database,string path){if(database is not null)await CloseAsync(database);foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);}

    private static async Task<Graph> SeedAsync(DatabaseService database)
    {
        var projects=new ProjectRepository(database);var elements=new FurnitureElementRepository(database);var materials=new MaterialRepository(database);var bands=new EdgeBandRepository(database);var parts=new PartRepository(database);
        var project=new Project{Name="Radionica"};await projects.AddAsync(project);
        var element=new FurnitureElement{ProjectId=project.Id,Name="Element",Width=600,Height=700,Depth=500};await elements.AddAsync(element);
        var material=new Material{Name="Bela",Thickness=18,IsActive=true};await materials.AddAsync(material);await materials.AddToProjectAsync(new ProjectMaterial{ProjectId=project.Id,MaterialId=material.Id});
        var thin=new EdgeBand{Name="ABS 0,8",Thickness=.8m,IsActive=true};var thick=new EdgeBand{Name="ABS 2",Thickness=2,IsActive=true};await bands.AddAsync(thin);await bands.AddAsync(thick);
        var part=new Part{FurnitureElementId=element.Id,Name="Polica",Quantity=2,Length=600,Width=500,MaterialId=material.Id,Note="istorijska napomena",SortOrder=0};
        var now=DateTimeOffset.UtcNow;part.EdgeBandAssignments=[new(){PartId=part.Id,Side=EdgeSide.Top,EdgeBandId=thin.Id,CreatedAt=now,UpdatedAt=now},new(){PartId=part.Id,Side=EdgeSide.Right,EdgeBandId=thick.Id,CreatedAt=now,UpdatedAt=now},new(){PartId=part.Id,Side=EdgeSide.Bottom,EdgeBandId=thick.Id,CreatedAt=now,UpdatedAt=now},new(){PartId=part.Id,Side=EdgeSide.Left,EdgeBandId=thin.Id,CreatedAt=now,UpdatedAt=now}];await parts.AddAsync(part);
        return new(project,element,material,thin,thick,materials,bands,parts,part);
    }

    private sealed record Graph(Project Project,FurnitureElement Element,Material Material,EdgeBand Thin,EdgeBand Thick,MaterialRepository Materials,EdgeBandRepository Bands,PartRepository Parts,Part Part);
}
