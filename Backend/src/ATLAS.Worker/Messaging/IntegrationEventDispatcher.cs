using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Infrastructure.Persistence.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using MySqlConnector;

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

        await using var dbContext =
            await contextFactory.CreateDbContextAsync(cancellationToken);
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        dbContext.InboxMessages.Add(new InboxMessage
        {
            ConsumerName = ConsumerName,
            MessageId = envelope.EventId.ToString("D"),
            ProcessedAtUtc = DateTime.UtcNow
        });

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicateKeyViolation(exception))
        {
            await transaction.RollbackAsync(cancellationToken);
            dbContext.ChangeTracker.Clear();

            logger.LogDebug(
                "Skipped duplicate integration event {EventId}.",
                envelope.EventId);
            return;
        }

        await handler.HandleAsync(
            envelope.Payload,
            dbContext,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        logger.LogInformation(
            "Processed integration event {EventId} ({EventType}).",
            envelope.EventId,
            envelope.EventType);
    }

    private static bool IsDuplicateKeyViolation(DbUpdateException exception)
    {
        for (var inner = exception.InnerException; inner is not null; inner = inner.InnerException)
        {
            if (inner is MySqlException { Number: 1062 })
            {
                return true;
            }
        }

        return false;
    }
}
