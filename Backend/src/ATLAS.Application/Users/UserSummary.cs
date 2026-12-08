namespace ATLAS.Application.Users;

public sealed record UserSummary(
    long Id,
    string Username,
    string DisplayName,
    string? Email,
    bool IsActive,
    DateTime CreatedAtUtc);