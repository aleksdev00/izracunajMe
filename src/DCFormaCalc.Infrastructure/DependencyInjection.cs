using DCFormaCalc.Application.Blueprints;
using DCFormaCalc.Application.Cabinets;
using DCFormaCalc.Application.Common.Interfaces;
using DCFormaCalc.Application.CutLists;
using DCFormaCalc.Application.Kitchens;
using DCFormaCalc.Application.Preferences;
using DCFormaCalc.Infrastructure.Identity;
using DCFormaCalc.Infrastructure.Persistence;
using DCFormaCalc.Infrastructure.Persistence.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DCFormaCalc.Infrastructure;

public static class DependencyInjection
{
    public const string DefaultConnectionStringName = "DefaultConnection";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton(TimeProvider.System);

        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));

        string? connectionString = configuration.GetConnectionString(DefaultConnectionStringName);

        services.AddDbContext<ApplicationDbContext>(options =>
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                // Placeholder connection string allows the API to boot and report /health/ready as unhealthy
                // when PostgreSQL is not yet configured, without embedding credentials in source control.
                options.UseNpgsql(
                    "Host=localhost;Port=5432;Database=dcformacalc;Username=dcformacalc_unconfigured",
                    npgsql => npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));
            }
            else
            {
                options.UseNpgsql(
                    connectionString,
                    npgsql => npgsql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName));
            }
            
            // Suppress pending model changes warning - we intentionally manage migrations
            options.ConfigureWarnings(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
        });

        services
            .AddIdentityCore<ApplicationUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                options.Password.RequiredLength = 8;
                options.Password.RequireDigit = true;
                options.Password.RequireLowercase = true;
                options.Password.RequireUppercase = true;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
            })
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>();

        services.AddScoped<JwtTokenService>();
        services.AddScoped<IAuthService, IdentityAuthService>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IUserPreferencesRepository, UserPreferencesRepository>();
        services.AddScoped<IUserPreferencesService, UserPreferencesService>();
        services.AddScoped<IKitchenRepository, KitchenRepository>();
        services.AddScoped<IKitchenService, KitchenService>();

        services.AddScoped<IConstructionRuleRepository, ConstructionRuleRepository>();
        services.AddScoped<ICabinetRepository, CabinetRepository>();
        services.AddScoped<ICabinetGenerator, CabinetGenerator>();
        services.AddScoped<ICabinetService, CabinetService>();

        services.AddScoped<IBlueprintService, BlueprintService>();
        services.AddScoped<ICutListService, CutListService>();

        return services;
    }
}
