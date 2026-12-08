namespace ATLAS.Desktop.Models;

public sealed record DashboardSummary(
    long TotalUsers,
    long ActiveUsers,
    long ActiveBranches,
    long ActiveDepartments,
    long OpenRequests,
    long OpenTasks);