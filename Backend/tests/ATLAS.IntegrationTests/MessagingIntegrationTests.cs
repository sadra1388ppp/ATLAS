using ATLAS.Application.Messaging;
using ATLAS.Contracts.Messaging;
using ATLAS.Infrastructure;
using ATLAS.Infrastructure.Persistence;
using ATLAS.Worker.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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
                    var connection = db.Database.GetDbConnection();
                    var transaction = db.Database.CurrentTransaction!.GetDbTransaction();
                    await using (var insert = connection.CreateCommand())
                    {
                        insert.Transaction = transaction;
                        insert.CommandText = """
                            INSERT INTO users (username, password_hash, display_name, email, is_active)
                            VALUES (@username, 'integration-test-only', 'Queue Test User', @email, 1);
                            """;
                        Add(insert, "@username", $"it_{unique}");
                        Add(insert, "@email", $"it_{unique}@example.test");
                        await insert.ExecuteNonQueryAsync(ct);
                    }
                    await using (var identity = connection.CreateCommand())
                    {
                        identity.Transaction = transaction;
                        identity.CommandText = "SELECT LAST_INSERT_ID();";
                        userId = Convert.ToInt64(await identity.ExecuteScalarAsync(ct));
                    }
                    await outbox.EnqueueAsync(new NotificationRequestedIntegrationEvent(
                        eventId, DateTimeOffset.UtcNow, userId, title,
                        "Created by MariaDB queue integration test.", "integration-test"), ct);
                }, token);
            }

            await worker.StartAsync(token);
            started = true;
            var completed = false;
            var deadline = DateTime.UtcNow.AddSeconds(25);
            while (!completed && DateTime.UtcNow < deadline)
            {
                await using var db = await contextFactory.CreateDbContextAsync(token);
                await db.Database.OpenConnectionAsync(token);
                await using var command = db.Database.GetDbConnection().CreateCommand();
                command.CommandText = """
                    SELECT
                      (SELECT COUNT(*) FROM notifications WHERE user_id = @userId AND title = @title),
                      (SELECT COUNT(*) FROM inbox_messages WHERE consumer_name = 'ATLAS.Worker' AND message_id = @eventId),
                      (SELECT COUNT(*) FROM outbox_messages WHERE event_id = @eventId AND processed_at_utc IS NOT NULL);
                    """;
                Add(command, "@userId", userId);
                Add(command, "@title", title);
                Add(command, "@eventId", eventId.ToString("D"));
                await using var reader = await command.ExecuteReaderAsync(token);
                if (await reader.ReadAsync(token))
                    completed = Convert.ToInt32(reader.GetValue(0)) == 1 &&
                                Convert.ToInt32(reader.GetValue(1)) == 1 &&
                                Convert.ToInt32(reader.GetValue(2)) == 1;
                if (!completed) await Task.Delay(150, token);
            }

            if (!completed)
            {
                await using var diagnosticDb = await contextFactory.CreateDbContextAsync(CancellationToken.None);
                await diagnosticDb.Database.OpenConnectionAsync(CancellationToken.None);
                await using var diagnostic = diagnosticDb.Database.GetDbConnection().CreateCommand();
                diagnostic.CommandText = """
                    SELECT attempt_count, COALESCE(last_error, '<none>'),
                           COALESCE(CAST(processed_at_utc AS CHAR), '<null>'),
                           COALESCE(CAST(dead_lettered_at_utc AS CHAR), '<null>')
                    FROM outbox_messages WHERE event_id = @eventId;
                    """;
                Add(diagnostic, "@eventId", eventId.ToString("D"));
                await using var reader = await diagnostic.ExecuteReaderAsync(CancellationToken.None);
                var details = await reader.ReadAsync(CancellationToken.None)
                    ? $"attempts={reader.GetValue(0)}, lastError={reader.GetValue(1)}, processedAt={reader.GetValue(2)}, deadLetteredAt={reader.GetValue(3)}"
                    : "outbox row not found";
                Assert.Fail($"Database queue did not process the event. {details}");
            }
        }
        finally
        {
            if (started) await worker.StopAsync(CancellationToken.None);
            await using var db = await contextFactory.CreateDbContextAsync(CancellationToken.None);
            await db.Database.OpenConnectionAsync(CancellationToken.None);
            var connection = db.Database.GetDbConnection();
            await using var transaction = await connection.BeginTransactionAsync(CancellationToken.None);
            await Cleanup(connection, transaction, "DELETE FROM notifications WHERE user_id = @userId;", ("@userId", userId));
            await Cleanup(connection, transaction, "DELETE FROM inbox_messages WHERE message_id = @eventId;", ("@eventId", eventId.ToString("D")));
            await Cleanup(connection, transaction, "DELETE FROM outbox_messages WHERE event_id = @eventId;", ("@eventId", eventId.ToString("D")));
            if (userId > 0) await Cleanup(connection, transaction, "DELETE FROM users WHERE id = @userId;", ("@userId", userId));
            await transaction.CommitAsync(CancellationToken.None);
        }
    }

    private static async Task Cleanup(System.Data.Common.DbConnection connection,
        System.Data.Common.DbTransaction transaction, string sql, params (string Name, object Value)[] parameters)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = sql;
        foreach (var (name, value) in parameters) Add(command, name, value);
        await command.ExecuteNonQueryAsync(CancellationToken.None);
    }

    private static void Add(System.Data.Common.DbCommand command, string name, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value;
        command.Parameters.Add(parameter);
    }
}
