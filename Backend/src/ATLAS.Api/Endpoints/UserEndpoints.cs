using ATLAS.Application.Users;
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
                    int? page,
                    int? pageSize,
                    string? search,
                    bool? isActive,
                    [FromServices] IUserDirectoryReadService userDirectory,
                    CancellationToken cancellationToken) =>
                {
                    var filter = new UserDirectoryFilter(
                        page ?? 1,
                        pageSize ?? 25,
                        search,
                        isActive);

                    var result = await userDirectory.GetUsersAsync(
                        filter,
                        cancellationToken);

                    return TypedResults.Ok(result);
                })
            .WithName("GetUsers")
            .WithTags("Users")
            .WithSummary("Searches and returns a paged list of user accounts.");

        return endpoints;
    }
}