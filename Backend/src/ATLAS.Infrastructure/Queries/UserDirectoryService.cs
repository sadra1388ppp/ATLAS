using ATLAS.Application.Users;
using ATLAS.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.Queries;

public sealed class UserDirectoryService(
    IDbContextFactory<AtlasDbContext> contextFactory) : IUserDirectoryService
{
    public async Task<PagedResult<UserSummary>> GetUsersAsync(
        UserDirectoryQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        var page = Math.Clamp(query.Page, 1, 100_000);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var search = string.IsNullOrWhiteSpace(query.Search)
            ? null
            : query.Search.Trim()[..Math.Min(query.Search.Trim().Length, 100)];
        var searchPattern = search is null ? null : $"%{search}%";
        var offset = (long)(page - 1) * pageSize;

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.Database.OpenConnectionAsync(cancellationToken);
        var connection = db.Database.GetDbConnection();

        long totalCount;

        await using (var countCommand = connection.CreateCommand())
        {
            countCommand.CommandText = """
                SELECT COUNT(*)
                FROM users
                WHERE (@searchPattern IS NULL
                    OR username LIKE @searchPattern
                    OR display_name LIKE @searchPattern
                    OR email LIKE @searchPattern)
                  AND (@isActive IS NULL OR is_active = @isActive);
                """;

            AddParameter(countCommand, "@searchPattern", searchPattern);
            AddParameter(countCommand, "@isActive", query.IsActive);

            var result = await countCommand.ExecuteScalarAsync(cancellationToken);
            totalCount = Convert.ToInt64(result);
        }

        var users = new List<UserSummary>(pageSize);

        await using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT id, username, display_name, email, is_active, created_at_utc
                FROM users
                WHERE (@searchPattern IS NULL
                    OR username LIKE @searchPattern
                    OR display_name LIKE @searchPattern
                    OR email LIKE @searchPattern)
                  AND (@isActive IS NULL OR is_active = @isActive)
                ORDER BY id DESC
                LIMIT @pageSize OFFSET @offset;
                """;

            AddParameter(command, "@searchPattern", searchPattern);
            AddParameter(command, "@isActive", query.IsActive);
            AddParameter(command, "@pageSize", pageSize);
            AddParameter(command, "@offset", offset);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                users.Add(new UserSummary(
                    Convert.ToInt64(reader.GetValue(0)),
                    reader.GetString(1),
                    reader.GetString(2),
                    reader.IsDBNull(3) ? null : reader.GetString(3),
                    reader.GetBoolean(4),
                    reader.GetDateTime(5)));
            }
        }

        return new PagedResult<UserSummary>(users, page, pageSize, totalCount);
    }

    private static void AddParameter(
        System.Data.Common.DbCommand command,
        string name,
        object? value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }
}