using ATLAS.Api.Contracts.Responses;

namespace ATLAS.Api.Endpoints;

public static class SystemEndpoints
{
    public static IEndpointRouteBuilder MapSystemEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/system")
            .WithTags("System");

        group.MapGet(
                "/info",
                () => TypedResults.Ok(new SystemInfoResponse("ATLAS", "v1")))
            .WithName("GetSystemInfo")
            .WithSummary("Returns basic API information.");

        return endpoints;
    }
}
