using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class MySqlProviderMappingProbeTests
{
    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase")
        ?? throw new InvalidOperationException(
            "The isolated provider probe requires the ephemeral CI database configuration.");

    [Fact]
    public void MySql_provider_maps_a_plain_string_property()
    {
        using var db = new PlainStringProbeContext(CreateOptions<PlainStringProbeContext>());
        AssertMapped<PlainStringProbeRecord>(db);
    }

    [Fact]
    public void MySql_provider_maps_char_36_string_property()
    {
        using var db = new CharStringProbeContext(CreateOptions<CharStringProbeContext>());
        AssertMapped<CharStringProbeRecord>(db);
    }

    [Fact]
    public void MySql_provider_maps_text_string_property()
    {
        using var db = new TextStringProbeContext(CreateOptions<TextStringProbeContext>());
        AssertMapped<TextStringProbeRecord>(db);
    }

    [Fact]
    public void MySql_provider_maps_longtext_string_property()
    {
        using var db = new LongTextStringProbeContext(CreateOptions<LongTextStringProbeContext>());
        AssertMapped<LongTextStringProbeRecord>(db);
    }

    private static DbContextOptions<TContext> CreateOptions<TContext>()
        where TContext : DbContext
    {
        return new DbContextOptionsBuilder<TContext>()
            .UseMySql(ConnectionString, new MariaDbServerVersion(new Version(11, 4, 0)))
            .Options;
    }

    private static void AssertMapped<TEntity>(DbContext db)
        where TEntity : class
    {
        var property = db.Model
            .FindEntityType(typeof(TEntity))!
            .GetProperties()
            .Single(x => x.Name == "Value");

        Assert.NotNull(property.GetTypeMapping());
    }
}

internal sealed class PlainStringProbeContext(
    DbContextOptions<PlainStringProbeContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PlainStringProbeRecord>(entity =>
        {
            entity.ToTable("provider_plain_probe");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Value).HasMaxLength(100);
        });
    }
}

internal sealed class CharStringProbeContext(
    DbContextOptions<CharStringProbeContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CharStringProbeRecord>(entity =>
        {
            entity.ToTable("provider_char_probe");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Value).HasColumnType("char(36)").HasMaxLength(36);
        });
    }
}

internal sealed class TextStringProbeContext(
    DbContextOptions<TextStringProbeContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TextStringProbeRecord>(entity =>
        {
            entity.ToTable("provider_text_probe");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Value).HasColumnType("text");
        });
    }
}

internal sealed class LongTextStringProbeContext(
    DbContextOptions<LongTextStringProbeContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LongTextStringProbeRecord>(entity =>
        {
            entity.ToTable("provider_longtext_probe");
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Value).HasColumnType("longtext");
        });
    }
}

internal sealed class PlainStringProbeRecord
{
    public int Id { get; set; }
    public string Value { get; set; } = string.Empty;
}

internal sealed class CharStringProbeRecord
{
    public int Id { get; set; }
    public string Value { get; set; } = string.Empty;
}

internal sealed class TextStringProbeRecord
{
    public int Id { get; set; }
    public string Value { get; set; } = string.Empty;
}

internal sealed class LongTextStringProbeRecord
{
    public int Id { get; set; }
    public string Value { get; set; } = string.Empty;
}
