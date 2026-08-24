using FurnitureCuttingAssistant.Core.Domain.Entities;
using FurnitureCuttingAssistant.Core.Domain.Enums;

namespace FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;

public interface IPartRepository
{
    Task<IReadOnlyList<Part>> GetByElementIdAsync(Guid elementId, CancellationToken cancellationToken = default);
    Task<Part?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task AddAsync(Part part, CancellationToken cancellationToken = default);
    Task UpdateAsync(Part part, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Part> DuplicateAsync(Guid id, Guid newId, string name, int sortOrder = 0, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EdgeBandAssignment>> GetEdgeAssignmentsAsync(Guid partId, CancellationToken cancellationToken = default);
    Task SetEdgeBandAsync(Guid partId, EdgeSide side, Guid edgeBandId, CancellationToken cancellationToken = default);
    Task RemoveEdgeBandAsync(Guid partId, EdgeSide side, CancellationToken cancellationToken = default);
}
