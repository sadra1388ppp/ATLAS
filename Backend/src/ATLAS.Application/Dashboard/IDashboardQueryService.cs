namespace ATLAS.Application.Dashboard;

public interface IDashboardQueryService
{
    Task<DashboardSummary> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RecentActivityItem>> GetRecentActivityAsync(
        int take = 8,
        CancellationToken cancellationToken = default);
}