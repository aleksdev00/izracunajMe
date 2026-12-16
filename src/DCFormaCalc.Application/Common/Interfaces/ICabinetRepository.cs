using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Common.Interfaces;

public interface ICabinetRepository
{
    Task<IReadOnlyList<Cabinet>> ListByKitchenAsync(Guid kitchenId, CancellationToken cancellationToken = default);

    Task<Cabinet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Cabinet?> GetByIdWithComponentsAsync(Guid id, CancellationToken cancellationToken = default);

    Task AddAsync(Cabinet cabinet, CancellationToken cancellationToken = default);

    Task UpdateAsync(Cabinet cabinet, CancellationToken cancellationToken = default);

    Task DeleteAsync(Cabinet cabinet, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}