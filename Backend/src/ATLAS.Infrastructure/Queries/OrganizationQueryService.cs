using ATLAS.Application.Organization;
using ATLAS.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.Queries;

public sealed class OrganizationQueryService(
    IDbContextFactory<AtlasDbContext> contextFactory) : IOrganizationQueryService
{
    public async Task<IReadOnlyList<BranchSummary>> GetBranchesAsync(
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

        var branches = new List<BranchSummary>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            branches.Add(new BranchSummary(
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