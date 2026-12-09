namespace ATLAS.Contracts.Messaging;

public sealed record NotificationRequestedIntegrationEvent(
    Guid EventId,
    DateTimeOffset OccurredAtUtc,
    long UserId,
    string Title,
    string? Message,
    string NotificationType)
    : IntegrationEvent(EventId, OccurredAtUtc)
{
    public const string ContractType = "notifications.requested.v1";

    public override string EventType => ContractType;
}
