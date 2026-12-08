namespace ATLAS.Desktop.Models;

public sealed record UserListItem(
    long Id,
    string Username,
    string DisplayName,
    string? Email,
    bool IsActive,
    DateTime CreatedAtUtc);