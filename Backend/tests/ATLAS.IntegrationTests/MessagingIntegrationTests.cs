using System.Collections.Concurrent;
using System.Data.Common;
using ATLAS.Application.Messaging;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Worker.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace ATLAS.IntegrationTests;

public sealed class MessagingIntegrationTests
{
    [Fact]
    public async Task Outbox_event_is_published_consumed_and_handled_transactionally()
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__AtlasDatabase");
        var rabbitMqUri =
            Environment.GetEnvironmentVariable("Messaging__RabbitMq__ConnectionUri");

        // The regular build job has no service containers. The dedicated messaging CI job
        // supplies both real services and executes this end-to-end test.
        if (string.IsNullOrWhiteSpace(connectionString) ||
            string.IsNullOrWhiteSpace(rabbitMqUri))
        {
            return;
        }

        var uniqueId = Guid.NewGuid().ToString("N");
        var eventId = Guid.NewGuid();
        var notificationTitle = $"ATLAS integration test {uniqueId}";

        var configurationValues = new Dictionary<string, string?>
        {
            ["ConnectionStrings:AtlasDatabase"] = connectionString,
            ["Database:ServerVersion"] = "11.4.0",
            ["Messaging:RabbitMq:ConnectionUri"] = rabbitMqUri,
            ["Messaging:RabbitMq:QueueName"] = $"atlas.it.events.{uniqueId}",
            ["Messaging:RabbitMq:RetryQueuePrefix"] = $"atlas.it.retry.{uniqueId}",
            ["Messaging:RabbitMq:DeadLetterQueueName"] = $"atlas.it.dead.{uniqueId}",
            ["Messaging:RabbitMq:PrefetchCount"] = "2",
            ["Messaging:RabbitMq:MaxDeliveryAttempts"] = "3",
            ["Messaging:RabbitMq:RetryDelaysSeconds:0"] = "1",
            ["Messaging:RabbitMq:RetryDelaysSeconds:1"] = "2",
            ["Messaging:RabbitMq:RetryDelaysSeconds:2"] = "3",
            ["Messaging:RabbitMq:OutboxBatchSize"] = "10",
            ["Messaging:RabbitMq:OutboxPollIntervalMilliseconds"] = "150",
            ["Messaging:RabbitMq:OutboxLeaseSeconds"] = "20"
        };

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configurationValues)
            .Build();

        var workerLogs = new ConcurrentQueue<string>();
        var services = new ServiceCollection();
        services.AddLogging(logging =>
        {
            logging.SetMinimumLevel(LogLevel.Debug);
            logging.AddProvider(new RecordingLoggerProvider(workerLogs));
        });
        services.AddInfrastructure(configuration);
        services.Configure<RabbitMqOptions>(
            configuration.GetSection("Messaging:RabbitMq"));

        services.AddSingleton<RabbitMqConnectionProvider>();
        services.AddSingleton<RabbitMqTopology>();
        services.AddSingleton<IRabbitMqPublisher, RabbitMqEventPublisher>();
        services.AddSingleton<IIntegrationEventHandler, NotificationRequestedEventHandler>();
        services.AddSingleton<IntegrationEventDispatcher>();
        services.AddSingleton<OutboxPublisherService>();
        services.AddSingleton<RabbitMqConsumerService>();

        await using var serviceProvider = services.BuildServiceProvider();
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(35));
        var cancellationToken = timeout.Token;

        var consumer = serviceProvider.GetRequiredService<RabbitMqConsumerService>();
        var outboxPublisher = serviceProvider.GetRequiredService<OutboxPublisherService>();
        var contextFactory =
            serviceProvider.GetRequiredService<IDbContextFactory<AtlasDbContext>>();

        long userId = 0;
        var consumerStarted = false;
        var outboxStarted = false;

        try
        {
            await consumer.StartAsync(cancellationToken);
            consumerStarted = true;

            await outboxPublisher.StartAsync(cancellationToken);
            outboxStarted = true;

            using (var scope = serviceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<AtlasDbContext>();
                var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
                var outboxWriter = scope.ServiceProvider.GetRequiredService<IOutboxWriter>();

                await unitOfWork.ExecuteInTransactionAsync(async transactionToken =>
                {
                    var connection = dbContext.Database.GetDbConnection();
                    var activeTransaction = dbContext.Database.CurrentTransaction
                        ?? throw new InvalidOperationException(
                            "The unit of work did not start a database transaction.");
                    var dbTransaction = activeTransaction.GetDbTransaction();

                    await using (var insertUser = connection.CreateCommand())
                    {
                        insertUser.Transaction = dbTransaction;
                        insertUser.CommandText = """
                            INSERT INTO users
                                (username, password_hash, display_name, email, is_active)
                            VALUES
                                (@username, 'integration-test-only', 'Messaging Test User', @email, 1);
                            """;

                        AddParameter(insertUser, "@username", $"it_{uniqueId}");
                        AddParameter(insertUser, "@email", $"it_{uniqueId}@example.test");
                        await insertUser.ExecuteNonQueryAsync(transactionToken);
                    }

                    await using (var identityCommand = connection.CreateCommand())
                    {
                        identityCommand.Transaction = dbTransaction;
                        identityCommand.CommandText = "SELECT LAST_INSERT_ID();";
                        userId = Convert.ToInt64(
                            await identityCommand.ExecuteScalarAsync(transactionToken));
                    }

                    var integrationEvent = new NotificationRequestedIntegrationEvent(
                        eventId,
                        DateTimeOffset.UtcNow,
                        userId,
                        notificationTitle,
                        "Created by the RabbitMQ end-to-end integration test.",
                        "integration-test");

                    await outboxWriter.EnqueueAsync(
                        integrationEvent,
                        transactionToken);
                }, cancellationToken);
            }

            var processed = false;
            var lastDiagnostic = "No verification query has run yet.";
            var deadline = DateTime.UtcNow.AddSeconds(25);

            while (DateTime.UtcNow < deadline && !cancellationToken.IsCancellationRequested)
            {
                await using var verifyContext =
                    await contextFactory.CreateDbContextAsync(cancellationToken);

                await verifyContext.Database.OpenConnectionAsync(cancellationToken);
                await using var verifyCommand =
                    verifyContext.Database.GetDbConnection().CreateCommand();

                verifyCommand.CommandText = """
                    SELECT
                        (SELECT COUNT(*) FROM notifications
                         WHERE user_id = @userId AND title = @title),
                        (SELECT COUNT(*) FROM inbox_messages
                         WHERE consumer_name = 'ATLAS.Worker' AND message_id = @eventId),
                        (SELECT COUNT(*) FROM outbox_messages
                         WHERE event_id = @eventId AND published_at_utc IS NOT NULL),
                        (SELECT attempt_count FROM outbox_messages
                         WHERE event_id = @eventId),
                        (SELECT last_error FROM outbox_messages
                         WHERE event_id = @eventId),
                        (SELECT locked_until_utc FROM outbox_messages
                         WHERE event_id = @eventId),
                        (SELECT next_attempt_at_utc FROM outbox_messages
                         WHERE event_id = @eventId);
                    """;

                AddParameter(verifyCommand, "@userId", userId);
                AddParameter(verifyCommand, "@title", notificationTitle);
                AddParameter(verifyCommand, "@eventId", eventId.ToString("D"));

                await using var reader =
                    await verifyCommand.ExecuteReaderAsync(cancellationToken);

                if (await reader.ReadAsync(cancellationToken))
                {
                    var notificationCount = Convert.ToInt32(reader.GetValue(0));
                    var inboxCount = Convert.ToInt32(reader.GetValue(1));
                    var publishedOutboxCount = Convert.ToInt32(reader.GetValue(2));
                    var outboxAttemptCount = reader.IsDBNull(3)
                        ? -1
                        : Convert.ToInt32(reader.GetValue(3));
                    var outboxLastError = reader.IsDBNull(4)
                        ? "none"
                        : Convert.ToString(reader.GetValue(4)) ?? "unknown";
                    var outboxLockUntil = reader.IsDBNull(5)
                        ? "none"
                        : Convert.ToString(reader.GetValue(5)) ?? "unknown";
                    var outboxNextAttempt = reader.IsDBNull(6)
                        ? "none"
                        : Convert.ToString(reader.GetValue(6)) ?? "unknown";

                    lastDiagnostic =
                        $"Notifications={notificationCount}, Inbox={inboxCount}, PublishedOutbox={publishedOutboxCount}, OutboxAttempts={outboxAttemptCount}, LastOutboxError={outboxLastError}, LockedUntil={outboxLockUntil}, NextAttempt={outboxNextAttempt}";

                    processed =
                        notificationCount == 1 &&
                        inboxCount == 1 &&
                        publishedOutboxCount == 1;
                }

                if (processed)
                {
                    break;
                }

                await Task.Delay(250, cancellationToken);
            }

            Assert.True(
                processed,
                $"The outbox event was not published, consumed and committed to the notification/inbox tables. {lastDiagnostic} WorkerLogs={string.Join(" | ", workerLogs)}");
        }
        finally
        {
            if (outboxStarted)
            {
                await outboxPublisher.StopAsync(CancellationToken.None);
            }

            if (consumerStarted)
            {
                await consumer.StopAsync(CancellationToken.None);
            }

            await using var cleanupContext =
                await contextFactory.CreateDbContextAsync(CancellationToken.None);

            await cleanupContext.Database.OpenConnectionAsync(CancellationToken.None);
            var cleanupConnection = cleanupContext.Database.GetDbConnection();

            await using var cleanupTransaction =
                await cleanupConnection.BeginTransactionAsync(CancellationToken.None);

            await ExecuteCleanupAsync(
                cleanupConnection,
                cleanupTransaction,
                "DELETE FROM notifications WHERE user_id = @userId;",
                ("@userId", userId));

            await ExecuteCleanupAsync(
                cleanupConnection,
                cleanupTransaction,
                "DELETE FROM inbox_messages WHERE message_id = @eventId;",
                ("@eventId", eventId.ToString("D")));

            await ExecuteCleanupAsync(
                cleanupConnection,
                cleanupTransaction,
                "DELETE FROM outbox_messages WHERE event_id = @eventId;",
                ("@eventId", eventId.ToString("D")));

            if (userId > 0)
            {
                await ExecuteCleanupAsync(
                    cleanupConnection,
                    cleanupTransaction,
                    "DELETE FROM users WHERE id = @userId;",
                    ("@userId", userId));
            }

            await cleanupTransaction.CommitAsync(CancellationToken.None);
        }
    }

    private sealed class RecordingLoggerProvider(
        ConcurrentQueue<string> entries) : ILoggerProvider
    {
        public ILogger CreateLogger(string categoryName) =>
            new RecordingLogger(categoryName, entries);

        public void Dispose()
        {
        }

        private sealed class RecordingLogger(
            string categoryName,
            ConcurrentQueue<string> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state)
                where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                var message = formatter(state, exception);
                entries.Enqueue(
                    $"{categoryName} [{logLevel}] {message} {exception}");
            }
        }
    }

    private static async Task ExecuteCleanupAsync(
        DbConnection connection,
        DbTransaction transaction,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;

        foreach (var (name, value) in parameters)
        {
            AddParameter(command, name, value);
        }

        await command.ExecuteNonQueryAsync(CancellationToken.None);
    }

    private static void AddParameter(
        DbCommand command,
        string name,
        object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
