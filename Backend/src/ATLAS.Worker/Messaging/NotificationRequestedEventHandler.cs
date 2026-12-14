using System.Text.Json;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Infrastructure.Persistence.Entities;

namespace ATLAS.Worker.Messaging;

public sealed class NotificationRequestedEventHandler : IIntegrationEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public string EventType => NotificationRequestedIntegrationEvent.ContractType;

    public Task HandleAsync(
        JsonElement payload,
        AtlasDbContext dbContext,
        CancellationToken cancellationToken)
    {
        NotificationRequestedIntegrationEvent notification;

        try
        {
            notification = payload.Deserialize<NotificationRequestedIntegrationEvent>(JsonOptions)
                ?? throw new JsonException("The notification event payload is empty.");
        }
        catch (JsonException exception)
        {
            throw new PermanentIntegrationEventException(
                $"The notification event payload is invalid: {exception.Message}");
        }

        if (notification.UserId <= 0 ||
            string.IsNullOrWhiteSpace(notification.Title) ||
            notification.Title.Length > 200 ||
            (notification.Message?.Length ?? 0) > 1000 ||
            string.IsNullOrWhiteSpace(notification.NotificationType) ||
            notification.NotificationType.Length > 40)
        {
            throw new PermanentIntegrationEventException(
                "The notification event contains invalid field values.");
        }

        dbContext.Notifications.Add(new NotificationEntity
        {
            UserId = notification.UserId,
            Title = notification.Title.Trim(),
            Message = notification.Message,
            NotificationType = notification.NotificationType.Trim(),
            IsRead = false,
            CreatedAtUtc = DateTime.UtcNow
        });

        return Task.CompletedTask;
    }
}