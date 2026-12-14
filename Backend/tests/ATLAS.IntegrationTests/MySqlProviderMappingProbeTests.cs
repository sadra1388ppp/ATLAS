using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class MySqlProviderMappingProbeTests
{
    // This probe isolates provider type mapping from the application model.
    [Fact]
    public void MySql_provider_maps_a_plain_string_property()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase");

        Assert.False(
            string.IsNullOrWhiteSpace(connectionString),
            "The isolated provider probe requires the ephemeral CI database configuration.");

        var options = new DbContextOptionsBuilder<MySqlProviderMappingProbeContext>()
            .UseMySql(
                connectionString!,
                new MariaDbServerVersion(new Version(11, 4, 0)))
            .Options;

        using var db = new MySqlProviderMappingProbeContext(options);
        var property = db.Model
            .FindEntityType(typeof(ProviderProbeRecord))!
            .FindProperty(nameof(ProviderProbeRecord.Name));

        Assert.NotNull(property);
        Assert.NotNull(property!.GetTypeMapping());
    }
}

internal sealed class MySqlProviderMappingProbeContext(
    DbContextOptions<MySqlProviderMappingProbeContext> options) : DbContext(options)
{
    public DbSet<ProviderProbeRecord> Records => Set<ProviderProbeRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProviderProbeRecord>(entity =>
        {
            entity.ToTable("provider_mapping_probe");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Name).HasMaxLength(100);
        });
    }
}

internal sealed class ProviderProbeRecord
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}
