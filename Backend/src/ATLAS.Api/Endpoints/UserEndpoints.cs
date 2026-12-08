using ATLAS.Api.Contracts.Responses;
using ATLAS.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;

namespace ATLAS.Api.Endpoints;

public static class UserEndpoints
{
    public static IEndpointRouteBuilder MapUserEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(
                "/api/v1/users",
                async (
                    int? take,
                    [FromServices] IDbContextFactory<AtlasDbContext> contextFactory,
                    CancellationToken cancellationToken) =>
                {
                    var pageSize = Math.Clamp(take ?? 50, 1, 100);

                    await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
                    var connection = db.Database.GetDbConnection();

                    await connection.OpenAsync(cancellationToken);

                    await using var command = connection.CreateCommand();
                    command.CommandText = """
                        SELECT id, username, display_name, email, is_active, created_at_utc
                        FROM users
                        ORDER BY id DESC
                        LIMIT @take;
                        """;

                    var parameter = command.CreateParameter();
                    parameter.ParameterName = "@take";
                    parameter.Value = pageSize;
                    command.Parameters.Add(parameter);

                    var users = new List<UserListItemResponse>(pageSize);
                    await using var reader = await command.ExecuteReaderAsync(cancellationToken);

                    while (await reader.ReadAsync(cancellationToken))
                    {
                        users.Add(new UserListItemResponse(
                            reader.GetInt64(0),
                            reader.GetString(1),
                            reader.GetString(2),
                            reader.IsDBNull(3) ? null : reader.GetString(3),
                            reader.GetBoolean(4),
                            reader.GetDateTime(5)));
                    }

                    return TypedResults.Ok(users);
                })
            .WithName("GetUsers")
            .WithTags("Users")
            .WithSummary("Returns a paged list of user accounts.");

        return endpoints;
    }
}