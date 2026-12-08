namespace ATLAS.Application.Users;

public sealed record UserDirectoryQuery(
    int Page = 1,
    int PageSize = 25,
    string? Search = null,
    bool? IsActive = null);