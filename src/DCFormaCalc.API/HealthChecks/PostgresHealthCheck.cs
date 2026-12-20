using DCFormaCalc.Infrastructure;
using DCFormaCalc.Infrastructure.Persistence;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DCFormaCalc.API.HealthChecks;

/// <summary>
/// Verifies PostgreSQL connectivity when a connection string is configured.
/// </summary>
public sealed class PostgresHealthCheck(
    ApplicationDbContext dbContext,
    IConfiguration configuration) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        string? connectionString = configuration.GetConnectionString(DependencyInjection.DefaultConnectionStringName);
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return HealthCheckResult.Unhealthy(
                "PostgreSQL connection string (ConnectionStrings:DefaultConnection) is not configured.");
        }

        try
        {
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(10));

            bool canConnect = await dbContext.Database.CanConnectAsync(timeoutCts.Token);
            return canConnect
                ? HealthCheckResult.Healthy("PostgreSQL connection succeeded.")
                : HealthCheckResult.Unhealthy("PostgreSQL database is unreachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("PostgreSQL connectivity check failed.", ex);
        }
    }
}
