using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;
using FurnitureCuttingAssistant.Data.Database;
using FurnitureCuttingAssistant.Data.Migrations;
using FurnitureCuttingAssistant.Data.Repositories;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace FurnitureCuttingAssistant.Tests;

public sealed class RepositoryIntegrationTests
{
    [Fact]
    public async Task ProjectCrudOrdersAndCascadesOwnedGraph()
    {
        await using var d=await Db.CreateAsync(); var r=new ProjectRepository(d.Service);
        var old=Project("old",1); var recent=Project("recent",2); await r.AddAsync(old); await r.AddAsync(recent);
        Assert.Equal([recent.Id,old.Id],(await r.GetAllAsync()).Select(x=>x.Id));
        old.Name="changed"; old.Note="note"; old.UpdatedAt=old.UpdatedAt.AddDays(3); await r.UpdateAsync(old);
        var loaded=await r.GetByIdAsync(old.Id); Assert.Equal("changed",loaded!.Name); Assert.Equal(old.CreatedAt,loaded.CreatedAt); Assert.Empty(loaded.Elements);
        var c=await d.Service.GetConnectionAsync(); await c.ExecuteAsync("INSERT INTO furniture_elements(id,project_id,name,sort_order,created_at,updated_at) VALUES(?,?,?,?,?,?)",Guid.NewGuid().ToString("D"),old.Id.ToString("D"),"generic",0,Time(old.CreatedAt),Time(old.UpdatedAt));
        await r.DeleteAsync(old.Id); Assert.Null(await r.GetByIdAsync(old.Id)); Assert.Equal(0,await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM furniture_elements WHERE project_id=?",old.Id.ToString("D")));
    }

    [Fact]
    public async Task ElementCrudUsesStableOrderingAndMetadataOnlyLoading()
    {
        await using var d=await Db.CreateAsync(); var pr=new ProjectRepository(d.Service);var er=new FurnitureElementRepository(d.Service);var p=Project("p",0);await pr.AddAsync(p);
        var b=Element(p.Id,"b",2);var a=Element(p.Id,"a",1);await er.AddAsync(b);await er.AddAsync(a);
        var list=await er.GetByProjectIdAsync(p.Id);Assert.Equal([a.Id,b.Id],list.Select(x=>x.Id));Assert.All(list,x=>Assert.Empty(x.Parts));
        a.Name="updated";a.Width=601.5m;a.Height=702m;a.Depth=303m;a.Note="n";await er.UpdateAsync(a);var got=await er.GetByIdAsync(a.Id);Assert.Equal((601.5m,702m,303m),(got!.Width,got.Height,got.Depth));
        await er.DeleteAsync(a.Id);Assert.Null(await er.GetByIdAsync(a.Id));
    }

    [Fact]
    public async Task MaterialCatalogSearchActivationAndProjectRelationshipWork()
    {
        await using var d=await Db.CreateAsync();var mr=new MaterialRepository(d.Service);var pr=new ProjectRepository(d.Service);var p=Project("p",0);await pr.AddAsync(p);
        var m=Material("Walnut Board","W-42",18.5m);await mr.AddAsync(m);Assert.Equal(18.5m,(await mr.GetByIdAsync(m.Id))!.Thickness);Assert.Single(await mr.SearchAsync("walnut"));Assert.Single(await mr.SearchAsync("w-42"));
        await mr.AddToProjectAsync(new(){ProjectId=p.Id,MaterialId=m.Id,SortOrder=2});Assert.Single(await mr.GetProjectMaterialsAsync(p.Id));await Assert.ThrowsAsync<SQLiteException>(()=>mr.AddToProjectAsync(new(){ProjectId=p.Id,MaterialId=m.Id}));
        await mr.DeactivateAsync(m.Id);Assert.Empty(await mr.GetAllActiveAsync());Assert.False((await mr.GetByIdAsync(m.Id))!.IsActive);await mr.ReactivateAsync(m.Id);Assert.Single(await mr.GetAllActiveAsync());await mr.RemoveFromProjectAsync(p.Id,m.Id);Assert.Empty(await mr.GetProjectMaterialsAsync(p.Id));
    }

    [Fact]
    public async Task PartAggregateAssignmentsDuplicateAndCascadeRoundTripExactly()
    {
        await using var d=await Db.CreateAsync();var (partRepo,edgeRepo,part,top,right)=await CreatePartGraph(d);
        var got=await partRepo.GetByIdAsync(part.Id);Assert.Equal((3,725.25m,412.75m,PartValueOrigin.Template,true,7),(got!.Quantity,got.Length,got.Width,got.ValueOrigin,got.IsManuallyModified,got.SortOrder));Assert.Equal([EdgeSide.Top,EdgeSide.Right],got.EdgeBandAssignments.Select(x=>x.Side));
        await partRepo.SetEdgeBandAsync(part.Id,EdgeSide.Top,right.Id);Assert.Equal(right.Id,(await partRepo.GetEdgeAssignmentsAsync(part.Id)).Single(x=>x.Side==EdgeSide.Top).EdgeBandId);await partRepo.RemoveEdgeBandAsync(part.Id,EdgeSide.Right);Assert.Single(await partRepo.GetEdgeAssignmentsAsync(part.Id));
        await partRepo.SetEdgeBandAsync(part.Id,EdgeSide.Bottom,top.Id);await partRepo.SetEdgeBandAsync(part.Id,EdgeSide.Left,right.Id);var copy=await partRepo.DuplicateAsync(part.Id,Guid.NewGuid(),part.Name+" - kopija");Assert.NotEqual(part.Id,copy.Id);Assert.Equal(3,copy.EdgeBandAssignments.Count);Assert.All(copy.EdgeBandAssignments,x=>Assert.Equal(copy.Id,x.PartId));Assert.DoesNotContain(copy.EdgeBandAssignments,x=>got.EdgeBandAssignments.Any(y=>y.Id==x.Id));
        await edgeRepo.DeactivateAsync(top.Id);Assert.Contains((await partRepo.GetByIdAsync(part.Id))!.EdgeBandAssignments,x=>x.EdgeBandId==top.Id);await partRepo.DeleteAsync(part.Id);Assert.Empty(await partRepo.GetEdgeAssignmentsAsync(part.Id));
    }

    [Fact]
    public async Task DatabaseReopenRestoresCompleteGraphAndCanonicalSides()
    {
        var path=Path.Combine(Path.GetTempPath(),$"fca-repo-{Guid.NewGuid():N}.db3");
        try { var first=await Db.CreateAsync(path);var (_,_,part,_,_)=await CreatePartGraph(first);await first.CloseAsync();var second=await Db.CreateAsync(path);var loaded=await new PartRepository(second.Service).GetByIdAsync(part.Id);Assert.NotNull(loaded);Assert.Equal(part.MaterialId,loaded.MaterialId);Assert.Equal([EdgeSide.Top,EdgeSide.Right],loaded.EdgeBandAssignments.Select(x=>x.Side));await second.DisposeAsync(); }
        finally { DeleteFiles(path); }
    }

    private static async Task<(PartRepository,EdgeBandRepository,Part,EdgeBand,EdgeBand)> CreatePartGraph(Db d)
    {
        var pr=new ProjectRepository(d.Service);var er=new FurnitureElementRepository(d.Service);var mr=new MaterialRepository(d.Service);var br=new EdgeBandRepository(d.Service);var rr=new PartRepository(d.Service);
        var p=Project("graph",0);var e=Element(p.Id,"element",0);var m=Material("mat","M",18.5m);var top=Band("top","T",.8m);var right=Band("right","R",2m);await pr.AddAsync(p);await mr.AddAsync(m);await er.AddAsync(e);await br.AddAsync(top);await br.AddAsync(right);
        var part=new Part{FurnitureElementId=e.Id,Name="panel",Quantity=3,Length=725.25m,Width=412.75m,MaterialId=m.Id,ValueOrigin=PartValueOrigin.Template,IsManuallyModified=true,SortOrder=7};part.EdgeBandAssignments=[new(){PartId=part.Id,Side=EdgeSide.Top,EdgeBandId=top.Id},new(){PartId=part.Id,Side=EdgeSide.Right,EdgeBandId=right.Id}];await rr.AddAsync(part);return(rr,br,part,top,right);
    }
    private static Project Project(string n,int days)=>new(){Name=n,CreatedAt=DateTimeOffset.Parse("2026-01-01T00:00:00Z"),UpdatedAt=DateTimeOffset.Parse("2026-01-01T00:00:00Z").AddDays(days)};
    private static FurnitureElement Element(Guid p,string n,int sort)=>new(){ProjectId=p,Name=n,Width=600,Height=700,Depth=300,SortOrder=sort};
    private static Material Material(string n,string c,decimal t)=>new(){Name=n,Code=c,Type=MaterialType.Mdf,Thickness=t,IsCustom=true};
    private static EdgeBand Band(string n,string c,decimal t)=>new(){Name=n,Code=c,Type=EdgeBandType.Abs,Thickness=t,IsCustom=true};
    private static string Time(DateTimeOffset v)=>v.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'");
    private static void DeleteFiles(string p){foreach(var x in new[]{p,p+"-wal",p+"-shm"})if(File.Exists(x))File.Delete(x);}
    private sealed class Db(string path,DatabaseService service):IAsyncDisposable
    {
        public DatabaseService Service{get;}=service;public static async Task<Db>CreateAsync(string? path=null){path??=Path.Combine(Path.GetTempPath(),$"fca-repo-{Guid.NewGuid():N}.db3");var s=new DatabaseService(path,new MigrationRunner([new Migration001InitialSchema(), new Migration003ProjectArchive()]),NullLogger<DatabaseService>.Instance);await s.InitializeAsync();return new(path,s);}public async Task CloseAsync(){await (await Service.GetConnectionAsync()).CloseAsync();}public async ValueTask DisposeAsync(){await (await Service.GetConnectionAsync()).CloseAsync();DeleteFiles(path);}
    }
}
