namespace ATLAS.Application.Organization;

public interface IBranchReadService
{
    Task<IReadOnlyList<BranchListItem>> GetBranchesAsync(
        CancellationToken cancellationToken = default);
}