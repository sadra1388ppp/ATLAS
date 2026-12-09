using System.Data.Common;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ATLAS.Contracts.Messaging;

namespace ATLAS.Worker.Messaging;

public sealed class NotificationRequestedEventHandler : IIntegrationEventHandler
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    public string EventType => NotificationRequestedIntegrationEvent.ContractType;

    public async Task HandleAsync(
        JsonElement payload,
        DbConnection connection,
        DbTransaction transaction,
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

        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO notifications
                (user_id, title, message, notification_type, is_read, created_at_utc)
            VALUES
                (@userId, @title, @message, @notificationType, 0, UTC_TIMESTAMP(6));
            """;

        AddParameter(command, "@userId", notification.UserId);
        AddParameter(command, "@title", notification.Title.Trim());
        AddParameter(command, "@message", (object?)notification.Message ?? DBNull.Value);
        AddParameter(command, "@notificationType", notification.NotificationType.Trim());

        await command.ExecuteNonQueryAsync(cancellationToken);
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
