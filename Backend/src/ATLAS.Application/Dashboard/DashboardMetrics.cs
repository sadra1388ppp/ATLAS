namespace ATLAS.Application.Dashboard;

public sealed record DashboardMetrics(
    long TotalUsers,
    long ActiveUsers,
    long ActiveBranches,
    long ActiveDepartments,
    long OpenRequests,
    long OpenTasks);