using ATLAS.Application.Dashboard;
using ATLAS.Application.Messaging;
using ATLAS.Application.Organization;
using ATLAS.Application.Users;
using ATLAS.Infrastructure.HealthChecks;
using ATLAS.Infrastructure.Messaging;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Infrastructure.ReadServices;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ATLAS.Infrastructure;

public static class InfrastructureServiceRegistration
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("AtlasDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            services.AddHealthChecks().AddCheck(
                "database-configuration",
                () => HealthCheckResult.Unhealthy(
                    "The local database credential is missing. Configure ConnectionStrings:AtlasDatabase using .NET user-secrets or an environment variable."),
                tags: new[] { "ready" });

            return services;
        }

        var configuredServerVersion = configuration["Database:ServerVersion"] ?? "11.4.0";
        if (!Version.TryParse(configuredServerVersion, out var serverVersion))
            throw new InvalidOperationException("Database:ServerVersion must be a valid MariaDB version.");

        void ConfigureDbContext(DbContextOptionsBuilder options) =>
            options.UseMySql(connectionString, new MariaDbServerVersion(serverVersion));

        services.AddDbContextFactory<AtlasDbContext>(ConfigureDbContext);
        services.AddScoped<AtlasDatabaseMigrator>();
        services.AddScoped<IDashboardReadService, DashboardReadService>();
        services.AddScoped<IUserDirectoryReadService, UserDirectoryReadService>();
        services.AddScoped<IBranchReadService, BranchReadService>();
        services.AddScoped<IOutboxWriter, OutboxWriter>();
        services.AddScoped<IUnitOfWork, AtlasUnitOfWork>();

        services.AddHealthChecks()
            .AddCheck<MariaDbHealthCheck>("mariadb", tags: new[] { "ready" });

        return services;
    }
}
