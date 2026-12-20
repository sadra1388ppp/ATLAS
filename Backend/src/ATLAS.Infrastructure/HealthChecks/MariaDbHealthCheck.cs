using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATLAS.Infrastructure.HealthChecks;

public sealed class MariaDbHealthCheck(
    IDbContextFactory<AtlasDbContext> contextFactory) : IHealthCheck
{
    private const string DatabaseName = "atlas";

    private static readonly string[] RequiredMigrationVersions =
        ["001", "002", "003", "004"];

    private static readonly string[] RequiredTableNames =
    [
        "schema_migrations",
        "users",
        "roles",
        "permissions",
        "user_roles",
        "role_permissions",
        "branches",
        "departments",
        "employees",
        "request_types",
        "requests",
        "request_history",
        "work_tasks",
        "notifications",
        "audit_logs",
        "outbox_messages",
        "inbox_messages"
    ];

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

            var requiredTables = dbContext.InformationSchemaTables
                .AsNoTracking()
                .Where(table =>
                    table.TableSchema == DatabaseName &&
                    table.TableType == "BASE TABLE" &&
                    RequiredTableNames.Contains(table.TableName));

            var requiredTableCount = await requiredTables.CountAsync(cancellationToken);

            if (requiredTableCount != RequiredTableNames.Length)
            {
                return HealthCheckResult.Unhealthy(
                    $"MariaDB schema is incomplete. Required tables: {requiredTableCount}/{RequiredTableNames.Length}.");
            }

            var storageReadyTableCount = await requiredTables.CountAsync(
                table =>
                    table.Engine == "InnoDB" &&
                    table.TableCollation != null &&
                    table.TableCollation.StartsWith("utf8mb4"),
                cancellationToken);

            if (storageReadyTableCount != RequiredTableNames.Length)
            {
                return HealthCheckResult.Unhealthy(
                    $"Storage configuration is incomplete. Tables using InnoDB and utf8mb4: {storageReadyTableCount}/{RequiredTableNames.Length}.");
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

            return HealthCheckResult.Healthy(
                "MariaDB is reachable. All 17 required tables use InnoDB and utf8mb4, and migrations 001 through 004 are recorded.");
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
