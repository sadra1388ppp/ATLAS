using ATLAS.Application.Dashboard;

namespace ATLAS.Api.Endpoints;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/dashboard")
            .WithTags("Dashboard");

        group.MapGet(
                "/summary",
                async (
                    IDashboardQueryService dashboard,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await dashboard.GetSummaryAsync(cancellationToken)))
            .WithName("GetDashboardSummary")
            .WithSummary("Returns live organization and operations counters.");

        group.MapGet(
                "/recent-activity",
                async (
                    int? take,
                    IDashboardQueryService dashboard,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await dashboard.GetRecentActivityAsync(
                        take ?? 8,
                        cancellationToken)))
            .WithName("GetRecentActivity")
            .WithSummary("Returns the latest recorded audit events.");

        return endpoints;
    }
}