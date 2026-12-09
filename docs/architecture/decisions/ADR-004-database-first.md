# ADR-004: SQL-First Database-First Development

- Status: Accepted
- Date: 2026-12-08

## Context

ATLAS uses MariaDB and the team wants the database structure to be explicit, easy to inspect in HeidiSQL and easy to change without maintaining two competing schema definitions.

## Decision

- Numbered SQL scripts in Backend/database/migrations are the only source of truth for the schema.
- The schema is applied to MariaDB directly.
- The schema_migrations table records applied script versions.
- EF Core 10 models are generated from the existing database by the checked-in ScaffoldDatabase.ps1 script.
- EF Core migrations, EnsureCreated and EnsureDeleted are not used.

## Consequences

- A database change starts with a new SQL migration.
- Applied migration files are never edited.
- The scaffold script is run after every schema change.
- Generated C# mapping files are reviewed and committed with the SQL migration when application code depends on them.
- CI applies the SQL baseline to MariaDB, checks key schema objects, scaffolds the model and builds the backend.
- Database backups and restore tests remain operational requirements; a successful migration is not a backup.
