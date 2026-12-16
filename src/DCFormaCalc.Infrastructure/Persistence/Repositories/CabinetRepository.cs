using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Domain.Entities;
using DCFormaCalc.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DCFormaCalc.Infrastructure.Persistence.Repositories;

public sealed class CabinetRepository(ApplicationDbContext context) : ICabinetRepository
{
    public async Task<IReadOnlyList<Cabinet>> ListByKitchenAsync(Guid kitchenId, CancellationToken cancellationToken = default)
    {
        return await context.Set<Cabinet>()
            .Where(c => c.KitchenId == kitchenId)
            .Include(c => c.Components)
            .OrderBy(c => c.PositionY)
            .ThenBy(c => c.PositionX)
            .ToListAsync(cancellationToken);
    }

    public async Task<Cabinet?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Set<Cabinet>()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<Cabinet?> GetByIdWithComponentsAsync(Guid id, CancellationToken cancellationToken = default)
    {
        return await context.Set<Cabinet>()
            .Include(c => c.Components)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task AddAsync(Cabinet cabinet, CancellationToken cancellationToken = default)
    {
        await context.Set<Cabinet>().AddAsync(cabinet, cancellationToken);
    }

    public Task UpdateAsync(Cabinet cabinet, CancellationToken cancellationToken = default)
    {
        context.Set<Cabinet>().Update(cabinet);
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Cabinet cabinet, CancellationToken cancellationToken = default)
    {
        context.Set<Cabinet>().Remove(cabinet);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}