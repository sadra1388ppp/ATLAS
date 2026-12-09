namespace ATLAS.Worker.Messaging;

public sealed class RabbitMqOptions
{
    public string ConnectionUri { get; set; } =
        "amqp://guest:guest@localhost:5672/";

    public string ExchangeName { get; set; } = "atlas.events";
    public string QueueName { get; set; } = "atlas.events.worker";
    public string RetryExchangeName { get; set; } = "atlas.events.retry";
    public string RetryQueuePrefix { get; set; } = "atlas.events.retry";
    public string DeadLetterExchangeName { get; set; } = "atlas.events.dead";
    public string DeadLetterQueueName { get; set; } = "atlas.events.dead-letter";

    public int PrefetchCount { get; set; } = 8;
    public int MaxDeliveryAttempts { get; set; } = 3;
    public int[] RetryDelaysSeconds { get; set; } = [5, 30, 120];

    public int OutboxBatchSize { get; set; } = 50;
    public int OutboxPollIntervalMilliseconds { get; set; } = 1000;
    public int OutboxLeaseSeconds { get; set; } = 60;

    public void Validate()
    {
        if (!System.Uri.TryCreate(ConnectionUri, UriKind.Absolute, out var uri) ||
            (uri.Scheme != "amqp" && uri.Scheme != "amqps"))
        {
            throw new InvalidOperationException(
                "Messaging:RabbitMq:ConnectionUri must be a valid amqp:// or amqps:// URI.");
        }

        if (string.IsNullOrWhiteSpace(ExchangeName) ||
            string.IsNullOrWhiteSpace(QueueName) ||
            string.IsNullOrWhiteSpace(RetryExchangeName) ||
            string.IsNullOrWhiteSpace(DeadLetterExchangeName) ||
            string.IsNullOrWhiteSpace(DeadLetterQueueName))
        {
            throw new InvalidOperationException(
                "RabbitMQ exchange and queue names must not be empty.");
        }

        if (PrefetchCount is < 1 or > ushort.MaxValue)
        {
            throw new InvalidOperationException(
                "RabbitMQ PrefetchCount must be between 1 and 65535.");
        }

        if (MaxDeliveryAttempts < 1 ||
            RetryDelaysSeconds.Length < MaxDeliveryAttempts ||
            RetryDelaysSeconds.Take(MaxDeliveryAttempts).Any(delay => delay < 1))
        {
            throw new InvalidOperationException(
                "RabbitMQ retry delays must contain at least MaxDeliveryAttempts positive values.");
        }

        if (OutboxBatchSize is < 1 or > 500 ||
            OutboxPollIntervalMilliseconds < 100 ||
            OutboxLeaseSeconds < 10)
        {
            throw new InvalidOperationException(
                "Outbox batch size, polling interval, or lease duration is outside its supported range.");
        }
    }
}
