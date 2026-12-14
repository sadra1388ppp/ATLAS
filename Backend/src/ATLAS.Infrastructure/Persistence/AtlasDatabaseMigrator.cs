using ATLAS.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;

namespace ATLAS.Infrastructure.Persistence;

/// <summary>
/// Applies EF Core migrations. An existing ATLAS database created by the previous
/// numbered migrations is adopted by recording the initial EF migration as its baseline.
/// No application tables or business rows are dropped or recreated.
/// </summary>
public sealed class AtlasDatabaseMigrator(
    IDbContextFactory<AtlasDbContext> contextFactory,
    ILogger<AtlasDatabaseMigrator> logger)
{
    private static readonly string[] LegacyVersions = ["001", "002", "003", "004"];

    public async Task MigrateAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var migrations = db.Database.GetMigrations().ToArray();
        if (migrations.Length == 0)
            throw new InvalidOperationException("ATLAS has no EF Core migrations. Add an initial migration before starting the API.");

        var appliedMigrations = (await db.Database.GetAppliedMigrationsAsync(cancellationToken)).ToArray();

        if (appliedMigrations.Length == 0 &&
            await IsCompleteLegacyDatabaseAsync(db, cancellationToken))
        {
            var historyRepository = db.GetService<IHistoryRepository>();
            await historyRepository.CreateIfNotExistsAsync(cancellationToken);

            var efVersion = typeof(DbContext).Assembly.GetName().Version?.ToString(3)
                ?? throw new InvalidOperationException("Unable to determine the EF Core product version.");

            db.MigrationHistory.Add(new MigrationHistoryEntity
            {
                MigrationId = migrations[0],
                ProductVersion = efVersion
            });

            await db.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "Adopted the existing ATLAS schema as EF Core baseline {MigrationId}. Existing business data was preserved.",
                migrations[0]);
        }

        await db.Database.MigrateAsync(cancellationToken);

        var pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
        if (pendingMigrations.Any())
            throw new InvalidOperationException("One or more ATLAS EF Core migrations remain pending after database initialization.");

        logger.LogInformation("ATLAS database schema is up to date with EF Core.");
    }

    private async Task<bool> IsCompleteLegacyDatabaseAsync(
        AtlasDbContext db,
        CancellationToken cancellationToken)
    {
        try
        {
            var recordedVersions = await db.SchemaMigrations
                .AsNoTracking()
                .Where(x => LegacyVersions.Contains(x.Version))
                .Select(x => x.Version)
                .ToArrayAsync(cancellationToken);

            if (!LegacyVersions.All(recordedVersions.Contains))
                return false;

            // Execute a lightweight EF Core query against every legacy table. This
            // verifies that the complete old schema exists before adopting it.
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

            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogInformation(
                "The database does not match the complete legacy ATLAS schema; EF Core will use the normal initial-migration path. Details: {Reason}",
                exception.GetBaseException().Message);
            return false;
        }
    }
}
