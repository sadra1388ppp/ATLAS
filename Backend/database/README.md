# ATLAS Database

ATLAS uses a Database-First workflow with MariaDB as its only database.

- Numbered SQL migrations are the schema source of truth.
- HeidiSQL is the supported local tool for inspecting and applying SQL.
- Runtime EF Core entities and mappings are maintained in the Infrastructure project and reviewed against the live MariaDB schema.
- The scaffold script creates a disposable reverse-engineering preview; it never overwrites the runtime DbContext.
- EF Core migrations, `EnsureCreated()`, and automatic schema changes at API startup are not used.

## Current schema

- Migration 001 creates the organization, user, access-control and operations schema.
- Migration 002 adds the transactional outbox and consumer inbox.
- Migration 003 adds processed and dead-letter lifecycle state for the MariaDB-backed queue.
- The schema contains 17 InnoDB tables using utf8mb4.
- The API readiness endpoint verifies the required migration records and checks runtime tables through EF Core.

The outbox stores integration events in the same transaction as the business change. The independent Worker claims and processes these rows through EF Core using conditional lease updates. The inbox records processed message IDs to make handlers idempotent.

## First local setup

1. Make sure the MariaDB Windows service is running.
2. In HeidiSQL, create the `atlas` database if it does not exist.
3. Apply migrations 001, 002, 003 and 004 once each, in order.
4. Confirm that `schema_migrations` contains versions `001`, `002`, `003` and `004`.
5. Set `ConnectionStrings__AtlasDatabase` in your PowerShell session.
6. From the repository root, run:

```powershell
.\Backend\database\scripts\ScaffoldDatabase.ps1
```

Apply only migration versions that are missing from `schema_migrations`. Never rerun an already-applied migration.

## Changing the schema later

1. Add a new numbered SQL file.
2. Make the migration safe for existing data and define any required backfill.
3. Record its version in `schema_migrations` at the end of the SQL file.
4. Apply the migration to MariaDB.
5. Run the scaffold preview script and review its output against the checked-in EF Core mappings.
6. Update the checked-in entity/mapping files when required, then build and test the backend.

Never edit a migration that has already been applied to a shared database. Add a new migration instead. Do not introduce EF Core migrations as a second source of truth.

## Automated validation

The database CI job verifies the schema, role/permission seed data, EF Core scaffolding, backend build and readiness health check. A separate messaging-validation job tests the complete MariaDB outbox-to-worker-to-inbox path. GitHub-hosted CI may use temporary service containers; no container runtime is required on the local development computer.

## Data and security rules

- Store timestamps in UTC.
- Never store plain-text passwords or real credentials in SQL files or Git.
- Deactivate user accounts instead of deleting users with related history.
- Keep request history and audit logs.
- Keep foreign-key restrictions; do not cascade-delete business history.
- Use a database account with only the permissions the application needs, rather than the MariaDB root account, for normal application use.
- Back up the database before applying a schema migration and verify that backups can be restored.
