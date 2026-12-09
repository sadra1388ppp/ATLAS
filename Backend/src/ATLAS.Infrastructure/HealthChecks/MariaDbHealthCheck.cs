using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATLAS.Infrastructure.HealthChecks;

public sealed class MariaDbHealthCheck(
    IDbContextFactory<AtlasDbContext> contextFactory) : IHealthCheck
{
    private const int RequiredTableCount = 17;

    private const string SchemaValidationSql = """
        SELECT
            (
                SELECT COUNT(*)
                FROM information_schema.tables
                WHERE table_schema = DATABASE()
                  AND table_type = 'BASE TABLE'
                  AND table_name IN (
                      'schema_migrations',
                      'users',
                      'roles',
                      'permissions',
                      'user_roles',
                      'role_permissions',
                      'branches',
                      'departments',
                      'employees',
                      'request_types',
                      'requests',
                      'request_history',
                      'work_tasks',
                      'notifications',
                      'audit_logs',
                      'outbox_messages',
                      'inbox_messages'
                  )
            ) AS required_table_count,
            (
                SELECT COUNT(*)
                FROM schema_migrations
                WHERE version IN ('001', '002', '003', '004')
            ) AS required_migration_count,
            (
                SELECT COUNT(*)
                FROM information_schema.tables
                WHERE table_schema = DATABASE()
                  AND table_type = 'BASE TABLE'
                  AND table_name IN (
                      'schema_migrations',
                      'users',
                      'roles',
                      'permissions',
                      'user_roles',
                      'role_permissions',
                      'branches',
                      'departments',
                      'employees',
                      'request_types',
                      'requests',
                      'request_history',
                      'work_tasks',
                      'notifications',
                      'audit_logs',
                      'outbox_messages',
                      'inbox_messages'
                  )
                  AND engine = 'InnoDB'
                  AND table_collation LIKE 'utf8mb4%'
            ) AS storage_ready_table_count;
        """;

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var dbContext =
                await contextFactory.CreateDbContextAsync(cancellationToken);

            await dbContext.Database.OpenConnectionAsync(cancellationToken);

            await using var command =
                dbContext.Database.GetDbConnection().CreateCommand();

            command.CommandText = SchemaValidationSql;

            await using var reader =
                await command.ExecuteReaderAsync(cancellationToken);

            if (!await reader.ReadAsync(cancellationToken))
            {
                return HealthCheckResult.Unhealthy(
                    "MariaDB schema validation returned no result.");
            }

            var requiredTableCount = Convert.ToInt32(reader.GetValue(0));
            var requiredMigrationCount = Convert.ToInt32(reader.GetValue(1));
            var storageReadyTableCount = Convert.ToInt32(reader.GetValue(2));

            if (requiredTableCount != RequiredTableCount)
            {
                return HealthCheckResult.Unhealthy(
                    $"MariaDB schema is incomplete. Required tables: {requiredTableCount}/{RequiredTableCount}; recorded migrations: {requiredMigrationCount}/4; storage-ready tables: {storageReadyTableCount}/{RequiredTableCount}.");
            }

            if (requiredMigrationCount != 4)
            {
                return HealthCheckResult.Unhealthy(
                    $"ATLAS database migrations are incomplete. Recorded required migrations: {requiredMigrationCount}/4.");
            }

            if (storageReadyTableCount != RequiredTableCount)
            {
                return HealthCheckResult.Unhealthy(
                    $"Storage configuration is incomplete. Tables using InnoDB and utf8mb4: {storageReadyTableCount}/{RequiredTableCount}.");
            }

            return HealthCheckResult.Healthy(
                "MariaDB is reachable and the ATLAS schema, including the database-backed queue, is valid.");
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy(
                $"MariaDB connection or schema validation failed: {exception.GetBaseException().Message}");
        }
    }
}
