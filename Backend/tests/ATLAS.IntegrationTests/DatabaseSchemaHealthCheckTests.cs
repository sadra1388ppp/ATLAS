using ATLAS.Infrastructure.HealthChecks;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using MySqlConnector;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class DatabaseSchemaHealthCheckTests
{
    [Fact]
    public async Task MariaDb_ready_check_accepts_the_complete_atlas_schema()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        var connectionStringBuilder = new MySqlConnectionStringBuilder(connectionString)
        {
            SslMode = MySqlSslMode.None
        };
        connectionString = connectionStringBuilder.ConnectionString;

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContextFactory<AtlasDbContext>(options =>
            options.UseMySql(
                connectionString,
                new MariaDbServerVersion(new Version(11, 4, 0))));

        services.AddHealthChecks().AddCheck<MariaDbHealthCheck>("mariadb");

        using var serviceProvider = services.BuildServiceProvider();
        var healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();
        var report = await healthCheckService.CheckHealthAsync(
            cancellationToken: TestContext.Current.CancellationToken);

        var entry = report.Entries["mariadb"];
        Assert.True(
            report.Status == HealthStatus.Healthy && entry.Status == HealthStatus.Healthy,
            $"MariaDB readiness failed. Status: {entry.Status}. Details: {entry.Description}");
    }
}
