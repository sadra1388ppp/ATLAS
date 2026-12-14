using ATLAS.Infrastructure;
using ATLAS.Infrastructure.HealthChecks;
using Microsoft.Extensions.Configuration;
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

        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:AtlasDatabase"] = connectionString,
                ["Database:ServerVersion"] = "11.4.0"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddInfrastructure(configuration);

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
