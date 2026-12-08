namespace ATLAS.Desktop.Models;

public sealed record UserPage(
    IReadOnlyList<UserListItem> Items,
    int Page,
    int PageSize,
    long TotalCount,
    int TotalPages);