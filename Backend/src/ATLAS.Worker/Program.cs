using ATLAS.Infrastructure;
using ATLAS.Worker.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

namespace ATLAS.Worker;

public static class WorkerProgram
{
    public static async Task Main(string[] args)
    {
        var builder = Host.CreateApplicationBuilder(args);
        builder.Services.AddSerilog((_, logger) => logger.WriteTo.Console());
        if (string.IsNullOrWhiteSpace(builder.Configuration.GetConnectionString("AtlasDatabase")))
            throw new InvalidOperationException("ConnectionStrings:AtlasDatabase is required to run ATLAS.Worker.");

        var queueOptions = builder.Configuration.GetSection("Messaging:DatabaseQueue")
            .Get<DatabaseQueueOptions>() ?? new DatabaseQueueOptions();
        queueOptions.Validate();

        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.Configure<DatabaseQueueOptions>(
            builder.Configuration.GetSection("Messaging:DatabaseQueue"));
        builder.Services.AddSingleton<IIntegrationEventHandler, NotificationRequestedEventHandler>();
        builder.Services.AddSingleton<IntegrationEventDispatcher>();
        builder.Services.AddHostedService<DatabaseQueueWorkerService>();

        Uri? telemetryEndpoint = null;
        if (Uri.TryCreate(builder.Configuration["Telemetry:OtlpEndpoint"], UriKind.Absolute, out var endpoint))
            telemetryEndpoint = endpoint;

        builder.Services.AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("ATLAS.Worker"))
            .WithTracing(tracing =>
            {
                tracing.AddHttpClientInstrumentation();
                if (telemetryEndpoint is not null)
                    tracing.AddOtlpExporter(options => options.Endpoint = telemetryEndpoint);
            })
            .WithMetrics(metrics =>
            {
                metrics.AddHttpClientInstrumentation();
                if (telemetryEndpoint is not null)
                    metrics.AddOtlpExporter(options => options.Endpoint = telemetryEndpoint);
            });

        await builder.Build().RunAsync();
    }
}
