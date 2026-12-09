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
        await db.Database.OpenConnectionAsync(cancellationToken);

        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = """
            SELECT
                branches.id,
                branches.code,
                branches.name,
                branches.address,
                branches.is_active,
                COUNT(departments.id) AS active_department_count
            FROM branches
            LEFT JOIN departments
                ON departments.branch_id = branches.id
                AND departments.is_active = 1
            GROUP BY
                branches.id,
                branches.code,
                branches.name,
                branches.address,
                branches.is_active
            ORDER BY branches.name, branches.id;
            """;

        var branches = new List<BranchListItem>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            branches.Add(new BranchListItem(
                Convert.ToInt64(reader.GetValue(0)),
                reader.GetString(1),
                reader.GetString(2),
                reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetBoolean(4),
                Convert.ToInt64(reader.GetValue(5))));
        }

        return branches;
    }
}