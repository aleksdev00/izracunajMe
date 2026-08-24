using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using FurnitureCuttingAssistant.Features.EdgeBanding;
using FurnitureCuttingAssistant.Features.Shared.Presentation;
using Microsoft.Extensions.Logging.Abstractions;

namespace FurnitureCuttingAssistant.Tests;

public sealed class EdgeBandWorkflowTests
{
    [Theory]
    [InlineData(EdgeSide.Top,"Gore","Gornja ivica")]
    [InlineData(EdgeSide.Right,"Desno","Desna ivica")]
    [InlineData(EdgeSide.Bottom,"Dole","Donja ivica")]
    [InlineData(EdgeSide.Left,"Levo","Leva ivica")]
    public void Edge_sides_have_canonical_Serbian_presentation(EdgeSide side,string name,string title)
    {Assert.Equal(name,EdgeBandPresentation.SideName(side));Assert.Equal(title,EdgeBandPresentation.EdgeTitle(side));}

    [Theory]
    [InlineData(EdgeBandType.Abs,"ABS")][InlineData(EdgeBandType.Pvc,"PVC")][InlineData(EdgeBandType.Melamine,"Melaminski")][InlineData(EdgeBandType.Veneer,"Furnirski")][InlineData(EdgeBandType.Other,"Ostalo")]
    public void Edge_band_types_have_Serbian_presentation_without_changing_domain_value(EdgeBandType type,string expected)=>Assert.Equal(expected,EdgeBandPresentation.TypeName(type));

    [Theory][InlineData("0.8",.8)][InlineData("0,8",.8)][InlineData("2",2)][InlineData("2,0",2)]
    public void Edge_band_thickness_accepts_workshop_decimal_formats(string text,decimal expected){Assert.True(NumericPresentation.TryParseDecimal(text,out var actual));Assert.Equal(expected,actual);}

    [Fact]
    public void Edge_band_validation_messages_are_Serbian()
    {Assert.Equal("Unesi naziv kanta.",EdgeBandPresentation.Message(ValidationErrorCode.EdgeBandNameRequired));Assert.Equal("Debljina kanta mora biti veća od 0.",EdgeBandPresentation.Message(ValidationErrorCode.EdgeBandThicknessInvalid));}

