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
                    await Task.Delay(
                        options.Value.PollIntervalMilliseconds,
                        stoppingToken);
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
                logger.LogError(
                    exception,
                    "Database queue polling failed; retrying shortly.");
                await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken);
            }
        }

        logger.LogInformation("ATLAS database queue worker stopped.");
    }

    private async Task<IReadOnlyList<QueueMessage>> ClaimBatchAsync(
        CancellationToken cancellationToken)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var candidates = await db.OutboxMessages
            .AsNoTracking()
            .Where(message =>
                message.ProcessedAtUtc == null &&
                message.DeadLetteredAtUtc == null &&
                message.NextAttemptAtUtc <= now &&
                (message.LockedUntilUtc == null || message.LockedUntilUtc < now))
            .OrderBy(message => message.CreatedAtUtc)
            .ThenBy(message => message.EventId)
            .Take(options.Value.BatchSize)
            .Select(message => new QueueCandidate(
                message.EventId,
                message.EventType,
                message.Payload,
                message.OccurredAtUtc,
                message.AttemptCount,
                message.LockedUntilUtc))
            .ToListAsync(cancellationToken);

        if (candidates.Count == 0)
        {
            return [];
        }

        var leaseUntilUtc = ToMariaDbDateTime6(now.AddSeconds(options.Value.LeaseSeconds));
        var claimedMessages = new List<QueueMessage>(candidates.Count);

        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        foreach (var candidate in candidates)
        {
            var updatedRows = await db.OutboxMessages
                .Where(message =>
                    message.EventId == candidate.EventId &&
                    message.ProcessedAtUtc == null &&
                    message.DeadLetteredAtUtc == null &&
                    message.NextAttemptAtUtc <= now &&
                    message.LockedUntilUtc == candidate.PreviousLockUntilUtc)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(
                        message => message.LockedUntilUtc,
                        leaseUntilUtc),
                    cancellationToken);

            if (updatedRows == 1)
            {
                claimedMessages.Add(new QueueMessage(
                    candidate.EventId,
                    candidate.EventType,
                    candidate.Payload,
                    candidate.OccurredAtUtc,
                    candidate.AttemptCount,
                    leaseUntilUtc));
            }
        }

        await transaction.CommitAsync(cancellationToken);
        return claimedMessages;
    }

    private async Task ProcessAsync(
        QueueMessage message,
        CancellationToken cancellationToken)
    {
        var eventId = Guid.Parse(message.EventId);

        try
        {
            using var payload = JsonDocument.Parse(message.Payload);
            var occurredAtUtc = new DateTimeOffset(
                DateTime.SpecifyKind(message.OccurredAtUtc, DateTimeKind.Utc));

            var envelope = new IntegrationEventEnvelope(
                eventId,
                message.EventType,
                1,
                occurredAtUtc,
                payload.RootElement.Clone());

            await dispatcher.DispatchAsync(envelope, cancellationToken);
            await MarkProcessedAsync(message, cancellationToken);

            logger.LogInformation(
                "Queue event {EventId} ({EventType}) processed.",
                eventId,
                message.EventType);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (PermanentIntegrationEventException exception)
        {
            await DeadLetterAsync(message, exception, cancellationToken);

            logger.LogError(
                exception,
                "Queue event {EventId} moved to dead letter.",
                eventId);
        }
        catch (Exception exception)
        {
            var nextAttempt = message.AttemptCount + 1U;

            if (nextAttempt >= (uint)options.Value.MaxAttempts)
            {
                await DeadLetterAsync(message, exception, cancellationToken);

                logger.LogError(
                    exception,
                    "Queue event {EventId} exhausted retries.",
                    eventId);
                return;
            }

            var exponent = (int)Math.Min(nextAttempt, 6U);
            var delaySeconds = Math.Min(300, 5 * (1 << exponent));
            await ScheduleRetryAsync(
                message,
                nextAttempt,
                delaySeconds,
                exception,
                cancellationToken);

            logger.LogWarning(
                exception,
                "Queue event {EventId} retry {Attempt} scheduled in {Delay}s.",
                eventId,
                nextAttempt,
                delaySeconds);
        }
    }

    private async Task MarkProcessedAsync(
        QueueMessage message,
        CancellationToken cancellationToken)
    {
        var processedAtUtc = DateTime.UtcNow;

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.OutboxMessages
            .Where(item =>
                item.EventId == message.EventId &&
                item.ProcessedAtUtc == null &&
                item.LockedUntilUtc == message.LeaseUntilUtc)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.ProcessedAtUtc, processedAtUtc)
                    .SetProperty(item => item.LockedUntilUtc, (DateTime?)null)
                    .SetProperty(item => item.LastError, (string?)null),
                cancellationToken);
    }

    private async Task ScheduleRetryAsync(
        QueueMessage message,
        uint nextAttempt,
        int delaySeconds,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var nextAttemptAtUtc = DateTime.UtcNow.AddSeconds(delaySeconds);
        var error = Truncate(exception.Message, 1900);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.OutboxMessages
            .Where(item =>
                item.EventId == message.EventId &&
                item.ProcessedAtUtc == null &&
                item.DeadLetteredAtUtc == null &&
                item.LockedUntilUtc == message.LeaseUntilUtc)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.AttemptCount, nextAttempt)
                    .SetProperty(item => item.NextAttemptAtUtc, nextAttemptAtUtc)
                    .SetProperty(item => item.LockedUntilUtc, (DateTime?)null)
                    .SetProperty(item => item.LastError, error),
                cancellationToken);
    }

    private async Task DeadLetterAsync(
        QueueMessage message,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var deadLetteredAtUtc = DateTime.UtcNow;
        var error = Truncate(exception.Message, 1900);

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await db.OutboxMessages
            .Where(item =>
                item.EventId == message.EventId &&
                item.ProcessedAtUtc == null &&
                item.LockedUntilUtc == message.LeaseUntilUtc)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(item => item.DeadLetteredAtUtc, deadLetteredAtUtc)
                    .SetProperty(item => item.LockedUntilUtc, (DateTime?)null)
                    .SetProperty(item => item.LastError, error),
                cancellationToken);
    }

    private static DateTime ToMariaDbDateTime6(DateTime value)
    {
        // MariaDB DATETIME(6) stores microseconds, while DateTime ticks are 100ns.
        // Align the lease token before saving it so later equality checks match exactly.
        var ticks = value.Ticks - value.Ticks % 10;
        return new DateTime(ticks, DateTimeKind.Utc);
    }

    private static string Truncate(string value, int length) =>
        value.Length <= length ? value : value[..length];

    private sealed record QueueCandidate(
        string EventId,
        string EventType,
        string Payload,
        DateTime OccurredAtUtc,
        uint AttemptCount,
        DateTime? PreviousLockUntilUtc);

    private sealed record QueueMessage(
        string EventId,
        string EventType,
        string Payload,
        DateTime OccurredAtUtc,
        uint AttemptCount,
        DateTime LeaseUntilUtc);
}

public sealed class DatabaseQueueOptions
{
    public int BatchSize { get; set; } = 50;
    public int PollIntervalMilliseconds { get; set; } = 500;
    public int LeaseSeconds { get; set; } = 60;
    public int MaxAttempts { get; set; } = 5;

    public void Validate()
    {
        if (BatchSize is < 1 or > 500 ||
            PollIntervalMilliseconds < 100 ||
            LeaseSeconds < 10 ||
            MaxAttempts < 1)
        {
            throw new InvalidOperationException(
                "Database queue settings are outside supported limits.");
        }
    }
}
