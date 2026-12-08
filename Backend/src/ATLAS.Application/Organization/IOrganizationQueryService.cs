namespace ATLAS.Application.Organization;

public interface IOrganizationQueryService
{
    Task<IReadOnlyList<BranchSummary>> GetBranchesAsync(
        CancellationToken cancellationToken = default);
}