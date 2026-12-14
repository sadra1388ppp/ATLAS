using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class DatabaseMigrationModelTests
{
    [Fact]
    public void Ef_core_model_matches_the_committed_migration_snapshot()
    {
        var options = new DbContextOptionsBuilder<AtlasDbContext>()
            .UseMySql(
                string.Empty,
                new MariaDbServerVersion(new Version(11, 4, 0)))
            .Options;

        using var db = new AtlasDbContext(options);

        Assert.False(
            db.Database.HasPendingModelChanges(),
            "The EF Core model has changes that are not represented by a committed migration.");
    }
}
