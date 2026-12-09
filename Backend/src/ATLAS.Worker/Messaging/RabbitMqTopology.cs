using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace ATLAS.Worker.Messaging;

public sealed class RabbitMqTopology(IOptions<RabbitMqOptions> options)
{
    public async Task EnsureDeclaredAsync(
        IChannel channel,
        CancellationToken cancellationToken = default)
    {
        var settings = options.Value;

        await channel.ExchangeDeclareAsync(
            settings.ExchangeName,
            ExchangeType.Topic,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            settings.RetryExchangeName,
            ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.ExchangeDeclareAsync(
            settings.DeadLetterExchangeName,
            ExchangeType.Direct,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var mainQueueArguments = new Dictionary<string, object?>
        {
            ["x-dead-letter-exchange"] = settings.DeadLetterExchangeName,
            ["x-dead-letter-routing-key"] = "events.poison"
        };

        await channel.QueueDeclareAsync(
            settings.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: mainQueueArguments,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            settings.QueueName,
            settings.ExchangeName,
            "events.#",
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.QueueDeclareAsync(
            settings.DeadLetterQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            settings.DeadLetterQueueName,
            settings.DeadLetterExchangeName,
            "events.failed",
            arguments: null,
            cancellationToken: cancellationToken);

        await channel.QueueBindAsync(
            settings.DeadLetterQueueName,
            settings.DeadLetterExchangeName,
            "events.poison",
            arguments: null,
            cancellationToken: cancellationToken);

        foreach (var delaySeconds in settings.RetryDelaysSeconds.Take(settings.MaxDeliveryAttempts))
        {
            var routingKey = $"{delaySeconds}s";
            var retryQueueName = $"{settings.RetryQueuePrefix}.{routingKey}";

            var retryArguments = new Dictionary<string, object?>
            {
                ["x-message-ttl"] = checked(delaySeconds * 1000),
                ["x-dead-letter-exchange"] = settings.ExchangeName,
                ["x-dead-letter-routing-key"] = "events.retry"
            };

            await channel.QueueDeclareAsync(
                retryQueueName,
                durable: true,
                exclusive: false,
                autoDelete: false,
                arguments: retryArguments,
                cancellationToken: cancellationToken);

            await channel.QueueBindAsync(
                retryQueueName,
                settings.RetryExchangeName,
                routingKey,
                arguments: null,
                cancellationToken: cancellationToken);
        }
    }
}
