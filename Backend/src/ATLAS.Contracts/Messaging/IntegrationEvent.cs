namespace ATLAS.Contracts.Messaging;

public abstract record IntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAtUtc)
{
    public abstract string EventType { get; }

    public virtual int SchemaVersion => 1;
}
