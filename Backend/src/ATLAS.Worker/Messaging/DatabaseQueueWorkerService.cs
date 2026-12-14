using System.Text.Json;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ATLAS.Worker.Messaging;

public sealed class DatabaseQueueWorkerService(
    IDbContextFactory<AtlasDbContext> contextFactory,
    IntegrationEventDispatcher dispatcher,
    IOptions<DatabaseQueueOptions> options,
    ILogger<DatabaseQueueWorkerService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ATLAS database queue worker started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var batch = await ClaimBatchAsync(stoppingToken);
                if (batch.Count == 0)
                {
                    await Task.Delay(options.Value.PollIntervalMilliseconds, stoppingToken);
                    continue;
                }

                foreach (var item in batch)
                {
                    stoppingToken.ThrowIfCancellationRequested();
                    await ProcessAsync(item, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Database queue polling failed; retrying shortly.");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }

        logger.LogInformation("ATLAS database queue worker stopped.");
    }

    private async Task<IReadOnlyList<QueueMessage>> ClaimBatchAsync(CancellationToken token)
    {
        await using var db = await contextFactory.CreateDbContextAsync(token);
        var now = DateTime.UtcNow;
        var candidates = await db.OutboxMessages
            .AsNoTracking()
            .Where(x => x.ProcessedAtUtc == null &&
                        x.DeadLetteredAtUtc == null &&
                        x.NextAttemptAtUtc <= now &&
                        (x.LockedUntilUtc == null || x.LockedUntilUtc < now))
            .OrderBy(x => x.CreatedAtUtc)
            .ThenBy(x => x.EventId)
            .Select(x => x.EventId)
            .Take(options.Value.BatchSize)
            .ToListAsync(token);

        var claimed = new List<QueueMessage>(candidates.Count);
        var leaseUntil = now.AddSeconds(options.Value.LeaseSeconds);

        foreach (var eventId in candidates)
        {
            var affected = await db.OutboxMessages
                .Where(x => x.EventId == eventId &&
                            x.ProcessedAtUtc == null &&
                            x.DeadLetteredAtUtc == null &&
                            x.NextAttemptAtUtc <= now &&
                            (x.LockedUntilUtc == null || x.LockedUntilUtc < now))
                .ExecuteUpdateAsync(update => update
                    .SetProperty(x => x.LockedUntilUtc, leaseUntil), token);

            if (affected != 1)
                continue;

            var message = await db.OutboxMessages
                .AsNoTracking()
                .Where(x => x.EventId == eventId)
                .Select(x => new QueueMessage(
                    x.EventId,
                    x.EventType,
                    x.Payload,
                    x.OccurredAtUtc,
                    x.AttemptCount))
                .SingleAsync(token);

            claimed.Add(message);
        }

        return claimed;
    }

    private async Task ProcessAsync(QueueMessage message, CancellationToken token)
    {
        try
        {
            using var payload = JsonDocument.Parse(message.Payload);
            var envelope = new IntegrationEventEnvelope(
                Guid.Parse(message.EventId),
                message.EventType,
                1,
                new DateTimeOffset(DateTime.SpecifyKind(message.OccurredAtUtc, DateTimeKind.Utc)),
                payload.RootElement.Clone());

            await dispatcher.DispatchAsync(envelope, token);

            await using var db = await contextFactory.CreateDbContextAsync(token);
            var entity = await db.OutboxMessages.SingleOrDefaultAsync(
                x => x.EventId == message.EventId, token);

            if (entity is not null && entity.ProcessedAtUtc is null)
            {
                entity.ProcessedAtUtc = DateTime.UtcNow;
                entity.LockedUntilUtc = null;
                entity.LastError = null;
                await db.SaveChangesAsync(token);
            }

            logger.LogInformation("Queue event {EventId} ({EventType}) processed.",
                message.EventId, message.EventType);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            throw;
        }
        catch (PermanentIntegrationEventException exception)
        {
            await DeadLetterAsync(message.EventId, exception, token);
            logger.LogError(exception, "Queue event {EventId} moved to dead letter.", message.EventId);
        }
        catch (Exception exception)
        {
            await using var db = await contextFactory.CreateDbContextAsync(token);
            var entity = await db.OutboxMessages.SingleOrDefaultAsync(
                x => x.EventId == message.EventId, token);

            if (entity is null || entity.ProcessedAtUtc is not null)
                return;

            var nextAttempt = entity.AttemptCount + 1;
            if (nextAttempt >= (uint)options.Value.MaxAttempts)
            {
                entity.DeadLetteredAtUtc = DateTime.UtcNow;
                entity.LockedUntilUtc = null;
                entity.LastError = Truncate(exception.Message, 1900);
                await db.SaveChangesAsync(token);
                logger.LogError(exception, "Queue event {EventId} exhausted retries.", message.EventId);
                return;
            }

            var delay = Math.Min(300, 5 * (1 << Math.Min((int)nextAttempt, 6)));
            entity.AttemptCount = nextAttempt;
            entity.NextAttemptAtUtc = DateTime.UtcNow.AddSeconds(delay);
            entity.LockedUntilUtc = null;
            entity.LastError = Truncate(exception.Message, 1900);
            await db.SaveChangesAsync(token);

            logger.LogWarning(exception,
                "Queue event {EventId} retry {Attempt} scheduled in {Delay}s.",
                message.EventId, nextAttempt, delay);
        }
    }

    private async Task DeadLetterAsync(string eventId, Exception exception, CancellationToken token)
    {
        await using var db = await contextFactory.CreateDbContextAsync(token);
        var entity = await db.OutboxMessages.SingleOrDefaultAsync(
            x => x.EventId == eventId, token);

        if (entity is null || entity.ProcessedAtUtc is not null)
            return;

        entity.DeadLetteredAtUtc = DateTime.UtcNow;
        entity.LockedUntilUtc = null;
        entity.LastError = Truncate(exception.Message, 1900);
        await db.SaveChangesAsync(token);
    }

    private static string Truncate(string value, int length) =>
        value.Length <= length ? value : value[..length];

    private sealed record QueueMessage(
        string EventId,
        string EventType,
        string Payload,
        DateTime OccurredAtUtc,
        uint AttemptCount);
}

public sealed class DatabaseQueueOptions
{
    public int BatchSize { get; set; } = 50;
    public int PollIntervalMilliseconds { get; set; } = 500;
    public int LeaseSeconds { get; set; } = 60;
    public int MaxAttempts { get; set; } = 5;

    public void Validate()
    {
        if (BatchSize is < 1 or > 500 || PollIntervalMilliseconds < 100 ||
            LeaseSeconds < 10 || MaxAttempts < 1)
            throw new InvalidOperationException("Database queue settings are outside supported limits.");
    }
}
