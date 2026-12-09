namespace ATLAS.Worker.Messaging;

public sealed class PermanentIntegrationEventException(string message)
    : Exception(message)
{
}
