using ATLAS.Infrastructure.HealthChecks;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class DatabaseSchemaHealthCheckTests
{
    [Fact]
    public async Task MariaDb_ready_check_accepts_the_complete_atlas_schema()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase");

        // The regular build job has no MariaDB service. The database-first CI job
        // supplies this connection string and runs this test against a real server.
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        var services = new ServiceCollection();
        services.AddLogging();

        services.AddDbContextFactory<AtlasDbContext>(options =>
            options.UseMySql(
                connectionString,
                new MariaDbServerVersion(new Version(11, 4, 0))));

        services.AddHealthChecks()
            .AddCheck<MariaDbHealthCheck>("mariadb");

        using var serviceProvider = services.BuildServiceProvider();
        var healthCheckService =
            serviceProvider.GetRequiredService<HealthCheckService>();

        var report = await healthCheckService.CheckHealthAsync(
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Equal(HealthStatus.Healthy, report.Status);
        Assert.Equal(
            HealthStatus.Healthy,
            report.Entries["mariadb"].Status);
    }
}
