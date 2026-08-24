using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Application.Services;
using FurnitureCuttingAssistant.Core.Application.Validation;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Tests;

public sealed class ApplicationServiceTests
{
    [Fact]
    public async Task Project_create_validates_sets_equal_timestamps_and_calls_repository()
    {
        var repo=new ProjectFake();var service=new ProjectService(repo,new ElementFake());var project=new Project{Name="  "};
        var invalid=await service.CreateProjectAsync(project);
        Assert.Equal(ApplicationErrorCode.Validation,invalid.ErrorCode);Assert.Contains(invalid.Errors,e=>e.Code==ValidationErrorCode.ProjectNameRequired);Assert.Equal(0,repo.AddCalls);
        project.Name="Kitchen";var valid=await service.CreateProjectAsync(project);
        Assert.True(valid.IsSuccess);Assert.Equal(1,repo.AddCalls);Assert.Equal(project.CreatedAt,project.UpdatedAt);Assert.NotEqual(Guid.Empty,project.Id);
        Assert.Same(project,await service.GetProjectAsync(project.Id));Assert.Single(await service.GetProjectsAsync());
    }

    [Fact]
    public async Task Project_update_preserves_identity_and_created_time_and_missing_is_not_found()
    {
        var repo=new ProjectFake();var id=Guid.NewGuid();var created=DateTimeOffset.UtcNow.AddDays(-2);repo.Items[id]=new(){Id=id,Name="Old",CreatedAt=created,UpdatedAt=created};
        var replacement=new Project{Id=Guid.NewGuid(),Name="New"};var result=await new ProjectService(repo,new ElementFake()).UpdateProjectAsync(id,replacement);
        Assert.True(result.IsSuccess);Assert.Equal(id,replacement.Id);Assert.Equal(created,replacement.CreatedAt);Assert.True(replacement.UpdatedAt>created);
        Assert.Equal(ApplicationErrorCode.NotFound,(await new ProjectService(repo,new ElementFake()).UpdateProjectAsync(Guid.NewGuid(),new(){Name="x"})).ErrorCode);
    }

    [Fact]
    public async Task Project_delete_delegates_and_missing_is_predictable()
    {var repo=new ProjectFake();var p=new Project{Name="x"};repo.Items[p.Id]=p;var s=new ProjectService(repo,new ElementFake());Assert.True((await s.DeleteProjectAsync(p.Id)).IsSuccess);Assert.Equal(1,repo.DeleteCalls);Assert.Equal(ApplicationErrorCode.NotFound,(await s.DeleteProjectAsync(p.Id)).ErrorCode);}

    [Fact]
    public async Task Project_summaries_compose_real_element_counts_without_loading_parts()
    {
        var projects=new ProjectFake();var elements=new ElementFake();var project=new Project{Name="P"};projects.Items[project.Id]=project;
        elements.Items[Guid.NewGuid()]=new(){ProjectId=project.Id,Name="E1",Width=1,Height=1,Depth=1};
        elements.Items[Guid.NewGuid()]=new(){ProjectId=project.Id,Name="E2",Width=1,Height=1,Depth=1};
        var service=new ProjectService(projects,elements);
        Assert.Equal(2,(await service.GetProjectSummariesAsync()).Single().ElementCount);
        Assert.Equal(2,(await service.GetProjectSummaryAsync(project.Id))!.ElementCount);
        Assert.Null(await service.GetProjectSummaryAsync(Guid.NewGuid()));
    }

    [Fact]
    public async Task Element_requires_final_dimensions_and_preserves_relationship_on_update()
    {
        var repo=new ElementFake();var service=new FurnitureElementService(repo);var invalid=new FurnitureElement{Name="E",Width=null,Height=2,Depth=3};
        Assert.Equal(ApplicationErrorCode.Validation,(await service.CreateElementAsync(invalid)).ErrorCode);Assert.Equal(0,repo.AddCalls);
        var projectId=Guid.NewGuid();var element=new FurnitureElement{ProjectId=projectId,Name="E",Width=1,Height=2,Depth=3};Assert.True((await service.CreateElementAsync(element)).IsSuccess);
        var replacement=new FurnitureElement{ProjectId=Guid.NewGuid(),Name="Updated",Width=4,Height=5,Depth=6};Assert.True((await service.UpdateElementAsync(element.Id,replacement)).IsSuccess);Assert.Equal(element.Id,replacement.Id);Assert.Equal(projectId,replacement.ProjectId);
        Assert.Single(await service.GetElementsAsync(projectId));Assert.True((await service.DeleteElementAsync(element.Id)).IsSuccess);
    }

