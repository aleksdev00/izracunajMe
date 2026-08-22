using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Application.Services;

public interface IMaterialService
{
    Task<IReadOnlyList<Material>> GetActiveMaterialsAsync(CancellationToken cancellationToken=default);
    Task<Material?> GetMaterialAsync(Guid id,CancellationToken cancellationToken=default);
    Task<IReadOnlyList<Material>> SearchMaterialsAsync(string? query,CancellationToken cancellationToken=default);
    Task<ApplicationResult<Material>> CreateMaterialAsync(Material material,CancellationToken cancellationToken=default);
    Task<ApplicationResult<Material>> UpdateMaterialAsync(Guid id,Material material,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> DeactivateMaterialAsync(Guid id,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> ReactivateMaterialAsync(Guid id,CancellationToken cancellationToken=default);
    Task<IReadOnlyList<Material>> GetProjectMaterialsAsync(Guid projectId,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> AddMaterialToProjectAsync(Guid projectId,Guid materialId,CancellationToken cancellationToken=default);
    Task<ApplicationResult<bool>> RemoveMaterialFromProjectAsync(Guid projectId,Guid materialId,CancellationToken cancellationToken=default);
}
