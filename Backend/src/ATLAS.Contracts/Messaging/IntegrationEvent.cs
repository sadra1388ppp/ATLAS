namespace ATLAS.Contracts.Messaging;

public abstract record IntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAtUtc);
