-- Add lifecycle state for the MariaDB-backed queue.
-- Apply after 002_add_messaging_outbox_and_inbox.sql. Never edit applied migrations.
USE atlas;

ALTER TABLE outbox_messages
    ADD COLUMN processed_at_utc DATETIME(6) NULL AFTER published_at_utc,
    ADD COLUMN dead_lettered_at_utc DATETIME(6) NULL AFTER processed_at_utc;

UPDATE outbox_messages
SET processed_at_utc = published_at_utc
WHERE published_at_utc IS NOT NULL;

ALTER TABLE outbox_messages
    ADD KEY ix_outbox_queue_ready (
        processed_at_utc, dead_lettered_at_utc, next_attempt_at_utc,
        locked_until_utc, created_at_utc
    );

INSERT INTO schema_migrations (version, description)
VALUES ('003', 'Use MariaDB as the durable integration event queue');
