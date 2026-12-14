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

        var totalUsers = await db.Users.LongCountAsync(cancellationToken);
        var activeUsers = await db.Users.LongCountAsync(x => x.IsActive, cancellationToken);
        var activeBranches = await db.Branches.LongCountAsync(x => x.IsActive, cancellationToken);
        var activeDepartments = await db.Departments.LongCountAsync(x => x.IsActive, cancellationToken);
        var openRequests = await db.Requests.LongCountAsync(
            x => x.Status != "closed" && x.Status != "cancelled", cancellationToken);
        var openTasks = await db.WorkTasks.LongCountAsync(
            x => x.Status != "completed" && x.Status != "cancelled", cancellationToken);

        return new DashboardMetrics(
            totalUsers, activeUsers, activeBranches,
            activeDepartments, openRequests, openTasks);
    }

    public async Task<IReadOnlyList<RecentActivityEntry>> GetRecentActivityAsync(
        int take = 8,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(take, 1, 25);
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await (
            from audit in db.AuditLogs.AsNoTracking()
            join user in db.Users.AsNoTracking()
                on audit.UserId equals (long?)user.Id into userGroup
            from user in userGroup.DefaultIfEmpty()
            orderby audit.CreatedAtUtc descending, audit.Id descending
            select new RecentActivityEntry(
                audit.Id,
                audit.Action,
                audit.EntityName,
                audit.EntityId,
                audit.Description,
                audit.CreatedAtUtc,
                user == null ? null : user.DisplayName))
            .Take(pageSize)
            .ToListAsync(cancellationToken);
    }
}