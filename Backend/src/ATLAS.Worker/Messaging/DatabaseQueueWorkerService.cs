using System.Data.Common;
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
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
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
        await db.Database.OpenConnectionAsync(token);
        var connection = db.Database.GetDbConnection();
        await using var transaction = await connection.BeginTransactionAsync(token);
        var messages = new List<QueueMessage>(options.Value.BatchSize);
        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT event_id, event_type, payload, occurred_at_utc, attempt_count
                FROM outbox_messages
                WHERE processed_at_utc IS NULL AND dead_lettered_at_utc IS NULL
                  AND next_attempt_at_utc <= UTC_TIMESTAMP(6)
                  AND (locked_until_utc IS NULL OR locked_until_utc < UTC_TIMESTAMP(6))
                ORDER BY created_at_utc, event_id
                LIMIT @batchSize FOR UPDATE SKIP LOCKED;
                """;
            Add(command, "@batchSize", options.Value.BatchSize);
            await using var reader = await command.ExecuteReaderAsync(token);
            while (await reader.ReadAsync(token))
            {
                var rawId = reader.GetValue(0);
                var id = rawId is Guid guid ? guid : Guid.Parse(Convert.ToString(rawId)!);
                messages.Add(new QueueMessage(id, Convert.ToString(reader.GetValue(1))!,
                    Convert.ToString(reader.GetValue(2))!,
                    new DateTimeOffset(DateTime.SpecifyKind(reader.GetDateTime(3), DateTimeKind.Utc)),
                    Convert.ToInt32(reader.GetValue(4))));
            }
        }
        foreach (var message in messages)
        {
            await using var lockCommand = connection.CreateCommand();
            lockCommand.Transaction = transaction;
            lockCommand.CommandText = """
                UPDATE outbox_messages
                SET locked_until_utc = DATE_ADD(UTC_TIMESTAMP(6), INTERVAL @lease SECOND)
                WHERE event_id = @eventId;
                """;
            Add(lockCommand, "@lease", options.Value.LeaseSeconds);
            Add(lockCommand, "@eventId", message.EventId.ToString("D"));
            await lockCommand.ExecuteNonQueryAsync(token);
        }
        await transaction.CommitAsync(token);
        return messages;
    }

    private async Task ProcessAsync(QueueMessage message, CancellationToken token)
    {
        try
        {
            using var payload = JsonDocument.Parse(message.Payload);
            var envelope = new IntegrationEventEnvelope(message.EventId, message.EventType, 1,
                message.OccurredAtUtc, payload.RootElement.Clone());
            await dispatcher.DispatchAsync(envelope, token);
            await ExecuteAsync("""
                UPDATE outbox_messages
                SET processed_at_utc = UTC_TIMESTAMP(6), locked_until_utc = NULL, last_error = NULL
                WHERE event_id = @eventId AND processed_at_utc IS NULL;
                """, token, ("@eventId", message.EventId.ToString("D")));
            logger.LogInformation("Queue event {EventId} ({EventType}) processed.", message.EventId, message.EventType);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { throw; }
        catch (PermanentIntegrationEventException exception)
        {
            await DeadLetterAsync(message.EventId, exception, token);
            logger.LogError(exception, "Queue event {EventId} moved to dead letter.", message.EventId);
        }
        catch (Exception exception)
        {
            var nextAttempt = message.AttemptCount + 1;
            if (nextAttempt >= options.Value.MaxAttempts)
            {
                await DeadLetterAsync(message.EventId, exception, token);
                logger.LogError(exception, "Queue event {EventId} exhausted retries.", message.EventId);
                return;
            }
            var delay = Math.Min(300, 5 * (1 << Math.Min(nextAttempt, 6)));
            await ExecuteAsync("""
                UPDATE outbox_messages
                SET attempt_count = attempt_count + 1,
                    next_attempt_at_utc = DATE_ADD(UTC_TIMESTAMP(6), INTERVAL @delay SECOND),
                    locked_until_utc = NULL, last_error = @error
                WHERE event_id = @eventId AND processed_at_utc IS NULL;
                """, token, ("@delay", delay), ("@error", Truncate(exception.Message, 1900)),
                ("@eventId", message.EventId.ToString("D")));
            logger.LogWarning(exception, "Queue event {EventId} retry {Attempt} scheduled in {Delay}s.",
                message.EventId, nextAttempt, delay);
        }
    }

    private Task DeadLetterAsync(Guid id, Exception exception, CancellationToken token) =>
        ExecuteAsync("""
            UPDATE outbox_messages
            SET dead_lettered_at_utc = UTC_TIMESTAMP(6), locked_until_utc = NULL, last_error = @error
            WHERE event_id = @eventId AND processed_at_utc IS NULL;
            """, token, ("@error", Truncate(exception.Message, 1900)), ("@eventId", id.ToString("D")));

    private async Task ExecuteAsync(string sql, CancellationToken token, params (string Name, object Value)[] parameters)
    {
        await using var db = await contextFactory.CreateDbContextAsync(token);
        await db.Database.OpenConnectionAsync(token);
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters) Add(command, name, value);
        await command.ExecuteNonQueryAsync(token);
    }

    private static string Truncate(string value, int length) => value.Length <= length ? value : value[..length];
    private static void Add(DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
    private sealed record QueueMessage(Guid EventId, string EventType, string Payload,
        DateTimeOffset OccurredAtUtc, int AttemptCount);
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
