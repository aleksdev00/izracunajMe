using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;
using DCFormaCalc.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using System.Text.Json;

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
    public DbSet<UserPreferences> UserPreferences => Set<UserPreferences>();
    public DbSet<Kitchen> Kitchens => Set<Kitchen>();

    private Guid? CurrentOwnerUserId =>
        _currentUserService?.IsAuthenticated == true ? _currentUserService.UserId : null;

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Fail-closed account-level data isolation: unauthenticated queries return zero rows.
        builder.Entity<Project>()
            .HasQueryFilter(p => CurrentOwnerUserId != null && p.OwnerUserId == CurrentOwnerUserId);

        builder.Entity<UserPreferences>()
            .HasQueryFilter(p => CurrentOwnerUserId != null && p.OwnerUserId == CurrentOwnerUserId);

        builder.Entity<Kitchen>()
            .HasQueryFilter(p => CurrentOwnerUserId != null && p.OwnerUserId == CurrentOwnerUserId);

        // Configure JSONB storage for UserPreferences.Values
        builder.Entity<UserPreferences>()
            .Property(p => p.Values)
            .HasColumnType("jsonb")
            .HasDefaultValue(new Dictionary<string, object?>());

        // Configure Kitchen owned collections (Walls and Openings) as owned entity types
        builder.Entity<Kitchen>()
            .OwnsMany(k => k.Walls, w =>
            {
                w.WithOwner().HasForeignKey("KitchenId");
                w.Property(w => w.Id).ValueGeneratedOnAdd();
                w.Property(w => w.Start).HasConversion(
                    new ValueConverter<Point2D, string>(
                        v => JsonSerializer.Serialize(new { v.X, v.Y }),
                        v => JsonSerializer.Deserialize<Point2D>(v)!));
                w.Property(w => w.End).HasConversion(
                    new ValueConverter<Point2D, string>(
                        v => JsonSerializer.Serialize(new { v.X, v.Y }),
                        v => JsonSerializer.Deserialize<Point2D>(v)!));
                w.ToTable("KitchenWalls");
            });

        builder.Entity<Kitchen>()
            .OwnsMany(k => k.Openings, o =>
            {
                o.WithOwner().HasForeignKey("KitchenId");
                o.Property(o => o.Id).ValueGeneratedOnAdd();
                o.Property(o => o.Type).HasConversion<int>();
                o.ToTable("KitchenOpenings");
            });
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
