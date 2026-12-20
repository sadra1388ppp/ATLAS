using ATLAS.Application.Users;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Infrastructure.Persistence.Entities;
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
        var search = filter.Search?.Trim();

        if (!string.IsNullOrEmpty(search) && search.Length > 100)
        {
            search = search[..100];
        }

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        IQueryable<User> query = db.Users.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(search))
        {
            query = query.Where(user =>
                user.Username.Contains(search) ||
                user.DisplayName.Contains(search) ||
                (user.Email != null && user.Email.Contains(search)));
        }

        if (filter.IsActive.HasValue)
        {
            query = query.Where(user => user.IsActive == filter.IsActive.Value);
        }

        var totalCount = await query.LongCountAsync(cancellationToken);
        var offset = (page - 1) * pageSize;

        var users = await query
            .OrderByDescending(user => user.Id)
            .Skip(offset)
            .Take(pageSize)
            .Select(user => new UserDirectoryEntry(
                user.Id,
                user.Username,
                user.DisplayName,
                user.Email,
                user.IsActive,
                user.CreatedAtUtc))
            .ToListAsync(cancellationToken);

        return new PagedResult<UserDirectoryEntry>(
            users,
            page,
            pageSize,
            totalCount);
    }
}
