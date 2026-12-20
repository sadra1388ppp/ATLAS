using ATLAS.Application.Messaging;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Infrastructure.Persistence.Entities;
using ATLAS.Worker.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MySqlConnector;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class MessagingIntegrationTests
{
    [Fact]
    public async Task Database_queue_worker_processes_outbox_event_idempotently()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return;
        }

        var connectionStringBuilder = new MySqlConnectionStringBuilder(connectionString)
        {
            SslMode = MySqlSslMode.None
        };
        connectionString = connectionStringBuilder.ConnectionString;

        var unique = Guid.NewGuid().ToString("N");
        var eventId = Guid.NewGuid();
        var title = $"ATLAS queue test {unique}";
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?>
            {
                ["ConnectionStrings:AtlasDatabase"] = connectionString,
                ["Database:ServerVersion"] = "11.4.0",
                ["Messaging:DatabaseQueue:BatchSize"] = "10",
                ["Messaging:DatabaseQueue:PollIntervalMilliseconds"] = "100",
                ["Messaging:DatabaseQueue:LeaseSeconds"] = "20",
                ["Messaging:DatabaseQueue:MaxAttempts"] = "3"
            }).Build();

        var services = new ServiceCollection();
        services.AddLogging(logging => logging.AddConsole());
        services.AddInfrastructure(configuration);
        services.Configure<DatabaseQueueOptions>(
            configuration.GetSection("Messaging:DatabaseQueue"));
        services.AddSingleton<IIntegrationEventHandler, NotificationRequestedEventHandler>();
        services.AddSingleton<IntegrationEventDispatcher>();
        services.AddSingleton<DatabaseQueueWorkerService>();

        await using var provider = services.BuildServiceProvider();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var token = timeout.Token;
        var worker = provider.GetRequiredService<DatabaseQueueWorkerService>();
        var contextFactory = provider.GetRequiredService<IDbContextFactory<AtlasDbContext>>();
        long userId = 0;
        var started = false;

        try
        {
            using (var scope = provider.CreateScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<AtlasDbContext>();
                var unit = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var outbox = scope.ServiceProvider.GetRequiredService<IOutboxWriter>();

                await unit.ExecuteInTransactionAsync(async cancellationToken =>
                {
                    var user = new User
                    {
                        Username = $"it_{unique}",
                        PasswordHash = "integration-test-only",
                        DisplayName = "Queue Test User",
                        Email = $"it_{unique}@example.test",
                        IsActive = true,
                        CreatedAtUtc = DateTime.UtcNow
                    };

                    db.Users.Add(user);
                    await db.SaveChangesAsync(cancellationToken);
                    userId = user.Id;

                    await outbox.EnqueueAsync(new NotificationRequestedIntegrationEvent(
                        eventId,
                        DateTimeOffset.UtcNow,
                        userId,
                        title,
                        "Created by MariaDB queue integration test.",
                        "integration-test"), cancellationToken);
                }, token);
            }

            await worker.StartAsync(token);
            started = true;

            var completed = false;
            var deadline = DateTime.UtcNow.AddSeconds(25);

            while (!completed && DateTime.UtcNow < deadline)
            {
                await using var db = await contextFactory.CreateDbContextAsync(token);

                var notificationCreated = await db.Notifications
                    .AsNoTracking()
                    .AnyAsync(notification =>
                        notification.UserId == userId &&
                        notification.Title == title,
                        token);

                var inboxRecorded = await db.InboxMessages
                    .AsNoTracking()
                    .AnyAsync(message =>
                        message.ConsumerName == "ATLAS.Worker" &&
                        message.MessageId == eventId.ToString("D"),
                        token);

                var outboxProcessed = await db.OutboxMessages
                    .AsNoTracking()
                    .AnyAsync(message =>
                        message.EventId == eventId.ToString("D") &&
                        message.ProcessedAtUtc != null,
                        token);

                completed = notificationCreated && inboxRecorded && outboxProcessed;

                if (!completed)
                {
                    await Task.Delay(150, token);
                }
            }

            if (!completed)
            {
                await using var diagnosticDb =
                    await contextFactory.CreateDbContextAsync(CancellationToken.None);

                var diagnostic = await diagnosticDb.OutboxMessages
                    .AsNoTracking()
                    .Where(message => message.EventId == eventId.ToString("D"))
                    .Select(message => new
                    {
                        message.AttemptCount,
                        message.LastError,
                        message.ProcessedAtUtc,
                        message.DeadLetteredAtUtc
                    })
                    .SingleOrDefaultAsync(CancellationToken.None);

                var details = diagnostic is null
                    ? "outbox row not found"
                    : $"attempts={diagnostic.AttemptCount}, " +
                      $"lastError={diagnostic.LastError ?? "<none>"}, " +
                      $"processedAt={diagnostic.ProcessedAtUtc?.ToString("O") ?? "<null>"}, " +
                      $"deadLetteredAt={diagnostic.DeadLetteredAtUtc?.ToString("O") ?? "<null>"}";

                Assert.Fail($"Database queue did not process the event. {details}");
            }
        }
        finally
        {
            if (started)
            {
                await worker.StopAsync(CancellationToken.None);
            }

            await using var cleanupDb =
                await contextFactory.CreateDbContextAsync(CancellationToken.None);
            await using var transaction =
                await cleanupDb.Database.BeginTransactionAsync(CancellationToken.None);

            var notifications = await cleanupDb.Notifications
                .Where(notification =>
                    notification.UserId == userId &&
                    notification.Title == title)
                .ToListAsync(CancellationToken.None);

            var inboxMessages = await cleanupDb.InboxMessages
                .Where(message =>
                    message.ConsumerName == "ATLAS.Worker" &&
                    message.MessageId == eventId.ToString("D"))
                .ToListAsync(CancellationToken.None);

            var outboxMessages = await cleanupDb.OutboxMessages
                .Where(message => message.EventId == eventId.ToString("D"))
                .ToListAsync(CancellationToken.None);

            cleanupDb.Notifications.RemoveRange(notifications);
            cleanupDb.InboxMessages.RemoveRange(inboxMessages);
            cleanupDb.OutboxMessages.RemoveRange(outboxMessages);

            if (userId > 0)
            {
                var users = await cleanupDb.Users
                    .Where(user => user.Id == userId)
                    .ToListAsync(CancellationToken.None);
                cleanupDb.Users.RemoveRange(users);
            }

            await cleanupDb.SaveChangesAsync(CancellationToken.None);
            await transaction.CommitAsync(CancellationToken.None);
        }
    }
}
