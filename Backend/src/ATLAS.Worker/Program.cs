using ATLAS.Infrastructure;
using ATLAS.Worker.Messaging;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Exporter;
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

        builder.Services.AddSerilog((_, loggerConfiguration) =>
            loggerConfiguration.WriteTo.Console());

        if (string.IsNullOrWhiteSpace(
                builder.Configuration.GetConnectionString("AtlasDatabase")))
        {
            throw new InvalidOperationException(
                "ConnectionStrings:AtlasDatabase is required to run ATLAS.Worker.");
        }

        var rabbitMqOptions = builder.Configuration
            .GetSection("Messaging:RabbitMq")
            .Get<RabbitMqOptions>() ?? new RabbitMqOptions();

        rabbitMqOptions.Validate();

        builder.Services.AddInfrastructure(builder.Configuration);
        builder.Services.Configure<RabbitMqOptions>(
            builder.Configuration.GetSection("Messaging:RabbitMq"));

        builder.Services.AddSingleton<RabbitMqConnectionProvider>();
        builder.Services.AddSingleton<RabbitMqTopology>();
        builder.Services.AddSingleton<IRabbitMqPublisher, RabbitMqEventPublisher>();

        builder.Services.AddSingleton<IIntegrationEventHandler, NotificationRequestedEventHandler>();
        builder.Services.AddSingleton<IntegrationEventDispatcher>();

        builder.Services.AddHostedService<OutboxPublisherService>();
        builder.Services.AddHostedService<RabbitMqConsumerService>();

        Uri? telemetryEndpoint = null;

        if (Uri.TryCreate(
                builder.Configuration["Telemetry:OtlpEndpoint"],
                UriKind.Absolute,
                out var configuredTelemetryEndpoint))
        {
            telemetryEndpoint = configuredTelemetryEndpoint;
        }

        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource => resource.AddService("ATLAS.Worker"))
            .WithTracing(tracing =>
            {
                tracing.AddHttpClientInstrumentation();

                if (telemetryEndpoint is not null)
                {
                    tracing.AddOtlpExporter(options =>
                        options.Endpoint = telemetryEndpoint);
                }
            })
            .WithMetrics(metrics =>
            {
                metrics.AddHttpClientInstrumentation();

                if (telemetryEndpoint is not null)
                {
                    metrics.AddOtlpExporter(options =>
                        options.Endpoint = telemetryEndpoint);
                }
            });

        await builder.Build().RunAsync();
    }
}
