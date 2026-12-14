using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class MySqlProviderMappingProbeTests
{
    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase")
        ?? throw new InvalidOperationException(
            "The isolated provider probe requires the ephemeral CI database configuration.");

    [Fact]
    public void Atlas_context_maps_every_property_in_the_complete_relational_model()
    {
        var options = new DbContextOptionsBuilder<AtlasDbContext>()
            .UseMySql(ConnectionString, new MariaDbServerVersion(new Version(11, 4, 0)))
            .Options;

        using var db = new AtlasDbContext(options);
        var properties = db.Model.GetEntityTypes()
            .SelectMany(entity => entity.GetProperties())
            .ToArray();

        foreach (var property in properties)
        {
            try
            {
                _ = property.GetColumnType();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Failed to map {property.DeclaringType.DisplayName()}.{property.Name} ({property.ClrType.FullName}).",
                    exception);
            }
        }

        Assert.NotNull(db.Model.GetRelationalModel());
    }

    [Fact]
    public void Generated_migration_snapshot_builds_a_complete_relational_model()
    {
        var snapshotType = typeof(AtlasDbContext).Assembly.GetType(
            "ATLAS.Infrastructure.Persistence.Migrations.AtlasDbContextModelSnapshot",
            throwOnError: true)!;
        var snapshot = Activator.CreateInstance(snapshotType, nonPublic: true)!;
        var modelProperty = snapshotType.GetProperty("Model")
            ?? throw new InvalidOperationException("The generated EF Core model snapshot does not expose its model.");
        var snapshotModel = (IModel)modelProperty.GetValue(snapshot)!;

        var options = new DbContextOptionsBuilder<AtlasDbContext>()
            .UseMySql(ConnectionString, new MariaDbServerVersion(new Version(11, 4, 0)))
            .Options;
        using var db = new AtlasDbContext(options);
        var model = db.GetService<IModelRuntimeInitializer>().Initialize(snapshotModel);

        foreach (var property in model.GetEntityTypes().SelectMany(entity => entity.GetProperties()))
        {
            try
            {
                _ = property.GetColumnType();
            }
            catch (Exception exception)
            {
                throw new InvalidOperationException(
                    $"Snapshot failed to map {property.DeclaringType.DisplayName()}.{property.Name} ({property.ClrType.FullName}).",
                    exception);
            }
        }

        Assert.NotNull(model.GetRelationalModel());
    }

    [Fact]
    public void MySql_provider_maps_a_plain_string_property() =>
        AssertMapped<PlainStringProbeContext, PlainStringProbeRecord, string>();

    [Fact]
    public void MySql_provider_maps_a_fixed_length_string_property() =>
        AssertMapped<FixedStringProbeContext, FixedStringProbeRecord, string>();

    [Fact]
    public void MySql_provider_maps_a_text_string_property() =>
        AssertMapped<TextStringProbeContext, TextStringProbeRecord, string>();

    [Fact]
    public void MySql_provider_maps_a_longtext_string_property() =>
        AssertMapped<LongTextStringProbeContext, LongTextStringProbeRecord, string>();

    [Fact]
    public void MySql_provider_maps_int64_property() =>
        AssertMapped<Int64ProbeContext, Int64ProbeRecord, long>();

    [Fact]
    public void MySql_provider_maps_nullable_int64_property() =>
        AssertMapped<NullableInt64ProbeContext, NullableInt64ProbeRecord, long?>();

    [Fact]
    public void MySql_provider_maps_uint32_property() =>
        AssertMapped<UInt32ProbeContext, UInt32ProbeRecord, uint>();

    [Fact]
    public void MySql_provider_maps_byte_property() =>
        AssertMapped<ByteProbeContext, ByteProbeRecord, byte>();

    [Fact]
    public void MySql_provider_maps_boolean_property() =>
        AssertMapped<BooleanProbeContext, BooleanProbeRecord, bool>();

    [Fact]
    public void MySql_provider_maps_datetime_property() =>
        AssertMapped<DateTimeProbeContext, DateTimeProbeRecord, DateTime>();

    [Fact]
    public void MySql_provider_maps_nullable_datetime_property() =>
        AssertMapped<NullableDateTimeProbeContext, NullableDateTimeProbeRecord, DateTime?>();

    private static void AssertMapped<TContext, TEntity, TValue>()
        where TContext : DbContext
        where TEntity : class
    {
        var options = new DbContextOptionsBuilder<TContext>()
            .UseMySql(ConnectionString, new MariaDbServerVersion(new Version(11, 4, 0)))
            .Options;

        using var db = (TContext)Activator.CreateInstance(typeof(TContext), options)!;

        // Force creation of the complete relational model. GetTypeMapping alone
        // does not exercise all provider paths used by migrations/database update.
        Assert.NotNull(db.Model.GetRelationalModel());

        var property = db.Model
            .FindEntityType(typeof(TEntity))!
            .FindProperty("Value");

        Assert.NotNull(property);
        Assert.NotNull(property!.GetTypeMapping());
    }
}

