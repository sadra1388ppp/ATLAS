# ADR-004: SQL-First Schema with EF Core Runtime Mapping

- Status: Accepted
- Date: 2026-12-20

## Context

ATLAS uses MariaDB. The team needs a schema that remains explicit, easy to inspect in HeidiSQL and easy to change without maintaining two competing schema definitions. Runtime database access should consistently use EF Core rather than handwritten SQL commands.

## Decision

- Numbered SQL scripts in Backend/database/migrations are the only source of truth for the database schema.
- The schema is applied to MariaDB directly.
- The schema_migrations table records applied script versions.
- Runtime EF Core entities and mappings are maintained in ATLAS.Infrastructure/Persistence and are reviewed against the live MariaDB schema.
- ScaffoldDatabase.ps1 generates a disposable reverse-engineering preview under Persistence/ScaffoldPreview. It must not overwrite the runtime DbContext or entity mappings.
- All runtime reads, inserts, updates, deletes, queue operations and health checks use EF Core LINQ, tracked entities or EF Core ExecuteUpdate/ExecuteDelete APIs.
- Runtime ADO.NET command execution and handwritten SQL query strings are prohibited.
- EF Core migrations, EnsureCreated and EnsureDeleted are not used.

## Consequences

- A database change starts with a new numbered SQL migration.
- Applied migration files are never edited.
- The scaffold preview is refreshed after each schema change to review database/model drift.
- Runtime entity and mapping files are updated in the same change when application code depends on a changed column or table.
- CI or local validation applies the SQL baseline to MariaDB, checks key schema objects, refreshes the scaffold preview and builds/tests the backend.
- Database backups and restore tests remain operational requirements; a successful migration is not a backup.
