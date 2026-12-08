using ATLAS.Api;
using ATLAS.Api.Endpoints;
using ATLAS.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((_, loggerConfiguration) =>
    loggerConfiguration.WriteTo.Console());

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddProblemDetails(options =>
{
    options.CustomizeProblemDetails = context =>
    {
        context.ProblemDetails.Extensions["traceId"] =
            context.HttpContext.TraceIdentifier;
    };
});
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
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
    .ConfigureResource(resource => resource.AddService("ATLAS.Api"))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        if (telemetryEndpoint is not null)
        {
            tracing.AddOtlpExporter(options =>
                options.Endpoint = telemetryEndpoint);
        }
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        if (telemetryEndpoint is not null)
        {
            metrics.AddOtlpExporter(options =>
                options.Endpoint = telemetryEndpoint);
        }
    });

var app = builder.Build();

app.UseExceptionHandler();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapHealthChecks(
    "/health/live",
    new HealthCheckOptions { Predicate = _ => false });

app.MapHealthChecks("/health/ready");

app.MapSystemEndpoints();
app.MapDashboardEndpoints();
app.MapUserEndpoints();
app.MapOrganizationEndpoints();

app.Run();

public partial class Program
{
}
