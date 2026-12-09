# ATLAS Messaging Architecture

ATLAS uses RabbitMQ for asynchronous backend integration events. The independent Worker host is the only broker consumer; the API does not connect to RabbitMQ directly.

## Message flow

1. An Application use case executes inside an Application-owned IUnitOfWork.
2. Business persistence and IOutboxWriter.EnqueueAsync participate in the same MariaDB transaction.
3. OutboxPublisherService claims pending rows using short database transactions and FOR UPDATE SKIP LOCKED.
4. The publisher sends persistent JSON messages to the durable atlas.events topic exchange and waits for RabbitMQ publisher confirms.
5. Only after confirmation does the publisher mark the outbox row as published.
6. RabbitMqConsumerService receives messages with manual acknowledgements and bounded prefetch.
7. IntegrationEventDispatcher writes an inbox idempotency record and invokes the event handler in the same MariaDB transaction.
8. The consumer acknowledges the original delivery only after the handler transaction commits.

This is an at-least-once delivery design. A publisher can resend after an uncertain failure, and a consumer can receive a message again after a crash. The inbox primary key prevents the same consumer from applying the same event twice in its database transaction. External side effects require their own idempotency key or outbox.

## RabbitMQ topology

- Durable topic exchange: atlas.events
- Durable worker queue: atlas.events.worker
- Durable retry exchange: atlas.events.retry
- Retry queues with broker-managed TTL: 5, 30 and 120 seconds
- Durable dead-letter exchange: atlas.events.dead
- Durable dead-letter queue: atlas.events.dead-letter

Messages are persistent. The publisher uses confirms. The consumer uses manual acknowledgements. Retry messages are republished and confirmed before the original delivery is acknowledged. Invalid messages are routed to the poison-message dead-letter path; messages that exhaust configured retries go to the failure dead-letter path.

The dead-letter queue is retained for operator inspection and controlled replay. It is not automatically purged.

## Current concrete event

notifications.requested.v1 is the first implemented integration event. Its handler creates a row in notifications. It demonstrates an end-to-end queue consumer and is the reference for future handlers.

## Adding an event

1. Add a versioned event record under ATLAS.Contracts/Messaging.
2. Add a handler implementing IIntegrationEventHandler in the Worker.
3. In the Application use case, wrap database changes in IUnitOfWork.ExecuteInTransactionAsync and call IOutboxWriter.EnqueueAsync before the transaction commits.
4. Add a MariaDB + RabbitMQ integration test for the full path.
5. Keep handler side effects and the inbox insert in the same database transaction.

Do not publish directly from a database command before committing its data transaction. Do not acknowledge a consumed message before its handler transaction commits.

## Local setup

Local ATLAS development does not use Docker. Install and run RabbitMQ as a local Windows service or use an independently managed RabbitMQ server. Configure the Worker with:

- ConnectionStrings__AtlasDatabase
- Messaging__RabbitMq__ConnectionUri

The default local broker URI is amqp://guest:guest@localhost:5672/. The RabbitMQ guest account is restricted to local connections by default. For any shared or production server, create a dedicated broker account and store its connection URI in user secrets or environment variables; never commit production credentials.

Run the Worker separately from the API:

```powershell
cd Backend
dotnet run --project .\src\ATLAS.Worker\ATLAS.Worker.csproj
```

The GitHub Actions messaging-validation job uses temporary MariaDB and RabbitMQ service containers only for automated integration tests. They are not required for local development.
