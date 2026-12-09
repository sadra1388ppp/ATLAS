namespace ATLAS.Application.Users;

public sealed record UserDirectoryEntry(
    long Id,
    string Username,
    string DisplayName,
    string? Email,
    bool IsActive,
    DateTime CreatedAtUtc);