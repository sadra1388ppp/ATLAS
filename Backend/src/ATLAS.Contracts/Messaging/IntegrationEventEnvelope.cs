using System.Text.Json;

namespace ATLAS.Contracts.Messaging;

public sealed record IntegrationEventEnvelope(
    Guid EventId,
    string EventType,
    int SchemaVersion,
    DateTimeOffset OccurredAtUtc,
    JsonElement Payload,
    int DeliveryAttempt = 0);
