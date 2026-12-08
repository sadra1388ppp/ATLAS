namespace ATLAS.Application.Organization;

public sealed record BranchSummary(
    long Id,
    string Code,
    string Name,
    string? Address,
    bool IsActive,
    long ActiveDepartmentCount);