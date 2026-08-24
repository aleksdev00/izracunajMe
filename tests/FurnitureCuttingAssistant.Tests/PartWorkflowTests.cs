using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Features.Parts;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class PartWorkflowTests
{
    [Theory]
    [InlineData("564",564)]
    [InlineData("564,5",564.5)]
    [InlineData("564.5",564.5)]
    public void Decimal_dimensions_accept_supported_input_and_format_cleanly(string text,decimal expected)
    {
        Assert.True(NumericPresentation.TryParseDecimal(text,out var value));Assert.Equal(expected,value);
        Assert.DoesNotContain(".0",NumericPresentation.Decimal(value));
    }

    [Fact]
    public void Serbian_part_presentation_maps_validation_edges_and_totals()
    {
        Assert.Equal("Unesi naziv dela.",PartPresentation.Message(ValidationErrorCode.PartNameRequired));
        Assert.Equal("Količina mora biti najmanje 1.",PartPresentation.Message(ValidationErrorCode.PartQuantityInvalid));
        Assert.Equal("Dužina mora biti veća od 0.",PartPresentation.Message(ValidationErrorCode.PartLengthInvalid));
        Assert.Equal("Širina mora biti veća od 0.",PartPresentation.Message(ValidationErrorCode.PartWidthInvalid));
        Assert.Equal("Materijal je obavezan.",PartPresentation.Message(ValidationErrorCode.PartMaterialRequired));
        var assignments=new[]{new EdgeBandAssignment{Side=EdgeSide.Left},new EdgeBandAssignment{Side=EdgeSide.Top},new EdgeBandAssignment{Side=EdgeSide.Right}};
        Assert.Equal("Kant: Gore, Desno, Levo",PartPresentation.EdgeSummary(assignments));Assert.Equal("Bez kanta",PartPresentation.EdgeSummary([]));
        Assert.Equal(10,new[]{new Part{Quantity=2},new Part{Quantity=8}}.Sum(x=>x.Quantity));
    }

    [Fact]
    public async Task Validation_rejects_name_quantity_and_nonpositive_dimensions()
    {
        var service=new PartService(new InMemoryPartRepository());
        var cases=new[]{WithValues(Valid(),name:""),WithValues(Valid(),quantity:0),WithValues(Valid(),quantity:-2),WithValues(Valid(),length:0),WithValues(Valid(),length:-1),WithValues(Valid(),width:0),WithValues(Valid(),width:-1)};
        foreach(var part in cases)Assert.Equal(ApplicationErrorCode.Validation,(await service.CreatePartAsync(part)).ErrorCode);
    }

    [Fact]
    public async Task Aggregate_create_and_edit_persist_the_exact_edge_snapshot_atomically()
    {
        var path=Path.Combine(Path.GetTempPath(),$"fca-part-edges-{Guid.NewGuid():N}.db3");DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();
            var project=new Project{Name="Kuhinja"};await new ProjectRepository(database).AddAsync(project);
            var element=new FurnitureElement{ProjectId=project.Id,Name="E",Width=600,Height=700};await new FurnitureElementRepository(database).AddAsync(element);
            var material=new Material{Name="Bela",Thickness=18};await new MaterialRepository(database).AddAsync(material);
            var thin=new EdgeBand{Name="ABS 0,8",Thickness=.8m};var thick=new EdgeBand{Name="ABS 2",Thickness=2};var bandRepo=new EdgeBandRepository(database);await bandRepo.AddAsync(thin);await bandRepo.AddAsync(thick);
            var service=new PartService(new PartRepository(database),bandRepo);
            var noEdges=(await service.CreatePartWithEdgeBandsAsync(new Part{FurnitureElementId=element.Id,Name="Bez kanta",Quantity=1,Length=100,Width=100,MaterialId=material.Id},new Dictionary<EdgeSide,Guid>())).Value!;
            Assert.Empty(noEdges.EdgeBandAssignments);
            var oneEdge=(await service.CreatePartWithEdgeBandsAsync(new Part{FurnitureElementId=element.Id,Name="Jedan kant",Quantity=1,Length=100,Width=100,MaterialId=material.Id},new Dictionary<EdgeSide,Guid>{{EdgeSide.Top,thin.Id}})).Value!;
            Assert.Single(oneEdge.EdgeBandAssignments);
            var part=new Part{FurnitureElementId=element.Id,Name="Polica",Quantity=1,Length=564,Width=300,MaterialId=material.Id};
            var created=(await service.CreatePartWithEdgeBandsAsync(part,new Dictionary<EdgeSide,Guid>{{EdgeSide.Top,thin.Id},{EdgeSide.Right,thick.Id},{EdgeSide.Bottom,thin.Id},{EdgeSide.Left,thick.Id}})).Value!;
            Assert.Equal(4,created.EdgeBandAssignments.Count);
            await CloseAsync(database);database=CreateDatabase(path);await database.InitializeAsync();bandRepo=new EdgeBandRepository(database);service=new PartService(new PartRepository(database),bandRepo);
            var loaded=(await service.GetPartAsync(created.Id))!;Assert.Equal(4,loaded.EdgeBandAssignments.Count);
            var update=new Part{Name=loaded.Name,Quantity=loaded.Quantity,Length=loaded.Length,Width=loaded.Width,MaterialId=loaded.MaterialId};
            Assert.True((await service.UpdatePartWithEdgeBandsAsync(loaded.Id,update,new Dictionary<EdgeSide,Guid>{{EdgeSide.Right,thin.Id},{EdgeSide.Bottom,thick.Id},{EdgeSide.Left,thick.Id}})).IsSuccess);
            await CloseAsync(database);database=CreateDatabase(path);await database.InitializeAsync();var final=(await new PartService(new PartRepository(database),new EdgeBandRepository(database)).GetPartAsync(created.Id))!;
            Assert.DoesNotContain(final.EdgeBandAssignments,x=>x.Side==EdgeSide.Top);Assert.Equal(thin.Id,final.EdgeBandAssignments.Single(x=>x.Side==EdgeSide.Right).EdgeBandId);Assert.Equal(3,final.EdgeBandAssignments.Count);
        }
        finally{if(database is not null)await CloseAsync(database);foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);}
    }

    [Fact]
    public async Task Aggregate_create_rejects_missing_band_without_creating_part_or_assignments()
    {
        var path=Path.Combine(Path.GetTempPath(),$"fca-part-fail-{Guid.NewGuid():N}.db3");DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();var repo=new PartRepository(database);var service=new PartService(repo,new EdgeBandRepository(database));var elementId=Guid.NewGuid();
            var result=await service.CreatePartWithEdgeBandsAsync(new Part{FurnitureElementId=elementId,Name="P",Quantity=1,Length=1,Width=1,MaterialId=Guid.NewGuid()},new Dictionary<EdgeSide,Guid>{{EdgeSide.Top,Guid.NewGuid()}});
            Assert.Equal(ApplicationErrorCode.NotFound,result.ErrorCode);Assert.Empty(await repo.GetByElementIdAsync(elementId));
            var connection=await database.GetConnectionAsync();Assert.Equal(0,await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM edge_band_assignments"));
        }
        finally{if(database is not null)await CloseAsync(database);foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);}
    }

    [Fact]
    public async Task Real_sqlite_full_part_workflow_survives_reopens_and_preserves_aggregate_rules()
    {
        var path=Path.Combine(Path.GetTempPath(),$"fca-phase11-{Guid.NewGuid():N}.db3");DatabaseService? database=null;
        try
        {
            database=CreateDatabase(path);await database.InitializeAsync();
            var projectService=new ProjectService(new ProjectRepository(database),new FurnitureElementRepository(database));
            var project=(await projectService.CreateProjectAsync(new Project{Name="Test projekat"})).Value!;
            var material=new Material{Name="K110SM Bela",Code="K110SM",Thickness=18};var materialRepo=new MaterialRepository(database);await materialRepo.AddAsync(material);await materialRepo.AddToProjectAsync(new ProjectMaterial{ProjectId=project.Id,MaterialId=material.Id});
            Assert.Equal(material.Id,(await materialRepo.GetProjectMaterialsAsync(project.Id)).Single().Id);
            var element=(await new FurnitureElementService(new FurnitureElementRepository(database)).CreateElementAsync(new FurnitureElement{ProjectId=project.Id,Name="V1",Width=600,Height=700,Depth=300})).Value!;
            var service=new PartService(new PartRepository(database));
            var original=(await service.CreatePartAsync(new Part{FurnitureElementId=element.Id,Name="Specijalna prečka kod zida",Quantity=2,Length=564.5m,Width=100,MaterialId=material.Id,Note="ručno",ValueOrigin=PartValueOrigin.Calculated,IsManuallyModified=true})).Value!;
            Assert.Equal(0,original.SortOrder);Assert.Equal(PartValueOrigin.Manual,original.ValueOrigin);Assert.False(original.IsManuallyModified);Assert.Equal(material.Id,original.MaterialId);
            var edge=new EdgeBand{Name="ABS",Thickness=.8m};await new EdgeBandRepository(database).AddAsync(edge);await new PartRepository(database).SetEdgeBandAsync(original.Id,EdgeSide.Top,edge.Id);
            await CloseAsync(database);

            database=CreateDatabase(path);await database.InitializeAsync();service=new PartService(new PartRepository(database));
            var loaded=await service.GetPartAsync(original.Id);Assert.NotNull(loaded);Assert.Equal("Specijalna prečka kod zida",loaded.Name);Assert.Single(loaded.EdgeBandAssignments);var createdAt=loaded.CreatedAt;
            var update=new Part{Name="Izmenjena prečka",Quantity=3,Length=565,Width=101,MaterialId=material.Id,Note="izmena",ValueOrigin=PartValueOrigin.Calculated,IsManuallyModified=true};
            var updated=(await service.UpdatePartAsync(original.Id,update)).Value!;
            Assert.Equal(original.Id,updated.Id);Assert.Equal(element.Id,updated.FurnitureElementId);Assert.Equal(createdAt,updated.CreatedAt);Assert.Single(updated.EdgeBandAssignments);Assert.Equal(PartValueOrigin.Manual,updated.ValueOrigin);Assert.False(updated.IsManuallyModified);
            await CloseAsync(database);

            database=CreateDatabase(path);await database.InitializeAsync();service=new PartService(new PartRepository(database));
            var persisted=await service.GetPartAsync(original.Id);Assert.Equal(565,persisted!.Length);Assert.Single(persisted.EdgeBandAssignments);
            var duplicate=(await service.DuplicatePartAsync(original.Id)).Value!;
            Assert.NotEqual(original.Id,duplicate.Id);Assert.Equal(1,duplicate.SortOrder);Assert.Single(duplicate.EdgeBandAssignments);Assert.NotEqual(persisted.EdgeBandAssignments[0].Id,duplicate.EdgeBandAssignments[0].Id);
            duplicate.Name="Independent";Assert.True((await service.UpdatePartAsync(duplicate.Id,duplicate)).IsSuccess);Assert.Equal("Izmenjena prečka",(await service.GetPartAsync(original.Id))!.Name);
            Assert.Equal(6,(await service.GetPartsAsync(element.Id)).Sum(x=>x.Quantity));
            Assert.True((await service.DeletePartAsync(duplicate.Id)).IsSuccess);Assert.NotNull(await service.GetPartAsync(original.Id));Assert.Null(await service.GetPartAsync(duplicate.Id));
            var connection=await database.GetConnectionAsync();Assert.Equal(0,await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM edge_band_assignments WHERE part_id=?",duplicate.Id.ToString("D")));
        }
        finally
        {
            if(database is not null)await CloseAsync(database);
            foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);
        }
    }

    private static Part Valid()=>new(){FurnitureElementId=Guid.NewGuid(),Name="Custom",Quantity=1,Length=1,Width=1,MaterialId=Guid.NewGuid()};
    private static Part WithValues(Part value,string? name=null,int? quantity=null,decimal? length=null,decimal? width=null){if(name is not null)value.Name=name;value.Quantity=quantity??value.Quantity;value.Length=length??value.Length;value.Width=width??value.Width;return value;}
    private static DatabaseService CreateDatabase(string path)=>new(path,new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]),NullLogger<DatabaseService>.Instance);
    private static async Task CloseAsync(DatabaseService database)=>await(await database.GetConnectionAsync()).CloseAsync();

    private sealed class InMemoryPartRepository:FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence.IPartRepository
    {
        private readonly Dictionary<Guid,Part> items=[];
        public Task<IReadOnlyList<Part>> GetByElementIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<Part>>(items.Values.Where(x=>x.FurnitureElementId==id).ToArray());
        public Task<Part?> GetByIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult(items.GetValueOrDefault(id));
        public Task AddAsync(Part value,CancellationToken ct=default){items[value.Id]=value;return Task.CompletedTask;}public Task UpdateAsync(Part value,CancellationToken ct=default){items[value.Id]=value;return Task.CompletedTask;}public Task DeleteAsync(Guid id,CancellationToken ct=default){items.Remove(id);return Task.CompletedTask;}
        public Task<Part> DuplicateAsync(Guid id,Guid newId,string name,int sortOrder=0,CancellationToken ct=default)=>throw new NotSupportedException();public Task<IReadOnlyList<EdgeBandAssignment>> GetEdgeAssignmentsAsync(Guid id,CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<EdgeBandAssignment>>([]);public Task SetEdgeBandAsync(Guid partId,EdgeSide side,Guid edgeBandId,CancellationToken ct=default)=>Task.CompletedTask;public Task RemoveEdgeBandAsync(Guid partId,EdgeSide side,CancellationToken ct=default)=>Task.CompletedTask;
    }
}
