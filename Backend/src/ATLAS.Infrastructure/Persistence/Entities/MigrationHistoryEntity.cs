using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace ATLAS.Infrastructure.Persistence.Entities;

[Table("__EFMigrationsHistory")]
public sealed class MigrationHistoryEntity
{
    [Key, Column("MigrationId"), MaxLength(150)]
    public string MigrationId { get; set; } = "";

    [Column("ProductVersion"), MaxLength(32)]
    public string ProductVersion { get; set; } = "";
}
