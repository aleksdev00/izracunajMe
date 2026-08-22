using FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;
using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Validation;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public sealed class MaterialService(IMaterialRepository materials,IProjectRepository projects):IMaterialService
{
    public Task<IReadOnlyList<Material>> GetActiveMaterialsAsync(CancellationToken ct=default)=>materials.GetAllActiveAsync(ct);
    public Task<Material?> GetMaterialAsync(Guid id,CancellationToken ct=default)=>materials.GetByIdAsync(id,ct);
    public Task<IReadOnlyList<Material>> SearchMaterialsAsync(string? query,CancellationToken ct=default)=>materials.SearchAsync(query,ct);
    public Task<IReadOnlyList<Material>> GetProjectMaterialsAsync(Guid projectId,CancellationToken ct=default)=>materials.GetProjectMaterialsAsync(projectId,ct);
    public async Task<ApplicationResult<Material>> CreateMaterialAsync(Material material,CancellationToken ct=default)
    {var v=MaterialValidator.Validate(material);if(!v.IsValid)return ApplicationResult<Material>.ValidationFailure(v);if(material.Id==Guid.Empty)material.Id=Guid.NewGuid();var now=DateTimeOffset.UtcNow;material.CreatedAt=material.UpdatedAt=now;material.IsActive=true;await materials.AddAsync(material,ct);return ApplicationResult<Material>.Success(material);}
    public async Task<ApplicationResult<Material>> UpdateMaterialAsync(Guid id,Material material,CancellationToken ct=default)
    {var v=MaterialValidator.Validate(material);if(!v.IsValid)return ApplicationResult<Material>.ValidationFailure(v);var old=await materials.GetByIdAsync(id,ct);if(old is null)return ApplicationResult<Material>.NotFound();material.Id=id;material.CreatedAt=old.CreatedAt;material.UpdatedAt=DateTimeOffset.UtcNow;await materials.UpdateAsync(material,ct);return ApplicationResult<Material>.Success(material);}
    public async Task<ApplicationResult<bool>> DeactivateMaterialAsync(Guid id,CancellationToken ct=default)
    {if(await materials.GetByIdAsync(id,ct) is null)return ApplicationResult<bool>.NotFound();await materials.DeactivateAsync(id,ct);return ApplicationResult<bool>.Success(true);}
    public async Task<ApplicationResult<bool>> ReactivateMaterialAsync(Guid id,CancellationToken ct=default)
    {if(await materials.GetByIdAsync(id,ct) is null)return ApplicationResult<bool>.NotFound();await materials.ReactivateAsync(id,ct);return ApplicationResult<bool>.Success(true);}
    public async Task<ApplicationResult<bool>> AddMaterialToProjectAsync(Guid projectId,Guid materialId,CancellationToken ct=default)
    {if(await projects.GetByIdAsync(projectId,ct) is null||await materials.GetByIdAsync(materialId,ct) is null)return ApplicationResult<bool>.NotFound();var assigned=await materials.GetProjectMaterialsAsync(projectId,ct);if(assigned.Any(x=>x.Id==materialId))return ApplicationResult<bool>.Conflict();await materials.AddToProjectAsync(new(){ProjectId=projectId,MaterialId=materialId},ct);return ApplicationResult<bool>.Success(true);}
    public async Task<ApplicationResult<bool>> RemoveMaterialFromProjectAsync(Guid projectId,Guid materialId,CancellationToken ct=default)
    {if(await projects.GetByIdAsync(projectId,ct) is null||await materials.GetByIdAsync(materialId,ct) is null)return ApplicationResult<bool>.NotFound();var assigned=await materials.GetProjectMaterialsAsync(projectId,ct);if(!assigned.Any(x=>x.Id==materialId))return ApplicationResult<bool>.NotFound();await materials.RemoveFromProjectAsync(projectId,materialId,ct);return ApplicationResult<bool>.Success(true);}
}
