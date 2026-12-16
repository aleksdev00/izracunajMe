using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DCFormaCalc.Infrastructure.Persistence.Repositories;

public sealed class KitchenRepository(ApplicationDbContext dbContext) : IKitchenRepository
{
    public async Task<IReadOnlyList<Kitchen>> ListByProjectAsync(Guid projectId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<Kitchen>()
            .AsNoTracking()
            .Where(k => k.ProjectId == projectId)
            .OrderByDescending(k => k.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<Kitchen?> GetByIdForOwnerAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Set<Kitchen>()
            .AsNoTracking()
            .FirstOrDefaultAsync(k => k.Id == id && k.OwnerUserId == ownerUserId, cancellationToken);
    }

    public async Task AddAsync(Kitchen kitchen, CancellationToken cancellationToken = default)
    {
        await dbContext.Set<Kitchen>().AddAsync(kitchen, cancellationToken);
    }

    public Task UpdateAsync(Kitchen kitchen, CancellationToken cancellationToken = default)
    {
        dbContext.Set<Kitchen>().Update(kitchen);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Kitchen kitchen, CancellationToken cancellationToken = default)
    {
        dbContext.Set<Kitchen>().Remove(kitchen);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}