namespace ATLAS.Application.Dashboard;

public sealed record DashboardSummary(
    long TotalUsers,
    long ActiveUsers,
    long ActiveBranches,
    long ActiveDepartments,
    long OpenRequests,
    long OpenTasks);