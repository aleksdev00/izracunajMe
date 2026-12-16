using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Domain.Entities;
using DCFormaCalc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DCFormaCalc.Infrastructure.Persistence.Repositories;

public sealed class ConstructionRuleRepository(ApplicationDbContext context) : IConstructionRuleRepository
{
    public async Task<IReadOnlyList<ConstructionRule>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken = default)
    {
        return await context.Set<ConstructionRule>()
            .Where(r => r.OwnerUserId == ownerUserId)
            .OrderBy(r => r.Name)
            .ToListAsync(cancellationToken);
    }

    public async Task<ConstructionRule?> GetByIdForOwnerAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default)
    {
        return await context.Set<ConstructionRule>()
            .FirstOrDefaultAsync(r => r.Id == id && r.OwnerUserId == ownerUserId, cancellationToken);
    }

    public async Task<ConstructionRule?> GetDefaultForUserAsync(Guid ownerUserId, CancellationToken cancellationToken = default)
    {
        return await context.Set<ConstructionRule>()
            .Where(r => r.OwnerUserId == ownerUserId)
            .OrderBy(r => r.CreatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task AddAsync(ConstructionRule rule, CancellationToken cancellationToken = default)
    {
        await context.Set<ConstructionRule>().AddAsync(rule, cancellationToken);
    }

    public Task UpdateAsync(ConstructionRule rule, CancellationToken cancellationToken = default)
    {
        context.Set<ConstructionRule>().Update(rule);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(ConstructionRule rule, CancellationToken cancellationToken = default)
    {
        context.Set<ConstructionRule>().Remove(rule);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}