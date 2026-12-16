using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Common.Interfaces;

public interface IKitchenRepository
{
    Task<IReadOnlyList<Kitchen>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default);

    Task<Kitchen?> GetByIdForOwnerAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default);

    Task AddAsync(Kitchen kitchen, CancellationToken cancellationToken = default);

    Task UpdateAsync(Kitchen kitchen, CancellationToken cancellationToken = default);

    Task DeleteAsync(Kitchen kitchen, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}