using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Common.Interfaces;

public interface IConstructionRuleRepository
{
    Task<IReadOnlyList<ConstructionRule>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken = default);

    Task<ConstructionRule?> GetByIdForOwnerAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default);

    Task<ConstructionRule?> GetDefaultForUserAsync(Guid ownerUserId, CancellationToken cancellationToken = default);

    Task AddAsync(ConstructionRule rule, CancellationToken cancellationToken = default);

    Task UpdateAsync(ConstructionRule rule, CancellationToken cancellationToken = default);

    Task DeleteAsync(ConstructionRule rule, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}