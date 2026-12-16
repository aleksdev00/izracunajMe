using DCFormaCalc.Domain.Entities;

namespace DCFormaCalc.Application.Common.Interfaces;

/// <summary>
/// Persistence abstraction for user preferences.
/// Implementations must enforce owner isolation on all queries and mutations.
/// </summary>
public interface IUserPreferencesRepository
{
    Task<UserPreferences?> GetByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken = default);

    Task AddAsync(UserPreferences preferences, CancellationToken cancellationToken = default);

    Task UpdateAsync(UserPreferences preferences, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}