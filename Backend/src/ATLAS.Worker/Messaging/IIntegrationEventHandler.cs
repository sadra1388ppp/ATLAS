using System.Text.Json;
using ATLAS.Infrastructure.Persistence;

namespace ATLAS.Worker.Messaging;

public interface IIntegrationEventHandler
{
    string EventType { get; }

    Task HandleAsync(
        JsonElement payload,
        AtlasDbContext dbContext,
        CancellationToken cancellationToken);
}
