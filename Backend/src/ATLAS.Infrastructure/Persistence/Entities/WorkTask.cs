namespace ATLAS.Infrastructure.Persistence.Entities;

public sealed class WorkTask
{
    public long Id { get; set; }
    public string Status { get; set; } = string.Empty;
}
