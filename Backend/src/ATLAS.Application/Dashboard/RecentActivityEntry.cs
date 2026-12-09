namespace ATLAS.Application.Dashboard;

public sealed record RecentActivityEntry(
    long Id,
    string Action,
    string EntityName,
    string? EntityId,
    string? Description,
    DateTime CreatedAtUtc,
    string? UserDisplayName);