namespace ATLAS.Desktop.Models;

public sealed record PagedUserList(
    IReadOnlyList<UserListItem> Items,
    int Page,
    int PageSize,
    long TotalCount,
    int TotalPages);