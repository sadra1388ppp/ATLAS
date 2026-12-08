using Microsoft.AspNetCore.Diagnostics;

namespace ATLAS.Api;

public sealed class GlobalExceptionHandler(
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        logger.LogError(
            exception,
            "Unhandled exception while processing {Method} {Path}. TraceId: {TraceId}",
            httpContext.Request.Method,
            httpContext.Request.Path,
            httpContext.TraceIdentifier);

        var extensions = new Dictionary<string, object?>
        {
            ["traceId"] = httpContext.TraceIdentifier
        };

        await Results.Problem(
            statusCode: StatusCodes.Status500InternalServerError,
            title: "An unexpected server error occurred.",
            detail: "The request could not be completed. Use the trace ID when contacting support.",
            extensions: extensions)
            .ExecuteAsync(httpContext);

        return true;
    }
}