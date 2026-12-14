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
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase");
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        var connectionStringBuilder = new MySqlConnectionStringBuilder(connectionString)
        {
            SslMode = MySqlSslMode.None
        };
        connectionString = connectionStringBuilder.ConnectionString;

        var unique = Guid.NewGuid().ToString("N");
        var eventId = Guid.NewGuid();
        var eventIdText = eventId.ToString("D");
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
        services.Configure<DatabaseQueueOptions>(configuration.GetSection("Messaging:DatabaseQueue"));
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

                await unit.ExecuteInTransactionAsync(async ct =>
                {
                    var user = new UserEntity
                    {
                        Username = $"it_{unique}",
                        PasswordHash = "integration-test-only",
                        DisplayName = "Queue Test User",
                        Email = $"it_{unique}@example.test",
                        IsActive = true,
                        CreatedAtUtc = DateTime.UtcNow,
                        UpdatedAtUtc = DateTime.UtcNow
                    };

                    db.Users.Add(user);
                    await db.SaveChangesAsync(ct);
                    userId = user.Id;

                    await outbox.EnqueueAsync(new NotificationRequestedIntegrationEvent(
                        eventId, DateTimeOffset.UtcNow, userId, title,
                        "Created by EF Core queue integration test.", "integration-test"), ct);
                }, token);
            }

            await worker.StartAsync(token);
            started = true;
            var completed = false;
            var deadline = DateTime.UtcNow.AddSeconds(25);

            while (!completed && DateTime.UtcNow < deadline)
            {
                await using var db = await contextFactory.CreateDbContextAsync(token);
                var notificationCount = await db.Notifications.LongCountAsync(
                    x => x.UserId == userId && x.Title == title, token);
                var inboxCount = await db.InboxMessages.LongCountAsync(
                    x => x.ConsumerName == "ATLAS.Worker" && x.MessageId == eventIdText, token);
                var processedCount = await db.OutboxMessages.LongCountAsync(
                    x => x.EventId == eventIdText && x.ProcessedAtUtc != null, token);

                completed = notificationCount == 1 && inboxCount == 1 && processedCount == 1;
                if (!completed)
                    await Task.Delay(150, token);
            }

            if (!completed)
            {
                await using var diagnosticDb =
                    await contextFactory.CreateDbContextAsync(CancellationToken.None);
                var diagnostic = await diagnosticDb.OutboxMessages
                    .AsNoTracking()
                    .Where(x => x.EventId == eventIdText)
                    .Select(x => new
                    {
                        x.AttemptCount,
                        x.LastError,
                        x.ProcessedAtUtc,
                        x.DeadLetteredAtUtc
                    })
                    .SingleOrDefaultAsync(CancellationToken.None);

                var details = diagnostic is null
                    ? "outbox row not found"
                    : $"attempts={diagnostic.AttemptCount}, lastError={diagnostic.LastError ?? "<none>"}, processedAt={diagnostic.ProcessedAtUtc?.ToString("O") ?? "<null>"}, deadLetteredAt={diagnostic.DeadLetteredAtUtc?.ToString("O") ?? "<null>"}";

                Assert.Fail($"Database queue did not process the event. {details}");
            }
        }
        finally
        {
            if (started)
                await worker.StopAsync(CancellationToken.None);

            await using var db = await contextFactory.CreateDbContextAsync(CancellationToken.None);
            var notifications = await db.Notifications
                .Where(x => x.UserId == userId && x.Title == title)
                .ToListAsync(CancellationToken.None);
            db.Notifications.RemoveRange(notifications);

            var inbox = await db.InboxMessages
                .Where(x => x.MessageId == eventIdText)
                .ToListAsync(CancellationToken.None);
            db.InboxMessages.RemoveRange(inbox);

            var outboxRows = await db.OutboxMessages
                .Where(x => x.EventId == eventIdText)
                .ToListAsync(CancellationToken.None);
            db.OutboxMessages.RemoveRange(outboxRows);

            if (userId > 0)
            {
                var user = await db.Users.SingleOrDefaultAsync(
                    x => x.Id == userId, CancellationToken.None);
                if (user is not null)
                    db.Users.Remove(user);
            }

            await db.SaveChangesAsync(CancellationToken.None);
        }
    }
}
