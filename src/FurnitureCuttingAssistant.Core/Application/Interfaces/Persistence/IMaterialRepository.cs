using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;

public interface IMaterialRepository
{
    Task<IReadOnlyList<Material>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<Material?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Material>> SearchAsync(string? query, CancellationToken cancellationToken = default);
    Task AddAsync(Material material, CancellationToken cancellationToken = default);
    Task UpdateAsync(Material material, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task ReactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Material>> GetProjectMaterialsAsync(Guid projectId, CancellationToken cancellationToken = default);
    Task AddToProjectAsync(ProjectMaterial projectMaterial, CancellationToken cancellationToken = default);
    Task RemoveFromProjectAsync(Guid projectId, Guid materialId, CancellationToken cancellationToken = default);
}
