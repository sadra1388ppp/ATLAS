using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATLAS.Infrastructure.HealthChecks;

public sealed class MariaDbHealthCheck(
    IDbContextFactory<AtlasDbContext> contextFactory) : IHealthCheck
{
    private static readonly string[] RequiredMigrationVersions =
        ["001", "002", "003", "004"];

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext =
                await contextFactory.CreateDbContextAsync(cancellationToken);

            if (!await dbContext.Database.CanConnectAsync(cancellationToken))
            {
                return HealthCheckResult.Unhealthy(
                    "MariaDB is not reachable with the configured connection.");
            }

            var recordedVersions = await dbContext.SchemaMigrations
                .AsNoTracking()
                .Where(migration => RequiredMigrationVersions.Contains(migration.Version))
                .Select(migration => migration.Version)
                .ToListAsync(cancellationToken);

            var missingVersions = RequiredMigrationVersions
                .Except(recordedVersions, StringComparer.Ordinal)
                .ToArray();

            if (missingVersions.Length > 0)
            {
                return HealthCheckResult.Unhealthy(
                    $"ATLAS database migrations are incomplete. Missing versions: {string.Join(", ", missingVersions)}.");
            }

            // Each query is translated by EF Core. Referencing every mapped table
            // also makes a missing runtime table fail readiness without raw SQL.
            await dbContext.Users.AnyAsync(cancellationToken);
            await dbContext.Roles.AnyAsync(cancellationToken);
            await dbContext.Permissions.AnyAsync(cancellationToken);
            await dbContext.UserRoles.AnyAsync(cancellationToken);
            await dbContext.RolePermissions.AnyAsync(cancellationToken);
            await dbContext.Branches.AnyAsync(cancellationToken);
            await dbContext.Departments.AnyAsync(cancellationToken);
            await dbContext.Employees.AnyAsync(cancellationToken);
            await dbContext.RequestTypes.AnyAsync(cancellationToken);
            await dbContext.Requests.AnyAsync(cancellationToken);
            await dbContext.RequestHistory.AnyAsync(cancellationToken);
            await dbContext.WorkTasks.AnyAsync(cancellationToken);
            await dbContext.Notifications.AnyAsync(cancellationToken);
            await dbContext.AuditLogs.AnyAsync(cancellationToken);
            await dbContext.OutboxMessages.AnyAsync(cancellationToken);
            await dbContext.InboxMessages.AnyAsync(cancellationToken);

            return HealthCheckResult.Healthy(
                "MariaDB is reachable, all required migrations are recorded, and all 16 application tables are accessible through EF Core.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                $"MariaDB connection or EF Core schema validation failed: {exception.GetBaseException().Message}");
        }
    }
}
