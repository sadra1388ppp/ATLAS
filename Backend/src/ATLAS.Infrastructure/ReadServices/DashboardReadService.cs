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
        await db.Database.OpenConnectionAsync(cancellationToken);

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT
                (SELECT COUNT(*) FROM users) AS total_users,
                (SELECT COUNT(*) FROM users WHERE is_active = 1) AS active_users,
                (SELECT COUNT(*) FROM branches WHERE is_active = 1) AS active_branches,
                (SELECT COUNT(*) FROM departments WHERE is_active = 1) AS active_departments,
                (SELECT COUNT(*) FROM requests WHERE status NOT IN ('closed', 'cancelled')) AS open_requests,
                (SELECT COUNT(*) FROM work_tasks WHERE status NOT IN ('completed', 'cancelled')) AS open_tasks;
            """;

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            throw new InvalidOperationException("The dashboard summary query returned no result.");
        }

        return new DashboardMetrics(
            Convert.ToInt64(reader.GetValue(0)),
            Convert.ToInt64(reader.GetValue(1)),
            Convert.ToInt64(reader.GetValue(2)),
            Convert.ToInt64(reader.GetValue(3)),
            Convert.ToInt64(reader.GetValue(4)),
            Convert.ToInt64(reader.GetValue(5)));
    }

    public async Task<IReadOnlyList<RecentActivityEntry>> GetRecentActivityAsync(
        int take = 8,
        CancellationToken cancellationToken = default)
    {
        var pageSize = Math.Clamp(take, 1, 25);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.Database.OpenConnectionAsync(cancellationToken);

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT
                audit.id,
                audit.action,
                audit.entity_name,
                audit.entity_id,
                audit.description,
                audit.created_at_utc,
                users.display_name
            FROM audit_logs AS audit
            LEFT JOIN users ON users.id = audit.user_id
            ORDER BY audit.created_at_utc DESC, audit.id DESC
            LIMIT @take;
            """;

        var takeParameter = command.CreateParameter();
        takeParameter.ParameterName = "@take";
        takeParameter.Value = pageSize;
        command.Parameters.Add(takeParameter);

        var activities = new List<RecentActivityEntry>(pageSize);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            activities.Add(new RecentActivityEntry(
                Convert.ToInt64(reader.GetValue(0)),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.IsDBNull(4) ? null : reader.GetString(4),
                reader.GetDateTime(5),
                reader.IsDBNull(6) ? null : reader.GetString(6)));
        }

        return activities;
    }
}