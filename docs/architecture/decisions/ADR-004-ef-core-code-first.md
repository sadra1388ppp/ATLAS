# ADR-004: EF Core Code-First Database Management

- Status: Accepted
- Date: 2026-12-14

## Context

ATLAS previously used handwritten SQL migration files and reverse-engineered EF Core entities from the live database. Maintaining two schema definitions increased drift risk and required a manual scaffolding step for each schema change.

## Decision

- Entity Framework Core 10 Code-First migrations are the only schema source of truth.
- The Infrastructure project owns AtlasDbContext, entity mappings, seed data, migrations and the model snapshot.
- The API applies pending migrations during startup before exposing HTTP endpoints.
- The Worker uses the same configuration and starts after the API has completed schema initialization.
- Existing ATLAS databases are adopted only when the four known legacy migration records and all expected tables are present.
- Connection settings are supplied through .NET user-secrets for local development or the deployment secret store/environment for other environments.
- Handwritten SQL migration files, reverse-engineering scripts, raw SQL application queries and direct ADO.NET commands are not used.

## Consequences

- A new database is created from EF Core migrations.
- Schema changes are represented by reviewed C# migrations and a model snapshot.
- Existing complete ATLAS databases retain their data during one-time baseline adoption.
- Unknown or incomplete schemas fail closed and require review; ATLAS does not guess or reset them.
- Backups and restore verification remain required before production migrations.
