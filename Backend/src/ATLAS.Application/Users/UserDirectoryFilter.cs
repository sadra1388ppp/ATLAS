namespace ATLAS.Application.Users;

public sealed record UserDirectoryFilter(
    int Page = 1,
    int PageSize = 25,
    string? Search = null,
    bool? IsActive = null);