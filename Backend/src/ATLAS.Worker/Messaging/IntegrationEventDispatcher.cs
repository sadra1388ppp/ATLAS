using System.Data.Common;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ATLAS.Worker.Messaging;

public sealed class IntegrationEventDispatcher(
    IDbContextFactory<AtlasDbContext> contextFactory,
    IEnumerable<IIntegrationEventHandler> handlers,
    ILogger<IntegrationEventDispatcher> logger)
{
    private const string ConsumerName = "ATLAS.Worker";

    private readonly IReadOnlyDictionary<string, IIntegrationEventHandler> _handlers =
        handlers.ToDictionary(handler => handler.EventType, StringComparer.Ordinal);

    public async Task DispatchAsync(
        IntegrationEventEnvelope envelope,
        CancellationToken cancellationToken)
    {
        if (envelope.EventId == Guid.Empty ||
            string.IsNullOrWhiteSpace(envelope.EventType) ||
            envelope.SchemaVersion != 1)
        {
            throw new PermanentIntegrationEventException(
                "The integration event envelope is invalid or uses an unsupported schema version.");
        }

        if (!_handlers.TryGetValue(envelope.EventType, out var handler))
        {
            throw new PermanentIntegrationEventException(
                $"No handler is registered for event type '{envelope.EventType}'.");
        }

        await using var dbContext =
            await contextFactory.CreateDbContextAsync(cancellationToken);

        await dbContext.Database.OpenConnectionAsync(cancellationToken);
        var connection = dbContext.Database.GetDbConnection();

        await using var transaction =
            await connection.BeginTransactionAsync(cancellationToken);

        var inserted = await TryRegisterInboxMessageAsync(
            connection,
            transaction,
            envelope.EventId,
            cancellationToken);

        if (!inserted)
        {
            await transaction.CommitAsync(cancellationToken);
            logger.LogDebug(
                "Skipped duplicate integration event {EventId}.",
                envelope.EventId);
            return;
        }

        await handler.HandleAsync(
            envelope.Payload,
            connection,
            transaction,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Processed integration event {EventId} ({EventType}).",
            envelope.EventId,
            envelope.EventType);
    }

    private static async Task<bool> TryRegisterInboxMessageAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid messageId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT IGNORE INTO inbox_messages
                (consumer_name, message_id, processed_at_utc)
            VALUES
                (@consumerName, @messageId, UTC_TIMESTAMP(6));
            """;

        AddParameter(command, "@consumerName", ConsumerName);
        AddParameter(command, "@messageId", messageId.ToString("D"));

        var affectedRows = await command.ExecuteNonQueryAsync(cancellationToken);
        return affectedRows == 1;
    }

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
}
