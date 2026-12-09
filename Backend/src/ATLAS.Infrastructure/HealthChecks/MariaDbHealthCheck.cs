using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATLAS.Infrastructure.HealthChecks;

public sealed class MariaDbHealthCheck(
    IDbContextFactory<AtlasDbContext> contextFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext =
                await contextFactory.CreateDbContextAsync(cancellationToken);

            var canConnect =
                await dbContext.Database.CanConnectAsync(cancellationToken);

            return canConnect
                ? HealthCheckResult.Healthy("MariaDB is reachable.")
                : HealthCheckResult.Unhealthy("MariaDB is not reachable.");
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy(
                "MariaDB connectivity check failed.");
        }
    }
}