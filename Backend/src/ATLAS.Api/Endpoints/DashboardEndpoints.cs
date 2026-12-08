using ATLAS.Api.Contracts.Responses;
using ATLAS.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace ATLAS.Api.Endpoints;

public static class DashboardEndpoints
{
    public static IEndpointRouteBuilder MapDashboardEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
                "/api/v1/dashboard/summary",
                async (
                    [FromServices] IDbContextFactory<AtlasDbContext> contextFactory,
                    CancellationToken cancellationToken) =>
                {
                    await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
                    var connection = db.Database.GetDbConnection();

                    await connection.OpenAsync(cancellationToken);

                    await using var command = connection.CreateCommand();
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
                    await reader.ReadAsync(cancellationToken);

                    var response = new DashboardSummaryResponse(
                        reader.GetInt64(0),
                        reader.GetInt64(1),
                        reader.GetInt64(2),
                        reader.GetInt64(3),
                        reader.GetInt64(4),
                        reader.GetInt64(5));

                    return TypedResults.Ok(response);
                })
            .WithName("GetDashboardSummary")
            .WithTags("Dashboard")
            .WithSummary("Returns live organization and operations counters.");

        return endpoints;
    }
}