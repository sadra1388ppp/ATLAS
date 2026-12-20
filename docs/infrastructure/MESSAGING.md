# ATLAS Database Queue and Worker

ATLAS uses MariaDB itself as the durable asynchronous queue. No message broker, cache server, container runtime, or separately installed queue application is required. The API and Worker connect only to MariaDB.

## Message flow

1. An Application use case runs inside an Application-owned IUnitOfWork.
2. Business changes and IOutboxWriter.EnqueueAsync are committed in the same MariaDB transaction.
3. DatabaseQueueWorkerService reads ready outbox rows with EF Core LINQ, then claims each row using a conditional ExecuteUpdateAsync that compares its previously observed lease value and writes a time-limited lease. When multiple Workers race for the same row, only the first successful conditional update claims it.
4. The Worker dispatches each event to its registered handler.
5. The handler inserts an inbox idempotency record and performs its database work in the same transaction.
6. After successful handling, the Worker marks the queue row processed. If it crashes between handling and marking, the inbox key makes redelivery safe.
7. Transient failures are rescheduled with increasing delays. Invalid or exhausted events are retained in a dead-letter state with their last error for inspection.

This is an at-least-once delivery design. The inbox primary key prevents duplicate database effects. External side effects require their own idempotency key or outbox.

## Queue guarantees and limits

- MariaDB InnoDB provides durable storage and transactional row locking.
- Multiple Worker instances can compete safely: the conditional lease update makes a stale candidate update affect zero rows once another Worker has acquired the lease.
- Leases allow another Worker to recover work after a process crash. Completion, retry and dead-letter updates are guarded by the lease value so an expired Worker cannot overwrite a newer claim.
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

Apply SQL migrations in order: 001, 002, 003 and 004. Do not rerun migrations already recorded in schema_migrations. No RabbitMQ, Kafka, Redis, or Docker installation is needed for local ATLAS development.

Run the Worker independently from the API:

```powershell
cd Backend
dotnet run --project .\src\ATLAS.Worker\ATLAS.Worker.csproj
```
