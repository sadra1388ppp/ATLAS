namespace ATLAS.Infrastructure.Persistence.Entities;

public sealed class InformationSchemaTable
{
    public string TableSchema { get; set; } = string.Empty;
    public string TableName { get; set; } = string.Empty;
    public string TableType { get; set; } = string.Empty;
    public string? Engine { get; set; }
    public string? TableCollation { get; set; }
}
