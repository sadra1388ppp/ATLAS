using ATLAS.Infrastructure;
using ATLAS.Worker;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddSerilog((_, loggerConfiguration) =>
    loggerConfiguration.WriteTo.Console());

builder.Services.AddInfrastructure(builder.Configuration);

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

builder.Services.AddHostedService<Worker>();

await builder.Build().RunAsync();