    [Fact]
    public async Task Real_sqlite_complete_edge_banding_workflow_persists_replace_remove_dimensions_duplicate_inactive_and_custom_search()
    {
        var path=Path.Combine(Path.GetTempPath(),$"fca-edge-{Guid.NewGuid():N}.db3");DatabaseService? db=null;
        try
        {
            db=CreateDb(path);await db.InitializeAsync();var graph=await CreateGraphAsync(db);var service=Service(db);
            Assert.True((await service.SetEdgeBandAsync(graph.Part.Id,EdgeSide.Top,graph.Thin.Id)).IsSuccess);
            Assert.True((await service.SetEdgeBandAsync(graph.Part.Id,EdgeSide.Right,graph.Thick.Id)).IsSuccess);
            Assert.True((await service.SetEdgeBandAsync(graph.Part.Id,EdgeSide.Bottom,graph.Thin.Id)).IsSuccess);
            Assert.True((await service.SetEdgeBandAsync(graph.Part.Id,EdgeSide.Left,graph.Thick.Id)).IsSuccess);
            Assert.Equal(new[]{EdgeSide.Top,EdgeSide.Right,EdgeSide.Bottom,EdgeSide.Left},(await service.GetAssignmentsAsync(graph.Part.Id)).Select(x=>x.Side));
            Assert.Equal(graph.Thin.Id,(await service.GetAssignmentsAsync(graph.Part.Id)).Single(x=>x.Side==EdgeSide.Top).EdgeBandId);
            Assert.Equal(graph.Thick.Id,(await service.GetAssignmentsAsync(graph.Part.Id)).Single(x=>x.Side==EdgeSide.Right).EdgeBandId);
            await CloseAsync(db);

            db=CreateDb(path);await db.InitializeAsync();service=Service(db);
            Assert.Equal(4,(await service.GetAssignmentsAsync(graph.Part.Id)).Count);
            Assert.True((await service.SetEdgeBandAsync(graph.Part.Id,EdgeSide.Right,graph.Thin.Id)).IsSuccess);
            Assert.Single(await service.GetAssignmentsAsync(graph.Part.Id),x=>x.Side==EdgeSide.Right);
            Assert.True((await service.RemoveEdgeBandAsync(graph.Part.Id,EdgeSide.Top)).IsSuccess);
            Assert.DoesNotContain(await service.GetAssignmentsAsync(graph.Part.Id),x=>x.Side==EdgeSide.Top);
            var partService=new PartService(new PartRepository(db));var loaded=(await partService.GetPartAsync(graph.Part.Id))!;loaded.Length=700;Assert.True((await partService.UpdatePartAsync(loaded.Id,loaded)).IsSuccess);Assert.DoesNotContain((await partService.GetPartAsync(loaded.Id))!.EdgeBandAssignments,x=>x.Side==EdgeSide.Top);Assert.Contains((await partService.GetPartAsync(loaded.Id))!.EdgeBandAssignments,x=>x.Side==EdgeSide.Right);
            var duplicate=(await partService.DuplicatePartAsync(loaded.Id)).Value!;Assert.Equal((await service.GetAssignmentsAsync(loaded.Id)).Select(x=>(x.Side,x.EdgeBandId)),(await service.GetAssignmentsAsync(duplicate.Id)).Select(x=>(x.Side,x.EdgeBandId)));
            Assert.True((await service.SetEdgeBandAsync(duplicate.Id,EdgeSide.Right,graph.Thick.Id)).IsSuccess);Assert.Equal(graph.Thin.Id,(await service.GetAssignmentsAsync(loaded.Id)).Single(x=>x.Side==EdgeSide.Right).EdgeBandId);Assert.Equal(graph.Thick.Id,(await service.GetAssignmentsAsync(duplicate.Id)).Single(x=>x.Side==EdgeSide.Right).EdgeBandId);
            Assert.True((await service.DeactivateEdgeBandAsync(graph.Thin.Id)).IsSuccess);Assert.NotNull(await service.GetEdgeBandAsync(graph.Thin.Id));Assert.False((await service.GetEdgeBandAsync(graph.Thin.Id))!.IsActive);Assert.DoesNotContain(await service.GetActiveEdgeBandsAsync(),x=>x.Id==graph.Thin.Id);Assert.Contains(await service.GetAssignmentsAsync(loaded.Id),x=>x.EdgeBandId==graph.Thin.Id);
            var custom=new EdgeBand{Name="ABS Hrast",Code="HRAST-08",Type=EdgeBandType.Abs,Thickness=.8m,IsCustom=true};Assert.True((await service.CreateEdgeBandAsync(custom)).IsSuccess);Assert.Equal(custom.Id,(await service.SearchEdgeBandsAsync("hrast")).Single().Id);Assert.Equal(custom.Id,(await service.SearchEdgeBandsAsync("HRAST-08")).Single().Id);
            var before=(await service.GetActiveEdgeBandsAsync()).Count;var invalid=await service.CreateEdgeBandAsync(new EdgeBand{Name="",Type=EdgeBandType.Other,Thickness=0});Assert.Equal(ApplicationErrorCode.Validation,invalid.ErrorCode);Assert.Equal(before,(await service.GetActiveEdgeBandsAsync()).Count);
            await CloseAsync(db);

            db=CreateDb(path);await db.InitializeAsync();service=Service(db);var final=await service.GetAssignmentsAsync(graph.Part.Id);Assert.Equal(3,final.Count);Assert.DoesNotContain(final,x=>x.Side==EdgeSide.Top);Assert.Equal(graph.Thin.Id,final.Single(x=>x.Side==EdgeSide.Right).EdgeBandId);Assert.Equal(custom.Id,(await service.SearchEdgeBandsAsync("hrast")).Single().Id);
        }
        finally{if(db is not null)await CloseAsync(db);foreach(var file in new[]{path,path+"-wal",path+"-shm"})if(File.Exists(file))File.Delete(file);}
    }

    static EdgeBandService Service(DatabaseService db)=>new(new EdgeBandRepository(db),new PartRepository(db));
    static DatabaseService CreateDb(string path)=>new(path,new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]),NullLogger<DatabaseService>.Instance);
    static async Task CloseAsync(DatabaseService db)=>await(await db.GetConnectionAsync()).CloseAsync();
    static async Task<(Part Part,EdgeBand Thin,EdgeBand Thick)> CreateGraphAsync(DatabaseService db)
    {
        var project=new Project{Name="Kuhinja"};await new ProjectRepository(db).AddAsync(project);var element=new FurnitureElement{ProjectId=project.Id,Name="V1",Width=600,Height=700,Depth=300};await new FurnitureElementRepository(db).AddAsync(element);var material=new Material{Name="K110SM",Code="K110SM",Type=MaterialType.Chipboard,Thickness=18};await new MaterialRepository(db).AddAsync(material);var part=new Part{FurnitureElementId=element.Id,Name="Polica",Quantity=2,Length=564,Width=280,MaterialId=material.Id};await new PartRepository(db).AddAsync(part);var thin=new EdgeBand{Name="ABS Bela 0.8 mm",Type=EdgeBandType.Abs,Thickness=.8m};var thick=new EdgeBand{Name="ABS Bela 2.0 mm",Type=EdgeBandType.Abs,Thickness=2};var repo=new EdgeBandRepository(db);await repo.AddAsync(thin);await repo.AddAsync(thick);return(part,thin,thick);
    }
}
