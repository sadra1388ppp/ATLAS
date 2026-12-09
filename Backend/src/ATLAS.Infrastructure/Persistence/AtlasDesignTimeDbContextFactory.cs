using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ATLAS.Infrastructure.Persistence;

public sealed class AtlasDesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<AtlasDbContext>
{
    public AtlasDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "ConnectionStrings__AtlasDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Set ConnectionStrings__AtlasDatabase before creating migrations.");
        }

        var options = new DbContextOptionsBuilder<AtlasDbContext>()
            .UseMySql(
                connectionString,
                new MariaDbServerVersion(new Version(11, 4, 0)))
            .Options;

        return new AtlasDbContext(options);
    }
}