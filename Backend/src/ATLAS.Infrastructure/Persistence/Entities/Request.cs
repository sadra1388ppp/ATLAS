namespace ATLAS.Infrastructure.Persistence.Entities;

public sealed class Request
{
    public long Id { get; set; }
    public string Status { get; set; } = string.Empty;
}
