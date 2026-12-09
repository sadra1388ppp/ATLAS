namespace ATLAS.Desktop.Models;

public sealed record PersonPreview(
    string Initials, string Name, string Role, string Department,
    string Branch, string Email, string Status);

public sealed record BranchPreview(
    string Initials, string Name, string Code, string Location,
    string Manager, int Employees, int Departments, string Status);

public sealed record RequestPreview(
    string Id, string Title, string Category, string Requester,
    string Department, string Submitted, string Priority, string Status);

public sealed record TaskPreview(
    string Title, string Description, string Owner, string Due,
    string Priority, int Progress);

public sealed record ActivityPreview(
    string Initials, string Title, string Description,
    string Time, string Category);

public sealed record NotificationPreview(
    string Initials, string Title, string Description,
    string Time, string Category, bool IsUnread);
