# ATLAS Database

ATLAS uses a Database-First workflow with MariaDB as its only database.

- Numbered SQL migrations are the schema source of truth.
- HeidiSQL is the supported local tool for inspecting and applying SQL.
- EF Core entities and the DbContext are scaffolded from the live MariaDB schema.
- EF Core migrations, `EnsureCreated()`, and automatic schema changes at API startup are not used.

## Current schema

- Migration 001 creates the organization, user, access-control and operations schema.
- Migration 002 adds the transactional messaging outbox and consumer inbox.
- The full schema contains 17 InnoDB tables using utf8mb4.
- The API readiness endpoint verifies all required tables, both migration records and storage settings.

The outbox stores integration events in the same transaction as the business change. The Worker publishes them to RabbitMQ after commit. The inbox records successfully processed message IDs to make consumers idempotent.

## First local setup

1. Make sure the MariaDB Windows service is running.
2. In HeidiSQL, create the `atlas` database if it does not exist.
3. Select `atlas` and run `migrations/001_initial_schema.sql` once.
4. Run `migrations/002_add_messaging_outbox_and_inbox.sql` once.
5. Confirm that `schema_migrations` contains versions `001` and `002`.
6. Set `ConnectionStrings__AtlasDatabase` in your PowerShell session.
7. From the repository root, run:

```powershell
.\Backend\database\scripts\ScaffoldDatabase.ps1
```

Do not rerun an already-applied migration. If your local database already has migration 001, only apply migration 002 before scaffolding.

## Changing the schema later

1. Add a new numbered SQL file (for example, `003_add_a_required_column.sql`).
2. Make the migration safe for existing data and define any required backfill.
3. Record its version in `schema_migrations` at the end of the SQL file.
4. Apply the migration to MariaDB.
5. Run the scaffold script again.
6. Review the generated model and run the complete CI checks.

Never edit a migration that has already been applied to a shared database. Add a new migration instead. Do not introduce EF Core migrations as a second source of truth.

## Automated validation

The database CI job verifies the schema, role/permission seed data, EF Core scaffolding, backend build and readiness health check. A separate messaging-validation job runs the outbox-to-RabbitMQ-to-inbox path against temporary MariaDB and RabbitMQ services.

The CI service containers are only for automated testing. Local development continues to use the installed MariaDB Windows service, HeidiSQL and a locally installed or independently managed RabbitMQ server. Docker is not part of the local setup.

## Data and security rules

- Store timestamps in UTC.
- Never store plain-text passwords or real credentials in SQL files or Git.
- Deactivate user accounts instead of deleting users with related history.
- Keep request history and audit logs.
- Keep foreign-key restrictions; do not cascade-delete business history.
- Use a database account with only the permissions the application needs, rather than the MariaDB root account, for normal application use.
- Back up the database before applying a schema migration and verify that backups can be restored.
