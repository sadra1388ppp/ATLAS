using ATLAS.Contracts.Messaging;

namespace ATLAS.Worker.Messaging;

public interface IRabbitMqPublisher
{
    Task PublishAsync(
        string exchange,
        string routingKey,
        IntegrationEventEnvelope envelope,
        CancellationToken cancellationToken = default);
}
