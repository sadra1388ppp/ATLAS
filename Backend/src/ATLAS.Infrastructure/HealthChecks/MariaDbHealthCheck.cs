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
            await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

            if (!await db.Database.CanConnectAsync(cancellationToken))
                return HealthCheckResult.Unhealthy("MariaDB is not reachable.");

            await db.Users.AnyAsync(cancellationToken);
            await db.Roles.AnyAsync(cancellationToken);
            await db.Permissions.AnyAsync(cancellationToken);
            await db.UserRoles.AnyAsync(cancellationToken);
            await db.RolePermissions.AnyAsync(cancellationToken);
            await db.Branches.AnyAsync(cancellationToken);
            await db.Departments.AnyAsync(cancellationToken);
            await db.Employees.AnyAsync(cancellationToken);
            await db.RequestTypes.AnyAsync(cancellationToken);
            await db.Requests.AnyAsync(cancellationToken);
            await db.RequestHistory.AnyAsync(cancellationToken);
            await db.WorkTasks.AnyAsync(cancellationToken);
            await db.Notifications.AnyAsync(cancellationToken);
            await db.AuditLogs.AnyAsync(cancellationToken);
            await db.OutboxMessages.AnyAsync(cancellationToken);
            await db.InboxMessages.AnyAsync(cancellationToken);

            var pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
            if (pendingMigrations.Any())
                return HealthCheckResult.Unhealthy(
                    $"ATLAS database has {pendingMigrations.Count()} pending EF Core migration(s).");

            return HealthCheckResult.Healthy(
                "MariaDB is reachable, all ATLAS tables are accessible, and EF Core migrations are current.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                $"MariaDB or EF Core schema validation failed: {exception.GetBaseException().Message}");
        }
    }
}
