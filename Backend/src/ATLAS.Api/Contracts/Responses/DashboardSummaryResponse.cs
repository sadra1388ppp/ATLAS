namespace ATLAS.Api.Contracts.Responses;

public sealed record DashboardSummaryResponse(
    long TotalUsers,
    long ActiveUsers,
    long ActiveBranches,
    long ActiveDepartments,
    long OpenRequests,
    long OpenTasks);