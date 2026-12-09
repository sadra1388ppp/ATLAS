using System.Text.Json;
using ATLAS.Application.Messaging;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace ATLAS.Infrastructure.Messaging;

public sealed class OutboxWriter(AtlasDbContext dbContext) : IOutboxWriter
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public async Task EnqueueAsync(
        IntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        if (integrationEvent.EventId == Guid.Empty)
        {
            throw new ArgumentException(
                "An integration event must have a non-empty event ID.",
                nameof(integrationEvent));
        }

        if (string.IsNullOrWhiteSpace(integrationEvent.EventType))
        {
            throw new ArgumentException(
                "An integration event must define an event type.",
                nameof(integrationEvent));
        }

        var currentTransaction = dbContext.Database.CurrentTransaction
            ?? throw new InvalidOperationException(
                "Outbox messages must be written inside an active application unit-of-work transaction.");

        var connection = dbContext.Database.GetDbConnection();
        var transaction = currentTransaction.GetDbTransaction();

        var payload = JsonSerializer.Serialize(
            integrationEvent,
            integrationEvent.GetType(),
            JsonOptions);

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO outbox_messages
                (event_id, event_type, payload, occurred_at_utc, next_attempt_at_utc)
            VALUES
                (@eventId, @eventType, @payload, @occurredAtUtc, UTC_TIMESTAMP(6));
            """;

        AddParameter(command, "@eventId", integrationEvent.EventId.ToString("D"));
        AddParameter(command, "@eventType", integrationEvent.EventType);
        AddParameter(command, "@payload", payload);
        AddParameter(
            command,
            "@occurredAtUtc",
            integrationEvent.OccurredAtUtc.UtcDateTime);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddParameter(
        System.Data.Common.DbCommand command,
        string name,
        object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
