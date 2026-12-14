using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Common.Interfaces;

/// <summary>
/// Persistence abstraction for user-owned projects.
/// Implementations must enforce owner isolation on all queries and mutations.
/// </summary>
public interface IProjectRepository
{
    Task<IReadOnlyList<Project>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken = default);

    Task<Project?> GetByIdForOwnerAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default);

    Task AddAsync(Project project, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
