using System.Text.Json;
using ATLAS.Application.Messaging;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Infrastructure.Persistence.Entities;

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

        if (dbContext.Database.CurrentTransaction is null)
        {
            throw new InvalidOperationException(
                "Outbox messages must be written inside an active application unit-of-work transaction.");
        }

        var now = DateTime.UtcNow;
        var payload = JsonSerializer.Serialize(
            integrationEvent,
            integrationEvent.GetType(),
            JsonOptions);

        dbContext.OutboxMessages.Add(new OutboxMessage
        {
            EventId = integrationEvent.EventId.ToString("D"),
            EventType = integrationEvent.EventType,
            Payload = payload,
            OccurredAtUtc = integrationEvent.OccurredAtUtc.UtcDateTime,
            CreatedAtUtc = now,
            NextAttemptAtUtc = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
