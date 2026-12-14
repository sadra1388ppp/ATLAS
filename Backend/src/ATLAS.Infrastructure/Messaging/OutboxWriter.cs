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

    public Task EnqueueAsync(
        IntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(integrationEvent);

        if (integrationEvent.EventId == Guid.Empty)
            throw new ArgumentException("An integration event must have a non-empty event ID.", nameof(integrationEvent));

        if (string.IsNullOrWhiteSpace(integrationEvent.EventType))
            throw new ArgumentException("An integration event must define an event type.", nameof(integrationEvent));

        if (dbContext.Database.CurrentTransaction is null)
            throw new InvalidOperationException(
                "Outbox messages must be written inside an active application unit-of-work transaction.");

        var payload = JsonSerializer.Serialize(
            integrationEvent,
            integrationEvent.GetType(),
            JsonOptions);

        dbContext.OutboxMessages.Add(new OutboxMessageEntity
        {
            EventId = integrationEvent.EventId.ToString("D"),
            EventType = integrationEvent.EventType,
            Payload = payload,
            OccurredAtUtc = integrationEvent.OccurredAtUtc.UtcDateTime,
            CreatedAtUtc = DateTime.UtcNow,
            NextAttemptAtUtc = DateTime.UtcNow,
            AttemptCount = 0
        });

        return Task.CompletedTask;
    }
}