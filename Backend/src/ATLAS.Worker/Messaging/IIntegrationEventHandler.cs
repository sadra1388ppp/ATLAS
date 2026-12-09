using System.Data.Common;
using System.Text.Json;

namespace ATLAS.Worker.Messaging;

public interface IIntegrationEventHandler
{
    string EventType { get; }

    Task HandleAsync(
        JsonElement payload,
        DbConnection connection,
        DbTransaction transaction,
        CancellationToken cancellationToken);
}
