using System.Text.Json;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace ATLAS.Worker.Messaging;

public sealed class IntegrationEventDispatcher(
    IDbContextFactory<AtlasDbContext> contextFactory,
    IEnumerable<IIntegrationEventHandler> handlers,
    ILogger<IntegrationEventDispatcher> logger)
{
    private const string ConsumerName = "ATLAS.Worker";

    private readonly IReadOnlyDictionary<string, IIntegrationEventHandler> _handlers =
        handlers.ToDictionary(handler => handler.EventType, StringComparer.Ordinal);

    public async Task DispatchAsync(
        IntegrationEventEnvelope envelope,
        CancellationToken cancellationToken)
    {
        if (envelope.EventId == Guid.Empty ||
            string.IsNullOrWhiteSpace(envelope.EventType) ||
            envelope.SchemaVersion != 1)
        {
            throw new PermanentIntegrationEventException(
                "The integration event envelope is invalid or uses an unsupported schema version.");
        }

        if (!_handlers.TryGetValue(envelope.EventType, out var handler))
        {
            throw new PermanentIntegrationEventException(
                $"No handler is registered for event type '{envelope.EventType}'.");
        }

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        var messageId = envelope.EventId.ToString("D");
        var alreadyProcessed = await db.InboxMessages.AnyAsync(
            x => x.ConsumerName == ConsumerName && x.MessageId == messageId,
            cancellationToken);

        if (alreadyProcessed)
        {
            await transaction.CommitAsync(cancellationToken);
            logger.LogDebug("Skipped duplicate integration event {EventId}.", envelope.EventId);
            return;
        }

        db.InboxMessages.Add(new InboxMessageEntity
        {
            ConsumerName = ConsumerName,
            MessageId = messageId,
            ProcessedAtUtc = DateTime.UtcNow
        });

        await handler.HandleAsync(envelope.Payload, db, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Processed integration event {EventId} ({EventType}).",
            envelope.EventId,
            envelope.EventType);
    }
}