namespace ATLAS.Infrastructure.Persistence.Entities;

public sealed class SchemaMigration
{
    public string Version { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime AppliedAtUtc { get; set; }
}
