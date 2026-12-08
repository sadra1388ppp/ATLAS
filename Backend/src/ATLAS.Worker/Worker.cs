using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace ATLAS.Worker;

public sealed class Worker(
    ILogger<Worker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
    {
        logger.LogInformation("ATLAS Worker host started.");

        try
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            logger.LogInformation("ATLAS Worker host is stopping.");
        }
    }
}
