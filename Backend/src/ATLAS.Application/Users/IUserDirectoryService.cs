namespace ATLAS.Application.Users;

public interface IUserDirectoryService
{
    Task<PagedResult<UserSummary>> GetUsersAsync(
        UserDirectoryQuery query,
        CancellationToken cancellationToken = default);
}