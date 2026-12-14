using ATLAS.Application.Users;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace ATLAS.Infrastructure.ReadServices;

public sealed class UserDirectoryReadService(
    IDbContextFactory<AtlasDbContext> contextFactory) : IUserDirectoryReadService
{
    public async Task<PagedResult<UserDirectoryEntry>> GetUsersAsync(
        UserDirectoryFilter filter,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var page = Math.Clamp(filter.Page, 1, 100_000);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var search = string.IsNullOrWhiteSpace(filter.Search)
            ? null
            : filter.Search.Trim()[..Math.Min(filter.Search.Trim().Length, 100)];

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var query = db.Users.AsNoTracking();

        if (search is not null)
        {
            var pattern = $"%{search}%";
            query = query.Where(user =>
                EF.Functions.Like(user.Username, pattern) ||
                EF.Functions.Like(user.DisplayName, pattern) ||
                (user.Email != null && EF.Functions.Like(user.Email, pattern)));
        }

        if (filter.IsActive.HasValue)
            query = query.Where(user => user.IsActive == filter.IsActive.Value);

        var totalCount = await query.LongCountAsync(cancellationToken);
        var users = await query
            .OrderByDescending(user => user.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(user => new UserDirectoryEntry(
                user.Id,
                user.Username,
                user.DisplayName,
                user.Email,
                user.IsActive,
                user.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserDirectoryEntry>(users, page, pageSize, totalCount);
    }
}