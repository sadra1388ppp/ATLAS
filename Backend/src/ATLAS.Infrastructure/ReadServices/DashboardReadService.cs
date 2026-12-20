using ATLAS.Application.Dashboard;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.ReadServices;

public sealed class DashboardReadService(
    IDbContextFactory<AtlasDbContext> contextFactory) : IDashboardReadService
{
    public async Task<DashboardMetrics> GetSummaryAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.SchemaMigrations
            .AsNoTracking()
            .OrderBy(migration => migration.Version)
            .Select(_ => new DashboardMetrics(
                db.Users.LongCount(),
                db.Users.LongCount(user => user.IsActive),
                db.Branches.LongCount(branch => branch.IsActive),
                db.Departments.LongCount(department => department.IsActive),
                db.Requests.LongCount(request =>
                    request.Status != "closed" && request.Status != "cancelled"),
                db.WorkTasks.LongCount(task =>
                    task.Status != "completed" && task.Status != "cancelled")))
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new InvalidOperationException(
                "The ATLAS schema migration history is empty; dashboard metrics cannot be loaded.");
    }

    public async Task<IReadOnlyList<RecentActivityEntry>> GetRecentActivityAsync(
        int take = 8,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(take, 1, 25);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var activities =
            from audit in db.AuditLogs.AsNoTracking()
            join user in db.Users.AsNoTracking()
                on audit.UserId equals (long?)user.Id into matchingUsers
            from user in matchingUsers.DefaultIfEmpty()
            orderby audit.CreatedAtUtc descending, audit.Id descending
            select new RecentActivityEntry(
                audit.Id,
                audit.Action,
                audit.EntityName,
                audit.EntityId,
                audit.Description,
                audit.CreatedAtUtc,
                user == null ? null : user.DisplayName);

        return await activities
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }
}
