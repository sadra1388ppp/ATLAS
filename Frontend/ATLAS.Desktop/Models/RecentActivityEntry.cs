namespace ATLAS.Desktop.Models;

public sealed record RecentActivityEntry(
    long Id,
    string Action,
    string EntityName,
    string? EntityId,
    string? Description,
    DateTime CreatedAtUtc,
    string? UserDisplayName);