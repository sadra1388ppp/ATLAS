namespace ATLAS.Application.Users;

public interface IUserDirectoryReadService
{
    Task<PagedResult<UserDirectoryEntry>> GetUsersAsync(
        UserDirectoryFilter filter,
        CancellationToken cancellationToken = default);
}