using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATLAS.Infrastructure.HealthChecks;

public sealed class MariaDbHealthCheck(
    IDbContextFactory<AtlasDbContext> contextFactory) : IHealthCheck
{
    private static readonly string[] RequiredLegacyMigrations = ["001", "002", "003", "004"];

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

            if (!await db.Database.CanConnectAsync(cancellationToken))
                return HealthCheckResult.Unhealthy("MariaDB is not reachable.");

            // Query every mapped table through EF Core. This verifies the complete
            // application schema without querying information_schema or executing SQL.
            await db.Users.CountAsync(cancellationToken);
            await db.Roles.CountAsync(cancellationToken);
            await db.Permissions.CountAsync(cancellationToken);
            await db.UserRoles.CountAsync(cancellationToken);
            await db.RolePermissions.CountAsync(cancellationToken);
            await db.Branches.CountAsync(cancellationToken);
            await db.Departments.CountAsync(cancellationToken);
            await db.Employees.CountAsync(cancellationToken);
            await db.RequestTypes.CountAsync(cancellationToken);
            await db.Requests.CountAsync(cancellationToken);
            await db.RequestHistory.CountAsync(cancellationToken);
            await db.WorkTasks.CountAsync(cancellationToken);
            await db.Notifications.CountAsync(cancellationToken);
            await db.AuditLogs.CountAsync(cancellationToken);
            await db.OutboxMessages.CountAsync(cancellationToken);
            await db.InboxMessages.CountAsync(cancellationToken);

            var recordedMigrations = await db.SchemaMigrations
                .AsNoTracking()
                .Where(x => RequiredLegacyMigrations.Contains(x.Version))
                .Select(x => x.Version)
                .Distinct()
                .CountAsync(cancellationToken);

            if (recordedMigrations != RequiredLegacyMigrations.Length)
            {
                return HealthCheckResult.Unhealthy(
                    $"ATLAS database setup is incomplete. Recorded legacy schema steps: {recordedMigrations}/{RequiredLegacyMigrations.Length}.");
            }

            return HealthCheckResult.Healthy(
                "MariaDB is reachable and all ATLAS tables are accessible through EF Core.");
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
