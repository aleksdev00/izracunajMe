using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DCFormaCalc.Infrastructure.Persistence.Repositories;

public sealed class ProjectRepository(ApplicationDbContext dbContext) : IProjectRepository
{
    public async Task<IReadOnlyList<Project>> ListByOwnerAsync(Guid ownerUserId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AsNoTracking()
            .Where(p => p.OwnerUserId == ownerUserId)
            .OrderByDescending(p => p.UpdatedAtUtc)
            .ToListAsync(cancellationToken);
    }

    public async Task<Project?> GetByIdForOwnerAsync(Guid id, Guid ownerUserId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id && p.OwnerUserId == ownerUserId, cancellationToken);
    }

    public async Task AddAsync(Project project, CancellationToken cancellationToken = default)
    {
        await dbContext.Projects.AddAsync(project, cancellationToken);
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        dbContext.SaveChangesAsync(cancellationToken);
}
