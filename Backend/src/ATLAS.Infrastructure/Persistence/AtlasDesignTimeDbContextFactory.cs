using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Configuration;

namespace ATLAS.Infrastructure.Persistence;

public sealed class AtlasDesignTimeDbContextFactory
    : IDesignTimeDbContextFactory<AtlasDbContext>
{
    public AtlasDbContext CreateDbContext(string[] args)
    {
        var configuration = new ConfigurationBuilder()
            .AddUserSecrets(typeof(AtlasDesignTimeDbContextFactory).Assembly, optional: true)
            .Build();

        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase")
            ?? configuration.GetConnectionString("AtlasDatabase")
            ?? string.Empty;

        var serverVersionText =
            Environment.GetEnvironmentVariable("Database__ServerVersion")
            ?? configuration["Database:ServerVersion"]
            ?? "11.4.0";

        if (!Version.TryParse(serverVersionText, out var serverVersion))
            throw new InvalidOperationException("Database:ServerVersion must be a valid MariaDB version.");

        var options = new DbContextOptionsBuilder<AtlasDbContext>()
            .UseMySql(connectionString, new MariaDbServerVersion(serverVersion))
            .Options;

        return new AtlasDbContext(options);
    }
}