    [Fact]
    public async Task Part_create_is_manual_not_modified_and_invalid_never_persists()
    {
        var repo=new PartFake();var service=new PartService(repo);var invalid=ValidPart();invalid.Length=0;Assert.Equal(ApplicationErrorCode.Validation,(await service.CreatePartAsync(invalid)).ErrorCode);Assert.Equal(0,repo.AddCalls);
        var part=ValidPart();part.ValueOrigin=PartValueOrigin.Calculated;part.IsManuallyModified=true;var result=await service.CreatePartAsync(part);
        Assert.True(result.IsSuccess);Assert.Equal(PartValueOrigin.Manual,part.ValueOrigin);Assert.False(part.IsManuallyModified);Assert.Equal(part.CreatedAt,part.UpdatedAt);
    }

    [Fact]
    public async Task Part_update_preserves_identity_relationship_and_created_time()
    {var repo=new PartFake();var old=ValidPart();old.CreatedAt=DateTimeOffset.UtcNow.AddDays(-1);repo.Items[old.Id]=old;var replacement=ValidPart();var result=await new PartService(repo).UpdatePartAsync(old.Id,replacement);Assert.True(result.IsSuccess);Assert.Equal(old.Id,replacement.Id);Assert.Equal(old.FurnitureElementId,replacement.FurnitureElementId);Assert.Equal(old.CreatedAt,replacement.CreatedAt);Assert.True(replacement.UpdatedAt>old.CreatedAt);}

    [Fact]
    public async Task Part_duplicate_delegates_transactional_repository_and_handles_missing()
    {var repo=new PartFake();var p=ValidPart();repo.Items[p.Id]=p;var service=new PartService(repo);var result=await service.DuplicatePartAsync(p.Id);Assert.True(result.IsSuccess);Assert.Equal(1,repo.DuplicateCalls);Assert.NotEqual(p.Id,result.Value!.Id);Assert.Equal(ApplicationErrorCode.NotFound,(await service.DuplicatePartAsync(Guid.NewGuid())).ErrorCode);Assert.True((await service.DeletePartAsync(p.Id)).IsSuccess);}

    [Fact]
    public async Task Material_validates_decimal_thickness_and_lifecycle()
    {var materials=new MaterialFake();var projects=new ProjectFake();var service=new MaterialService(materials,projects);var bad=new Material{Name="M",Thickness=0};Assert.Equal(ApplicationErrorCode.Validation,(await service.CreateMaterialAsync(bad)).ErrorCode);Assert.Equal(0,materials.AddCalls);var good=new Material{Name="M",Thickness=18.5m};Assert.True((await service.CreateMaterialAsync(good)).IsSuccess);Assert.True((await service.DeactivateMaterialAsync(good.Id)).IsSuccess);Assert.False(good.IsActive);Assert.True((await service.ReactivateMaterialAsync(good.Id)).IsSuccess);Assert.True(good.IsActive);}

    [Fact]
    public async Task Material_project_relation_checks_existence_conflict_and_only_removes_relation()
    {var materials=new MaterialFake();var projects=new ProjectFake();var p=new Project{Name="P"};projects.Items[p.Id]=p;var m=new Material{Name="M",Thickness=18};materials.Items[m.Id]=m;var service=new MaterialService(materials,projects);Assert.True((await service.AddMaterialToProjectAsync(p.Id,m.Id)).IsSuccess);Assert.Equal(ApplicationErrorCode.Conflict,(await service.AddMaterialToProjectAsync(p.Id,m.Id)).ErrorCode);Assert.True((await service.RemoveMaterialFromProjectAsync(p.Id,m.Id)).IsSuccess);Assert.True(materials.Items.ContainsKey(m.Id));Assert.Equal(0,materials.DeactivateCalls);Assert.Equal(ApplicationErrorCode.NotFound,(await service.AddMaterialToProjectAsync(Guid.NewGuid(),m.Id)).ErrorCode);}

    [Fact]
    public async Task EdgeBand_validates_decimal_thickness_and_lifecycle()
    {var bands=new EdgeFake();var service=new EdgeBandService(bands,new PartFake());var bad=new EdgeBand{Name="B",Thickness=0};Assert.Equal(ApplicationErrorCode.Validation,(await service.CreateEdgeBandAsync(bad)).ErrorCode);Assert.Equal(0,bands.AddCalls);var band=new EdgeBand{Name="B",Thickness=.8m};Assert.True((await service.CreateEdgeBandAsync(band)).IsSuccess);Assert.True((await service.DeactivateEdgeBandAsync(band.Id)).IsSuccess);Assert.True((await service.ReactivateEdgeBandAsync(band.Id)).IsSuccess);}

