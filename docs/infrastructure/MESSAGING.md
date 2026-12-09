# Messaging Infrastructure

RabbitMQ is an approved architecture component but is intentionally not wired into the first foundation increment.

Before adding queues or consumers, define message ownership, versioning, retry, dead-letter, idempotency and outbox policies. The Worker host is already separate and ready to host those consumers in the messaging phase.

Kafka remains deferred.
