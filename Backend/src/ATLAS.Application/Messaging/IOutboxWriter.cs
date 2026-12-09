using ATLAS.Contracts.Messaging;

namespace ATLAS.Application.Messaging;

public interface IOutboxWriter
{
    Task EnqueueAsync(
        IntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default);
}
