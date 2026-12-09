using System.Text.Json;
using ATLAS.Contracts.Messaging;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ATLAS.Worker.Messaging;

public sealed class RabbitMqConsumerService(
    RabbitMqConnectionProvider connectionProvider,
    RabbitMqTopology topology,
    IRabbitMqPublisher publisher,
    IntegrationEventDispatcher dispatcher,
    IOptions<RabbitMqOptions> options,
    ILogger<RabbitMqConsumerService> logger) : BackgroundService
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("ATLAS RabbitMQ consumer starting.");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var connection =
                    await connectionProvider.GetConnectionAsync(stoppingToken);

                await using var channel = await connection.CreateChannelAsync(
                    cancellationToken: stoppingToken);

                await topology.EnsureDeclaredAsync(channel, stoppingToken);

                await channel.BasicQosAsync(
                    prefetchSize: 0,
                    prefetchCount: checked((ushort)options.Value.PrefetchCount),
                    global: false,
                    cancellationToken: stoppingToken);

                var consumer = new AsyncEventingBasicConsumer(channel);
                consumer.ReceivedAsync += async (_, delivery) =>
                    await HandleDeliveryAsync(channel, delivery, stoppingToken);

                await channel.BasicConsumeAsync(
                    options.Value.QueueName,
                    autoAck: false,
                    consumer);

                logger.LogInformation(
                    "Consuming RabbitMQ queue {QueueName}.",
                    options.Value.QueueName);

                // Automatic connection and topology recovery maintain this long-lived subscription.
                await Task.Delay(Timeout.InfiniteTimeSpan, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "RabbitMQ consumer could not start or keep its subscription. Retrying in five seconds.");

                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
            }
        }

        logger.LogInformation("ATLAS RabbitMQ consumer stopped.");
    }

    private async Task HandleDeliveryAsync(
        IChannel channel,
        BasicDeliverEventArgs delivery,
        CancellationToken cancellationToken)
    {
        // RabbitMQ.Client 7.x owns delivery memory after the callback returns.
        var body = delivery.Body.ToArray();

        IntegrationEventEnvelope? envelope;

        try
        {
            envelope = JsonSerializer.Deserialize<IntegrationEventEnvelope>(
                body,
                JsonOptions);

            if (envelope is null)
            {
                throw new JsonException("The event envelope is empty.");
            }
        }
        catch (Exception exception) when (
            exception is JsonException or NotSupportedException)
        {
            logger.LogError(
                exception,
                "A malformed message was rejected and routed to the poison-message queue.");

            await channel.BasicNackAsync(
                delivery.DeliveryTag,
                multiple: false,
                requeue: false,
                cancellationToken: cancellationToken);

            return;
        }

        try
        {
            await dispatcher.DispatchAsync(envelope, cancellationToken);

            await channel.BasicAckAsync(
                delivery.DeliveryTag,
                multiple: false,
                cancellationToken: cancellationToken);
        }
        catch (PermanentIntegrationEventException exception)
        {
            logger.LogError(
                exception,
                "Integration event {EventId} cannot be processed and will be dead-lettered.",
                envelope.EventId);

            await PublishAndAcknowledgeAsync(
                channel,
                delivery.DeliveryTag,
                options.Value.DeadLetterExchangeName,
                "events.failed",
                envelope,
                cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var nextAttempt = envelope.DeliveryAttempt + 1;

            if (nextAttempt <= options.Value.MaxDeliveryAttempts)
            {
                var delaySeconds = options.Value.RetryDelaysSeconds[nextAttempt - 1];
                var retryEnvelope = envelope with { DeliveryAttempt = nextAttempt };

                logger.LogWarning(
                    exception,
                    "Processing event {EventId} failed. Retry {Attempt} will run after {DelaySeconds} seconds.",
                    envelope.EventId,
                    nextAttempt,
                    delaySeconds);

                await PublishAndAcknowledgeAsync(
                    channel,
                    delivery.DeliveryTag,
                    options.Value.RetryExchangeName,
                    $"{delaySeconds}s",
                    retryEnvelope,
                    cancellationToken);

                return;
            }

            logger.LogError(
                exception,
                "Integration event {EventId} exhausted its retry attempts and will be dead-lettered.",
                envelope.EventId);

            await PublishAndAcknowledgeAsync(
                channel,
                delivery.DeliveryTag,
                options.Value.DeadLetterExchangeName,
                "events.failed",
                envelope,
                cancellationToken);
        }
    }

    private async Task PublishAndAcknowledgeAsync(
        IChannel consumerChannel,
        ulong deliveryTag,
        string exchange,
        string routingKey,
        IntegrationEventEnvelope envelope,
        CancellationToken cancellationToken)
    {
        try
        {
            // Publisher confirms complete before the original delivery is acknowledged.
            await publisher.PublishAsync(
                exchange,
                routingKey,
                envelope,
                cancellationToken);

            await consumerChannel.BasicAckAsync(
                deliveryTag,
                multiple: false,
                cancellationToken: cancellationToken);
        }
        catch (Exception publishException) when (
            publishException is not OperationCanceledException ||
            !cancellationToken.IsCancellationRequested)
        {
            logger.LogError(
                publishException,
                "Could not route event {EventId} to {Exchange}/{RoutingKey}. The original delivery will be requeued.",
                envelope.EventId,
                exchange,
                routingKey);

            try
            {
                await consumerChannel.BasicNackAsync(
                    deliveryTag,
                    multiple: false,
                    requeue: true,
                    cancellationToken: cancellationToken);
            }
            catch (Exception acknowledgementException)
            {
                logger.LogWarning(
                    acknowledgementException,
                    "The delivery could not be negatively acknowledged. RabbitMQ will redeliver it when the channel recovers.");
            }
        }
    }
}
