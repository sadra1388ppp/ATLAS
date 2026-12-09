using System.Data.Common;
using System.Text.Json;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ATLAS.Worker.Messaging;

public sealed class OutboxPublisherService(
    IDbContextFactory<AtlasDbContext> contextFactory,
    IRabbitMqPublisher publisher,
    IOptions<RabbitMqOptions> options,
    ILogger<OutboxPublisherService> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ATLAS transactional outbox publisher started.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var messages = await ClaimBatchAsync(stoppingToken);

                if (messages.Count == 0)
                {
                    await Task.Delay(
                        options.Value.OutboxPollIntervalMilliseconds,
                        stoppingToken);
                    continue;
                }

                foreach (var message in messages)
                {
                    stoppingToken.ThrowIfCancellationRequested();

                    try
                    {
                        using var payloadDocument = JsonDocument.Parse(message.Payload);
                        var envelope = new IntegrationEventEnvelope(
                            message.EventId,
                            message.EventType,
                            1,
                            message.OccurredAtUtc,
                            payloadDocument.RootElement.Clone());

                        await publisher.PublishAsync(
                            options.Value.ExchangeName,
                            $"events.{message.EventType}",
                            envelope,
                            stoppingToken);

                        await MarkPublishedAsync(message.EventId, stoppingToken);
                    }
                    catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                    {
                        throw;
                    }
                    catch (Exception exception)
                    {
                        logger.LogError(
                            exception,
                            "Could not publish outbox event {EventId}. It will be retried.",
                            message.EventId);

                        await RescheduleAsync(message.EventId, exception, stoppingToken);
                    }
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(exception, "Outbox polling failed. The publisher will retry.");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        logger.LogInformation("ATLAS transactional outbox publisher stopped.");
    }

    private async Task<IReadOnlyList<OutboxRecord>> ClaimBatchAsync(
        CancellationToken cancellationToken)
    {
        await using var dbContext =
            await contextFactory.CreateDbContextAsync(cancellationToken);

        await dbContext.Database.OpenConnectionAsync(cancellationToken);
        var connection = dbContext.Database.GetDbConnection();

        await using var transaction =
            await connection.BeginTransactionAsync(cancellationToken);

        var messages = new List<OutboxRecord>(options.Value.OutboxBatchSize);

        await using (var command = connection.CreateCommand())
        {
            command.Transaction = transaction;
            command.CommandText = """
                SELECT event_id, event_type, payload, occurred_at_utc
                FROM outbox_messages
                WHERE published_at_utc IS NULL
                  AND next_attempt_at_utc <= UTC_TIMESTAMP(6)
                  AND (locked_until_utc IS NULL OR locked_until_utc < UTC_TIMESTAMP(6))
                ORDER BY created_at_utc, event_id
                LIMIT @batchSize
                FOR UPDATE SKIP LOCKED;
                """;

            AddParameter(command, "@batchSize", options.Value.OutboxBatchSize);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);

            while (await reader.ReadAsync(cancellationToken))
            {
                var rawEventId = reader.GetValue(0);
                var eventId = rawEventId is Guid guid
                    ? guid
                    : Guid.Parse(Convert.ToString(rawEventId)
                        ?? throw new InvalidOperationException(
                            "The outbox event ID is null."));
                var eventType = Convert.ToString(
                    reader.GetValue(1),
                    System.Globalization.CultureInfo.InvariantCulture)
                    ?? throw new InvalidOperationException("The outbox event type is null.");
                var payload = Convert.ToString(
                    reader.GetValue(2),
                    System.Globalization.CultureInfo.InvariantCulture)
                    ?? throw new InvalidOperationException("The outbox payload is null.");
                var occurredAt = DateTime.SpecifyKind(
                    reader.GetDateTime(3),
                    DateTimeKind.Utc);

                messages.Add(new OutboxRecord(
                    eventId,
                    eventType,
                    payload,
                    new DateTimeOffset(occurredAt)));
            }
        }

        foreach (var message in messages)
        {
            await using var lockCommand = connection.CreateCommand();
            lockCommand.Transaction = transaction;
            lockCommand.CommandText = """
                UPDATE outbox_messages
                SET locked_until_utc = DATE_ADD(
                    UTC_TIMESTAMP(6),
                    INTERVAL @leaseSeconds SECOND)
                WHERE event_id = @eventId
                  AND published_at_utc IS NULL;
                """;

            AddParameter(lockCommand, "@leaseSeconds", options.Value.OutboxLeaseSeconds);
            AddParameter(lockCommand, "@eventId", message.EventId.ToString("D"));
            await lockCommand.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return messages;
    }

    private async Task MarkPublishedAsync(
        Guid eventId,
        CancellationToken cancellationToken)
    {
        await using var dbContext =
            await contextFactory.CreateDbContextAsync(cancellationToken);

        await dbContext.Database.OpenConnectionAsync(cancellationToken);
        var connection = dbContext.Database.GetDbConnection();

        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE outbox_messages
            SET published_at_utc = UTC_TIMESTAMP(6),
                locked_until_utc = NULL,
                last_error = NULL
            WHERE event_id = @eventId
              AND published_at_utc IS NULL;
            """;

        AddParameter(command, "@eventId", eventId.ToString("D"));
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task RescheduleAsync(
        Guid eventId,
        Exception exception,
        CancellationToken cancellationToken)
    {
        await using var dbContext =
            await contextFactory.CreateDbContextAsync(cancellationToken);

        await dbContext.Database.OpenConnectionAsync(cancellationToken);
        var connection = dbContext.Database.GetDbConnection();

        var currentAttempt = await GetAttemptCountAsync(
            connection,
            eventId,
            cancellationToken);

        var delaySeconds = Math.Min(300, 5 * (1 << Math.Min(6, currentAttempt)));

        await using var command = connection.CreateCommand();
        command.CommandText = """
            UPDATE outbox_messages
            SET attempt_count = attempt_count + 1,
                next_attempt_at_utc = DATE_ADD(
                    UTC_TIMESTAMP(6),
                    INTERVAL @delaySeconds SECOND),
                locked_until_utc = NULL,
                last_error = @lastError
            WHERE event_id = @eventId
              AND published_at_utc IS NULL;
            """;

        AddParameter(command, "@delaySeconds", delaySeconds);
        AddParameter(command, "@lastError", Truncate(exception.Message, 1900));
        AddParameter(command, "@eventId", eventId.ToString("D"));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<int> GetAttemptCountAsync(
        DbConnection connection,
        Guid eventId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT attempt_count
            FROM outbox_messages
            WHERE event_id = @eventId;
            """;

        AddParameter(command, "@eventId", eventId.ToString("D"));
        var result = await command.ExecuteScalarAsync(cancellationToken);
        return result is null or DBNull ? 0 : Convert.ToInt32(result);
    }

    private static string Truncate(string value, int maxLength) =>
        value.Length <= maxLength ? value : value[..maxLength];

    private static void AddParameter(
        DbCommand command,
        string name,
        object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }

    private sealed record OutboxRecord(
        Guid EventId,
        string EventType,
        string Payload,
        DateTimeOffset OccurredAtUtc);
}
