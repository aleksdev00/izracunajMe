using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Domain.Common;
using DCFormaCalc.Domain.Entities;
using DCFormaCalc.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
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
    public DbSet<Cabinet> Cabinets => Set<Cabinet>();
    public DbSet<CabinetComponent> CabinetComponents => Set<CabinetComponent>();
    public DbSet<ConstructionRule> ConstructionRules => Set<ConstructionRule>();
    public DbSet<Material> Materials => Set<Material>();
    public DbSet<BoardSpecification> BoardSpecifications => Set<BoardSpecification>();

    private Guid? CurrentOwnerUserId =>
        _currentUserService?.IsAuthenticated == true ? _currentUserService.UserId : null;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        // Suppress pending model changes warning - we intentionally manage migrations
        optionsBuilder.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        base.OnConfiguring(optionsBuilder);
    }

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
            .HasDefaultValueSql("'{}'::jsonb");

        // Configure Kitchen owned collections (Walls and Openings) as owned entity types
        builder.Entity<Kitchen>()
            .OwnsMany(k => k.Walls, w =>
            {
                w.WithOwner().HasForeignKey("KitchenId");
                w.Property(w => w.Id).ValueGeneratedOnAdd();
                w.Property(w => w.Start)
                    .HasConversion(
                        v => JsonSerializer.Serialize(new { v.X, v.Y }),
                        v => JsonSerializer.Deserialize<Point2D>(v)!)
                    .Metadata.SetValueComparer(new ValueComparer<Point2D>(
                        (a, b) => a.X == b.X && a.Y == b.Y,
                        a => HashCode.Combine(a.X, a.Y),
                        a => a));
                w.Property(w => w.End)
                    .HasConversion(
                        v => JsonSerializer.Serialize(new { v.X, v.Y }),
                        v => JsonSerializer.Deserialize<Point2D>(v)!)
                    .Metadata.SetValueComparer(new ValueComparer<Point2D>(
                        (a, b) => a.X == b.X && a.Y == b.Y,
                        a => HashCode.Combine(a.X, a.Y),
                        a => a));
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

        // Configure Cabinet
        builder.Entity<Cabinet>(c =>
        {
            c.HasKey(c => c.Id);
            c.Property(c => c.Name).HasMaxLength(200).IsRequired();
            c.Property(c => c.Type).HasConversion<int>();
            c.OwnsOne(c => c.Configuration, cfg =>
            {
                cfg.Property(c => c.WidthMm).IsRequired();
                cfg.Property(c => c.HeightMm).IsRequired();
                cfg.Property(c => c.DepthMm).IsRequired();
                cfg.Property(c => c.DoorCount).IsRequired();
                cfg.Property(c => c.DrawerCount).IsRequired();
                cfg.Property(c => c.DrawerHeightsMm)
                    .HasConversion(
                        v => JsonSerializer.Serialize(v),
                        v => JsonSerializer.Deserialize<int[]>(v) ?? Array.Empty<int>(),
                        new ValueComparer<int[]>(
                            (a, b) => a.SequenceEqual(b),
                            a => a.Aggregate(0, (h, v) => HashCode.Combine(h, v.GetHashCode())),
                            a => a.ToArray()))
                    .HasColumnType("jsonb");
                cfg.Property(c => c.ShelfCount).IsRequired();
                cfg.Property(c => c.HingeSide).HasConversion<int>();
                cfg.Property(c => c.HasToeKick).IsRequired();
                cfg.Property(c => c.ToeKickHeightMm).IsRequired();
                cfg.Property(c => c.ToeKickDepthMm).IsRequired();
                cfg.Property(c => c.HasBackPanel).IsRequired();
                cfg.Property(c => c.MaterialCode).HasMaxLength(50);
                cfg.Property(c => c.BoardSpecificationId);
            });
            c.HasQueryFilter(c => CurrentOwnerUserId != null && c.OwnerUserId == CurrentOwnerUserId);
            c.ToTable("Cabinets");
        });

        // Configure CabinetComponent
        builder.Entity<CabinetComponent>(cc =>
        {
            cc.HasKey(cc => cc.Id);
            cc.Property(cc => cc.Name).HasMaxLength(200).IsRequired();
            cc.Property(cc => cc.Type).HasConversion<int>();
            cc.Property(cc => cc.WidthMm).IsRequired();
            cc.Property(cc => cc.HeightMm).IsRequired();
            cc.Property(cc => cc.DepthMm).IsRequired();
            cc.Property(cc => cc.Quantity).IsRequired();
            cc.Property(cc => cc.GrainDirection).HasMaxLength(10).IsRequired();
            
            // Store machining as JSON
            cc.Property(cc => cc.Machining)
                .HasConversion(
                    v => JsonSerializer.Serialize(v),
                    v => JsonSerializer.Deserialize<MachiningInstructions>(v)!,
                    new ValueComparer<MachiningInstructions>(
                        (a, b) => Equals(a, b),
                        a => a.GetHashCode(),
                        a => a))
                .HasColumnType("jsonb");
            
            cc.HasQueryFilter(cc => CurrentOwnerUserId != null && cc.OwnerUserId == CurrentOwnerUserId);
            cc.ToTable("CabinetComponents");
        });

        // Configure ConstructionRule
        builder.Entity<ConstructionRule>(cr =>
        {
            cr.HasKey(cr => cr.Id);
            cr.Property(cr => cr.Name).HasMaxLength(200).IsRequired();
            cr.Property(cr => cr.Description).HasMaxLength(1000);
            cr.Property(cr => cr.PrimaryJoinery).HasConversion<int>();
            cr.Property(cr => cr.SecondaryJoinery).HasConversion<int>();
            cr.Property(cr => cr.GlueType).HasConversion<int>();
            cr.Property(cr => cr.DefaultHingeType).HasConversion<int>();
            cr.Property(cr => cr.DefaultDrawerSlideType).HasConversion<int>();
            cr.Property(cr => cr.DefaultShelfPinType).HasConversion<int>();
            cr.Property(cr => cr.ProjectPrefix).HasMaxLength(20);
            cr.Property(cr => cr.CabinetCodeFormat).HasMaxLength(100);
            cr.Property(cr => cr.ComponentCodeFormat).HasMaxLength(100);
            cr.HasQueryFilter(cr => CurrentOwnerUserId != null && cr.OwnerUserId == CurrentOwnerUserId);
            cr.ToTable("ConstructionRules");
        });

        // Configure Material
        builder.Entity<Material>(m =>
        {
            m.HasKey(m => m.Id);
            m.Property(m => m.Name).HasMaxLength(200).IsRequired();
            m.Property(m => m.Code).HasMaxLength(50);
            m.Property(m => m.Description).HasMaxLength(1000);
            m.HasQueryFilter(m => CurrentOwnerUserId != null && m.OwnerUserId == CurrentOwnerUserId);
            m.ToTable("Materials");
        });

        // Configure BoardSpecification
        builder.Entity<BoardSpecification>(bs =>
        {
            bs.HasKey(bs => bs.Id);
            bs.Property(bs => bs.Name).HasMaxLength(200).IsRequired();
            bs.Property(bs => bs.ThicknessMm).IsRequired();
            bs.Property(bs => bs.WidthMm).IsRequired();
            bs.Property(bs => bs.HeightMm).IsRequired();
            bs.Property(bs => bs.Grade).HasMaxLength(50);
            bs.HasQueryFilter(bs => CurrentOwnerUserId != null && bs.OwnerUserId == CurrentOwnerUserId);
            bs.ToTable("BoardSpecifications");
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
