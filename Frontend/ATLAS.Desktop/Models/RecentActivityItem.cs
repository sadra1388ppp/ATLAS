namespace ATLAS.Desktop.Models;

public sealed record RecentActivityItem(
    long Id,
    string Action,
    string EntityName,
    string? EntityId,
    string? Description,
    DateTime CreatedAtUtc,
    string? UserDisplayName);