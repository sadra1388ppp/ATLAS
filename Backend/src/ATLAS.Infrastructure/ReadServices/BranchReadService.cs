using ATLAS.Application.Organization;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.ReadServices;

public sealed class BranchReadService(
    IDbContextFactory<AtlasDbContext> contextFactory) : IBranchReadService
{
    public async Task<IReadOnlyList<BranchListItem>> GetBranchesAsync(
        CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.Branches
            .AsNoTracking()
            .OrderBy(branch => branch.Name)
            .ThenBy(branch => branch.Id)
            .Select(branch => new BranchListItem(
                branch.Id,
                branch.Code,
                branch.Name,
                branch.Address,
                branch.IsActive,
                db.Departments.LongCount(department =>
                    department.BranchId == branch.Id && department.IsActive)))
            .ToListAsync(cancellationToken);
    }
}
