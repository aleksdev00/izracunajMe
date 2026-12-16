using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DCFormaCalc.Infrastructure.Persistence.Repositories;

public sealed class UserPreferencesRepository(ApplicationDbContext dbContext) : IUserPreferencesRepository
{
    public async Task<UserPreferences?> GetByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken = default)
    {
        return await dbContext.UserPreferences
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.OwnerUserId == ownerUserId, cancellationToken);
    }

    public async Task AddAsync(UserPreferences preferences, CancellationToken cancellationToken = default)
    {
        await dbContext.UserPreferences.AddAsync(preferences, cancellationToken);
    }

    public Task UpdateAsync(UserPreferences preferences, CancellationToken cancellationToken = default)
    {
        dbContext.UserPreferences.Update(preferences);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}