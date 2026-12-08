namespace ATLAS.Api.Contracts.Responses;

public sealed record UserListItemResponse(
    long Id,
    string Username,
    string DisplayName,
    string? Email,
    bool IsActive,
    DateTime CreatedAtUtc);