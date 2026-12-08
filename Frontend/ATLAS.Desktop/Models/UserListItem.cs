namespace ATLAS.Desktop.Models;

public sealed record UserListItem(
    long Id,
    string Username,
    string DisplayName,
    string? Email,
    bool IsActive,
    DateTime CreatedAtUtc)
{
    public string Initial =>
        string.IsNullOrWhiteSpace(DisplayName)
            ? "?"
            : DisplayName.Trim()[..1].ToUpperInvariant();
}
