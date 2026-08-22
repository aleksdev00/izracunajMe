using FurnitureCuttingAssistant.Core.Domain.Entities;

namespace FurnitureCuttingAssistant.Core.Application.Interfaces.Persistence;

public interface IEdgeBandRepository
{
    Task<IReadOnlyList<EdgeBand>> GetAllActiveAsync(CancellationToken cancellationToken = default);
    Task<EdgeBand?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<EdgeBand>> SearchAsync(string? query, CancellationToken cancellationToken = default);
    Task AddAsync(EdgeBand edgeBand, CancellationToken cancellationToken = default);
    Task UpdateAsync(EdgeBand edgeBand, CancellationToken cancellationToken = default);
    Task DeactivateAsync(Guid id, CancellationToken cancellationToken = default);
    Task ReactivateAsync(Guid id, CancellationToken cancellationToken = default);
}