    [Fact]
    public async Task Edge_assigns_multiple_sides_replaces_and_removes()
    {var bands=new EdgeFake();var parts=new PartFake();var p=ValidPart();parts.Items[p.Id]=p;var b1=new EdgeBand{Name="1",Thickness=.8m};var b2=new EdgeBand{Name="2",Thickness=2};bands.Items[b1.Id]=b1;bands.Items[b2.Id]=b2;var s=new EdgeBandService(bands,parts);Assert.True((await s.SetEdgeBandAsync(p.Id,EdgeSide.Top,b1.Id)).IsSuccess);Assert.True((await s.SetEdgeBandAsync(p.Id,EdgeSide.Right,b1.Id)).IsSuccess);Assert.True((await s.SetEdgeBandAsync(p.Id,EdgeSide.Top,b2.Id)).IsSuccess);Assert.Equal(b2.Id,(await s.GetAssignmentsAsync(p.Id)).Single(a=>a.Side==EdgeSide.Top).EdgeBandId);Assert.True((await s.RemoveEdgeBandAsync(p.Id,EdgeSide.Top)).IsSuccess);Assert.DoesNotContain(await s.GetAssignmentsAsync(p.Id),a=>a.Side==EdgeSide.Top);}

    [Fact]
    public async Task Edge_assignment_rejects_invalid_side_and_missing_references()
    {var bands=new EdgeFake();var parts=new PartFake();var service=new EdgeBandService(bands,parts);var invalid=await service.SetEdgeBandAsync(Guid.NewGuid(),(EdgeSide)999,Guid.NewGuid());Assert.Equal(ApplicationErrorCode.Validation,invalid.ErrorCode);Assert.Equal(0,parts.SetCalls);var missing=await service.SetEdgeBandAsync(Guid.NewGuid(),EdgeSide.Top,Guid.NewGuid());Assert.Equal(ApplicationErrorCode.NotFound,missing.ErrorCode);Assert.Equal(ApplicationErrorCode.NotFound,(await service.RemoveEdgeBandAsync(Guid.NewGuid(),EdgeSide.Right)).ErrorCode);}

    private static Part ValidPart()=>new(){FurnitureElementId=Guid.NewGuid(),Name="Side",Quantity=1,Length=700,Width=300,MaterialId=Guid.NewGuid()};

