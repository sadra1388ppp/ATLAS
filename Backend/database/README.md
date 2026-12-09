# ATLAS Database

ATLAS uses a Database-First workflow with MariaDB as its only database.

- Numbered SQL migrations are the schema source of truth.
- HeidiSQL is the supported local tool for inspecting and applying SQL.
- EF Core entities and the DbContext are scaffolded from the live MariaDB schema.
- EF Core migrations, `EnsureCreated()`, and automatic schema changes at API startup are not used.

## Baseline status

Migration `001_initial_schema.sql` defines the initial ATLAS database baseline:

- 15 InnoDB tables using utf8mb4.
- Foreign keys for the organization, employee, access-control and operations relationships.
- Unique constraints and indexes for common lookups.
- Three built-in roles and 14 permissions with explicit role-permission mappings.
- A `schema_migrations` record identifying the applied baseline.

The API readiness endpoint (`/health/ready`) checks more than network connectivity: it verifies that all 15 required baseline tables exist, use InnoDB/utf8mb4, and that migration `001` is recorded. An incomplete or unreachable database makes readiness unhealthy.

## First local setup

1. Make sure the MariaDB Windows service is running.
2. In HeidiSQL, create the `atlas` database if it does not exist.
3. Select `atlas` and run `migrations/001_initial_schema.sql` once.
4. Confirm that `schema_migrations` contains version `001`.
5. Set `ConnectionStrings__AtlasDatabase` in your PowerShell session.
6. From the repository root, run:

```powershell
.\Backend\database\scripts\ScaffoldDatabase.ps1
```

This generates the EF Core context and entity classes from the current database schema. Do not run migration 001 again after it has been applied.

## Changing the schema later

A schema change is made only when a real application requirement needs it.

1. Add a new numbered SQL file (for example, `002_add_a_required_column.sql`).
2. Make the migration safe for the existing data and define any required backfill.
3. Record its version in `schema_migrations` at the end of the SQL file.
4. Apply the migration to MariaDB.
5. Run the scaffold script again.
6. Review the generated model and run the complete CI checks.

Never edit a migration that has already been applied to a shared database. Add a new migration instead. Do not introduce EF Core migrations as a second source of truth.

## Automated validation

The GitHub Actions database job creates a temporary MariaDB instance and verifies:

- the table, foreign-key and seed-data counts;
- InnoDB and utf8mb4 storage settings;
- the role-permission assignments;
- EF Core scaffolding and a build against the generated model;
- the live `MariaDbHealthCheck` against that database.

The CI database container is only for automated testing. Local development continues to use the installed MariaDB Windows service and HeidiSQL; Docker is not part of the local setup.

## Data and security rules

- Store timestamps in UTC.
- Never store plain-text passwords or real credentials in SQL files or Git.
- Deactivate user accounts instead of deleting users with related history.
- Keep request history and audit logs.
- Keep foreign-key restrictions; do not cascade-delete business history.
- Use a database account with only the permissions the application needs, rather than the MariaDB root account, for normal application use.
- Back up the database before applying a schema migration and verify that backups can be restored.

## Scope boundary

The database baseline, connection health validation and database-first scaffolding are infrastructure responsibilities. User, employee, branch, request and task create/update/deactivate workflows belong to their corresponding application modules and must be implemented with authorization and business validation. They are not reasons to change the database schema unless a real data requirement emerges.
