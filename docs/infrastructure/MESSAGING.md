# ATLAS Database Queue and Worker

ATLAS uses MariaDB itself as the durable asynchronous queue. No message broker, cache server, container runtime, or separately installed queue application is required. The API and Worker connect only to MariaDB.

## Message flow

1. An Application use case runs inside an Application-owned IUnitOfWork.
2. Business changes and IOutboxWriter.EnqueueAsync are committed in the same MariaDB transaction.
3. DatabaseQueueWorkerService claims ready outbox rows using EF Core queries and conditional set-based updates with a time-limited lease.
4. The Worker dispatches each event to its registered handler.
5. The handler inserts an inbox idempotency record and performs its database work in the same EF Core transaction.
6. After successful handling, the Worker marks the queue row processed. If it crashes between handling and marking, the inbox key makes redelivery safe.
7. Transient failures are rescheduled with increasing delays. Invalid or exhausted events are retained in a dead-letter state with their last error for inspection.

This is an at-least-once delivery design. The inbox primary key prevents duplicate database effects. External side effects require their own idempotency key or outbox.

## Queue guarantees and limits

- MariaDB InnoDB provides durable storage and transactional row locking.
- Multiple Worker instances can claim separate rows using conditional EF Core updates and leases.
- Leases allow another Worker to recover work after a process crash.
- Retry count, next retry time, last error, processed time, and dead-letter time remain visible in MariaDB.
- Throughput depends on MariaDB capacity, transaction duration, indexes, and Worker concurrency. This is intentionally a database-backed queue, not a broker replacement for extremely high-volume messaging.

## Current concrete event

notifications.requested.v1 is the first implemented integration event. Its handler creates a row in notifications.

## Adding an event

1. Add a versioned event record under ATLAS.Contracts/Messaging.
2. Add a Worker handler implementing IIntegrationEventHandler.
3. In the Application use case, wrap database changes in IUnitOfWork.ExecuteInTransactionAsync and call IOutboxWriter.EnqueueAsync before commit.
4. Add a MariaDB integration test for the full queue path.
5. Keep handler side effects and inbox insertion in the same MariaDB transaction.

## Database setup

The API applies EF Core migrations at startup and performs the one-time baseline adoption check for databases created by the previous ATLAS migrations. Start the API before the Worker. Configure the shared local database credential through .NET user-secrets; never store the value in source files.

Run the Worker independently:

    cd Backend
    dotnet run --project .\src\ATLAS.Worker\ATLAS.Worker.csproj
