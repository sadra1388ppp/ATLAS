namespace ATLAS.Infrastructure.Persistence.Entities;

public sealed class Department
{
    public long Id { get; set; }
    public long BranchId { get; set; }
    public bool IsActive { get; set; }
}