internal abstract class PropertyProbeContext<TEntity, TValue>(
    DbContextOptions options) : DbContext(options)
    where TEntity : class
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TEntity>(entity =>
        {
            entity.ToTable(typeof(TEntity).Name);
            entity.HasKey("Id");
            entity.Property<TValue>("Value");
        });
    }
}

internal sealed class PlainStringProbeContext(DbContextOptions<PlainStringProbeContext> options)
    : PropertyProbeContext<PlainStringProbeRecord, string>(options) { }
internal sealed class FixedStringProbeContext(DbContextOptions<FixedStringProbeContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<FixedStringProbeRecord>(entity =>
        {
            entity.ToTable(nameof(FixedStringProbeRecord));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Value).HasMaxLength(36).IsFixedLength();
        });
    }
}
internal sealed class TextStringProbeContext(DbContextOptions<TextStringProbeContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TextStringProbeRecord>(entity =>
        {
            entity.ToTable(nameof(TextStringProbeRecord));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Value).HasColumnType("text");
        });
    }
}
internal sealed class LongTextStringProbeContext(DbContextOptions<LongTextStringProbeContext> options)
    : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LongTextStringProbeRecord>(entity =>
        {
            entity.ToTable(nameof(LongTextStringProbeRecord));
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Value).HasColumnType("longtext");
        });
    }
}
internal sealed class Int64ProbeContext(DbContextOptions<Int64ProbeContext> options)
    : PropertyProbeContext<Int64ProbeRecord, long>(options) { }
internal sealed class NullableInt64ProbeContext(DbContextOptions<NullableInt64ProbeContext> options)
    : PropertyProbeContext<NullableInt64ProbeRecord, long?>(options) { }
internal sealed class UInt32ProbeContext(DbContextOptions<UInt32ProbeContext> options)
    : PropertyProbeContext<UInt32ProbeRecord, uint>(options) { }
internal sealed class ByteProbeContext(DbContextOptions<ByteProbeContext> options)
    : PropertyProbeContext<ByteProbeRecord, byte>(options) { }
internal sealed class BooleanProbeContext(DbContextOptions<BooleanProbeContext> options)
    : PropertyProbeContext<BooleanProbeRecord, bool>(options) { }
internal sealed class DateTimeProbeContext(DbContextOptions<DateTimeProbeContext> options)
    : PropertyProbeContext<DateTimeProbeRecord, DateTime>(options) { }
internal sealed class NullableDateTimeProbeContext(DbContextOptions<NullableDateTimeProbeContext> options)
    : PropertyProbeContext<NullableDateTimeProbeRecord, DateTime?>(options) { }

internal sealed class PlainStringProbeRecord { public int Id { get; set; } public string Value { get; set; } = ""; }
internal sealed class FixedStringProbeRecord { public int Id { get; set; } public string Value { get; set; } = ""; }
internal sealed class TextStringProbeRecord { public int Id { get; set; } public string Value { get; set; } = ""; }
internal sealed class LongTextStringProbeRecord { public int Id { get; set; } public string Value { get; set; } = ""; }
internal sealed class Int64ProbeRecord { public int Id { get; set; } public long Value { get; set; } }
internal sealed class NullableInt64ProbeRecord { public int Id { get; set; } public long? Value { get; set; } }
internal sealed class UInt32ProbeRecord { public int Id { get; set; } public uint Value { get; set; } }
internal sealed class ByteProbeRecord { public int Id { get; set; } public byte Value { get; set; } }
internal sealed class BooleanProbeRecord { public int Id { get; set; } public bool Value { get; set; } }
internal sealed class DateTimeProbeRecord { public int Id { get; set; } public DateTime Value { get; set; } }
internal sealed class NullableDateTimeProbeRecord { public int Id { get; set; } public DateTime? Value { get; set; } }
