using ATLAS.Infrastructure.Database;
using ATLAS.Infrastructure.Health;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microting.EntityFrameworkCore.MySql;
using Microting.EntityFrameworkCore.MySql.Infrastructure;

namespace ATLAS.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString =
            configuration.GetConnectionString("AtlasDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddHealthChecks().AddCheck(
                "database-configuration",
                () => HealthCheckResult.Unhealthy(
                    "ConnectionStrings:AtlasDatabase is not configured."),
                tags: new[] { "ready" });

            return services;
        }

        var configuredServerVersion =
            configuration["Database:ServerVersion"] ?? "11.4.0";

        if (!Version.TryParse(configuredServerVersion, out var serverVersion))
        {
            throw new InvalidOperationException(
                "Database:ServerVersion must be a valid version such as 11.4.0.");
        }

        services.AddDbContextFactory<AtlasDbContext>(options =>
            options.UseMySql(
                connectionString,
                new MariaDbServerVersion(serverVersion)));

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>(
                "database",
                tags: new[] { "ready" });

        return services;
    }
}
