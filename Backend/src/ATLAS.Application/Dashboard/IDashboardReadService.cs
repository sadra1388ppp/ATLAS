namespace ATLAS.Application.Dashboard;

public interface IDashboardReadService
{
    Task<DashboardMetrics> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RecentActivityEntry>> GetRecentActivityAsync(
        int take = 8,
        CancellationToken cancellationToken = default);
}