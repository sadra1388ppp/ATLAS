using ATLAS.Application.Organization;

namespace ATLAS.Api.Endpoints;

public static class OrganizationEndpoints
{
    public static IEndpointRouteBuilder MapOrganizationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/v1/organization")
            .WithTags("Organization");

        group.MapGet(
                "/branches",
                async (
                    IOrganizationQueryService organization,
                    CancellationToken cancellationToken) =>
                    TypedResults.Ok(await organization.GetBranchesAsync(cancellationToken)))
            .WithName("GetBranches")
            .WithSummary("Returns branches with their active department counts.");

        return endpoints;
    }
}