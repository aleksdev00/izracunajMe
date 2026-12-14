using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;
using DCFormaCalc.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DCFormaCalc.Infrastructure.Persistence;

/// <summary>
/// Primary PostgreSQL EF Core database context combining ASP.NET Core Identity and DCFormaCalc domain data.
/// Enforces fail-closed owner isolation via global query filters on user-owned entities.
/// </summary>
public sealed class ApplicationDbContext(
    DbContextOptions<ApplicationDbContext> options,
    ICurrentUserService? currentUserService = null,
    TimeProvider? timeProvider = null)
    : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>(options)
{
    private readonly ICurrentUserService? _currentUserService = currentUserService;
    private readonly TimeProvider _timeProvider = timeProvider ?? TimeProvider.System;

    public DbSet<Project> Projects => Set<Project>();

    private Guid? CurrentOwnerUserId =>
        _currentUserService?.IsAuthenticated == true ? _currentUserService.UserId : null;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Fail-closed account-level data isolation: unauthenticated queries return zero rows.
        builder.Entity<Project>()
            .HasQueryFilter(p => CurrentOwnerUserId != null && p.OwnerUserId == CurrentOwnerUserId);
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added || entry.State == EntityState.Modified)
            {
                entry.Entity.SetAuditTimestamps(now, now);
            }
        }

        return base.SaveChangesAsync(cancellationToken);
    }
}
