-- Keep queue timestamps in UTC regardless of the MariaDB server/session time zone.
-- Apply after 003_upgrade_database_queue.sql. Never edit an applied migration.
USE atlas;

ALTER TABLE outbox_messages
    ALTER COLUMN created_at_utc SET DEFAULT (UTC_TIMESTAMP(6)),
    ALTER COLUMN next_attempt_at_utc SET DEFAULT (UTC_TIMESTAMP(6));

-- Rows never attempted yet may have inherited a local-time default before this migration.
UPDATE outbox_messages
SET next_attempt_at_utc = UTC_TIMESTAMP(6)
WHERE processed_at_utc IS NULL
  AND dead_lettered_at_utc IS NULL
  AND attempt_count = 0;

INSERT INTO schema_migrations (version, description)
VALUES ('004', 'Use UTC timestamps for database queue scheduling');
