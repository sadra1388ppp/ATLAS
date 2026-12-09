-- ATLAS messaging persistence
-- Adds transactional outbox and consumer inbox/idempotency storage.
-- Apply after 001_initial_schema.sql. Never edit an applied migration.

USE atlas;

CREATE TABLE outbox_messages (
    event_id CHAR(36) NOT NULL,
    event_type VARCHAR(160) NOT NULL,
    payload LONGTEXT NOT NULL,
    occurred_at_utc DATETIME(6) NOT NULL,
    created_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    next_attempt_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    locked_until_utc DATETIME(6) NULL,
    published_at_utc DATETIME(6) NULL,
    attempt_count INT UNSIGNED NOT NULL DEFAULT 0,
    last_error VARCHAR(2000) NULL,
    PRIMARY KEY (event_id),
    KEY ix_outbox_pending (
        published_at_utc,
        next_attempt_at_utc,
        locked_until_utc,
        created_at_utc
    )
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

CREATE TABLE inbox_messages (
    consumer_name VARCHAR(120) NOT NULL,
    message_id CHAR(36) NOT NULL,
    processed_at_utc DATETIME(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6),
    PRIMARY KEY (consumer_name, message_id),
    KEY ix_inbox_processed_at (processed_at_utc)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

INSERT INTO schema_migrations (version, description)
VALUES ('002', 'Add transactional messaging outbox and consumer inbox');
