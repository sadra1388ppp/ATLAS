using System.Text.Json;
using ATLAS.Contracts.Messaging;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace ATLAS.Worker.Messaging;

public sealed class RabbitMqEventPublisher(
    RabbitMqConnectionProvider connectionProvider,
    RabbitMqTopology topology,
    ILogger<RabbitMqEventPublisher> logger) : IRabbitMqPublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    private readonly SemaphoreSlim _publishGate = new(1, 1);
    private IChannel? _channel;

    public async Task PublishAsync(
        string exchange,
        string routingKey,
        IntegrationEventEnvelope envelope,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(envelope);

        await _publishGate.WaitAsync(cancellationToken);

        try
        {
            var channel = await GetChannelAsync(cancellationToken);
            var body = JsonSerializer.SerializeToUtf8Bytes(envelope, JsonOptions);

            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                ContentEncoding = "utf-8",
                MessageId = envelope.EventId.ToString("D"),
                Type = envelope.EventType
            };

            await channel.BasicPublishAsync(
                exchange,
                routingKey,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            logger.LogDebug(
                "Published integration event {EventId} ({EventType}) to {Exchange}/{RoutingKey}.",
                envelope.EventId,
                envelope.EventType,
                exchange,
                routingKey);
        }
        finally
        {
            _publishGate.Release();
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        if (_channel is not null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }

        var connection = await connectionProvider.GetConnectionAsync(cancellationToken);
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        _channel = await connection.CreateChannelAsync(
            channelOptions,
            cancellationToken);

        await topology.EnsureDeclaredAsync(_channel, cancellationToken);
        return _channel;
    }

    public async ValueTask DisposeAsync()
    {
        await _publishGate.WaitAsync();

        try
        {
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
                _channel = null;
            }
        }
        finally
        {
            _publishGate.Release();
            _publishGate.Dispose();
        }
    }
}