    private sealed class ProjectFake:IProjectRepository
    {public Dictionary<Guid,Project> Items{get;}=[];public int AddCalls;public int DeleteCalls;public Task<IReadOnlyList<Project>> GetAllAsync(CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<Project>>(Items.Values.ToList());public Task<IReadOnlyList<Project>> SearchAsync(bool archived,string? search,CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<Project>>(Items.Values.Where(x=>x.IsArchived==archived&&(string.IsNullOrWhiteSpace(search)||x.Name.Contains(search.Trim(),StringComparison.OrdinalIgnoreCase))).ToList());public Task<Project?> GetByIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult(Items.GetValueOrDefault(id));public Task AddAsync(Project p,CancellationToken ct=default){AddCalls++;Items[p.Id]=p;return Task.CompletedTask;}public Task UpdateAsync(Project p,CancellationToken ct=default){Items[p.Id]=p;return Task.CompletedTask;}public Task SetArchivedAsync(Guid id,bool archived,CancellationToken ct=default){Items[id].IsArchived=archived;return Task.CompletedTask;}public Task DeleteAsync(Guid id,CancellationToken ct=default){DeleteCalls++;Items.Remove(id);return Task.CompletedTask;}}
    private sealed class ElementFake:IFurnitureElementRepository
    {public Dictionary<Guid,FurnitureElement> Items{get;}=[];public int AddCalls;public Task<IReadOnlyList<FurnitureElement>> GetByProjectIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<FurnitureElement>>(Items.Values.Where(x=>x.ProjectId==id).ToList());public Task<FurnitureElement?> GetByIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult(Items.GetValueOrDefault(id));public Task AddAsync(FurnitureElement e,CancellationToken ct=default){AddCalls++;Items[e.Id]=e;return Task.CompletedTask;}public Task UpdateAsync(FurnitureElement e,CancellationToken ct=default){Items[e.Id]=e;return Task.CompletedTask;}public Task<FurnitureElement> DuplicateAsync(Guid id,Guid newId,string name,int sort,CancellationToken ct=default){var s=Items[id];var d=new FurnitureElement{Id=newId,ProjectId=s.ProjectId,Name=name,Width=s.Width,Height=s.Height,Depth=s.Depth,Note=s.Note,SortOrder=sort};Items[newId]=d;return Task.FromResult(d);}public Task DeleteAsync(Guid id,CancellationToken ct=default){Items.Remove(id);return Task.CompletedTask;}}
    private sealed class PartFake:IPartRepository
    {public Dictionary<Guid,Part> Items{get;}=[];public int AddCalls;public int DuplicateCalls;public int SetCalls;private readonly Dictionary<(Guid,EdgeSide),EdgeBandAssignment> assignments=[];public Task<IReadOnlyList<Part>> GetByElementIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<Part>>(Items.Values.Where(x=>x.FurnitureElementId==id).ToList());public Task<Part?> GetByIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult(Items.GetValueOrDefault(id));public Task AddAsync(Part p,CancellationToken ct=default){AddCalls++;Items[p.Id]=p;return Task.CompletedTask;}public Task UpdateAsync(Part p,CancellationToken ct=default){Items[p.Id]=p;return Task.CompletedTask;}public Task DeleteAsync(Guid id,CancellationToken ct=default){Items.Remove(id);return Task.CompletedTask;}public Task<Part> DuplicateAsync(Guid id,Guid newId,string name,int sortOrder,CancellationToken ct=default){DuplicateCalls++;var p=Items[id];var copy=new Part{Id=newId,FurnitureElementId=p.FurnitureElementId,Name=name,Quantity=p.Quantity,Length=p.Length,Width=p.Width,MaterialId=p.MaterialId,Note=p.Note,ValueOrigin=p.ValueOrigin,SortOrder=sortOrder,EdgeBandAssignments=p.EdgeBandAssignments.Select(a=>new EdgeBandAssignment{Id=Guid.NewGuid(),PartId=newId,Side=a.Side,EdgeBandId=a.EdgeBandId}).ToList()};Items[newId]=copy;return Task.FromResult(copy);}public Task<IReadOnlyList<EdgeBandAssignment>> GetEdgeAssignmentsAsync(Guid id,CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<EdgeBandAssignment>>(assignments.Values.Where(x=>x.PartId==id).ToList());public Task SetEdgeBandAsync(Guid partId,EdgeSide side,Guid bandId,CancellationToken ct=default){SetCalls++;assignments[(partId,side)]=new(){PartId=partId,Side=side,EdgeBandId=bandId};return Task.CompletedTask;}public Task RemoveEdgeBandAsync(Guid partId,EdgeSide side,CancellationToken ct=default){assignments.Remove((partId,side));return Task.CompletedTask;}}
    private sealed class MaterialFake:IMaterialRepository
    {public Dictionary<Guid,Material> Items{get;}=[];public int AddCalls;public int DeactivateCalls;private readonly HashSet<(Guid,Guid)> relations=[];public Task<IReadOnlyList<Material>> GetAllActiveAsync(CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<Material>>(Items.Values.Where(x=>x.IsActive).ToList());public Task<Material?> GetByIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult(Items.GetValueOrDefault(id));public Task<IReadOnlyList<Material>> SearchAsync(string? q,CancellationToken ct=default)=>GetAllActiveAsync(ct);public Task AddAsync(Material m,CancellationToken ct=default){AddCalls++;Items[m.Id]=m;return Task.CompletedTask;}public Task UpdateAsync(Material m,CancellationToken ct=default){Items[m.Id]=m;return Task.CompletedTask;}public Task DeactivateAsync(Guid id,CancellationToken ct=default){DeactivateCalls++;Items[id].IsActive=false;return Task.CompletedTask;}public Task ReactivateAsync(Guid id,CancellationToken ct=default){Items[id].IsActive=true;return Task.CompletedTask;}public Task<IReadOnlyList<Material>> GetProjectMaterialsAsync(Guid id,CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<Material>>(relations.Where(x=>x.Item1==id).Select(x=>Items[x.Item2]).ToList());public Task AddToProjectAsync(ProjectMaterial pm,CancellationToken ct=default){relations.Add((pm.ProjectId,pm.MaterialId));return Task.CompletedTask;}public Task RemoveFromProjectAsync(Guid p,Guid m,CancellationToken ct=default){relations.Remove((p,m));return Task.CompletedTask;}}
    private sealed class EdgeFake:IEdgeBandRepository
    {public Dictionary<Guid,EdgeBand> Items{get;}=[];public int AddCalls;public Task<IReadOnlyList<EdgeBand>> GetAllActiveAsync(CancellationToken ct=default)=>Task.FromResult<IReadOnlyList<EdgeBand>>(Items.Values.Where(x=>x.IsActive).ToList());public Task<EdgeBand?> GetByIdAsync(Guid id,CancellationToken ct=default)=>Task.FromResult(Items.GetValueOrDefault(id));public Task<IReadOnlyList<EdgeBand>> SearchAsync(string? q,CancellationToken ct=default)=>GetAllActiveAsync(ct);public Task AddAsync(EdgeBand b,CancellationToken ct=default){AddCalls++;Items[b.Id]=b;return Task.CompletedTask;}public Task UpdateAsync(EdgeBand b,CancellationToken ct=default){Items[b.Id]=b;return Task.CompletedTask;}public Task DeactivateAsync(Guid id,CancellationToken ct=default){Items[id].IsActive=false;return Task.CompletedTask;}public Task ReactivateAsync(Guid id,CancellationToken ct=default){Items[id].IsActive=true;return Task.CompletedTask;}}
}
