# ATLAS Database Design

## Persistence approach

ATLAS uses MariaDB with Entity Framework Core 10 Code-First migrations. C# entity configuration and committed EF Core migrations under Backend/src/ATLAS.Infrastructure/Persistence are the only schema definition. Application code expresses reads and writes through DbContext, LINQ, tracked entities and EF Core set-based operations.

There are no handwritten SQL migration files, scaffold scripts, raw SQL queries or direct ADO.NET database commands in the application source.

## First-version tables

| Table | What it stores |
|---|---|
| users | Usernames, password hashes and account status |
| roles | Administrator, Manager and Employee roles |
| permissions | The list of available actions |
| user_roles | Roles assigned to each account |
| role_permissions | Permissions granted to each role |
| branches | Organization branches |
| departments | Departments and optional parent departments |
| employees | Employee details and optional linked account |
| request_types | Categories of operational requests |
| requests | Requests, their owner, assignee, status and priority |
| request_history | Request status, assignment and other changes |
| work_tasks | Work items, optionally linked to a request |
| notifications | Notifications belonging to a user |
| audit_logs | Important system actions |
| outbox_messages | Events committed atomically with application changes |
| inbox_messages | Processed message IDs per consumer |

The legacy schema_migrations table is read only during one-time database adoption. EF Core maintains its own __EFMigrationsHistory table.

## Design rules

- Primary keys use auto-incrementing BIGINT values where appropriate.
- Foreign keys protect relational integrity.
- Unique constraints prevent duplicate usernames, role codes, branch codes, employee numbers and request numbers.
- Indexes support user filtering, branch/department lookups, request status, assigned work, notifications, audit history and queue processing.
- Tables use InnoDB and utf8mb4.
- Timestamps use DATETIME(6) and are stored as UTC.
- Priority is a number from 1 to 5.
- Status values are stored as text rather than MariaDB ENUM.
- Users are deactivated rather than physically deleted when their history must be retained.
- Passwords are never stored as plain text; only password hashes are stored.

## Existing database adoption

The first EF Core migration represents the existing ATLAS schema. On startup, the API checks for all four legacy migration records and verifies all legacy application tables using EF Core queries. When that exact schema is present and the EF history table is not initialized, ATLAS creates the EF history table using EF Core's migration services and records the baseline using an EF entity insert.

The adoption path does not drop tables, delete rows, or run the initial create operations against an existing database. If the schema is incomplete or does not match the known legacy baseline, startup fails instead of guessing.

## New database setup

Create an empty atlas database in HeidiSQL with utf8mb4 collation, configure the local connection value through .NET user-secrets, and start the API. The API applies the initial EF Core migration. No SQL scripts need to be copied into HeidiSQL.

## Schema changes

Create a new C# migration whenever the entity model or relational configuration changes. Review generated operations and the model snapshot, run the backend tests, and deploy the migration through EF Core. Never edit an applied migration; create a later migration instead.

## Messaging persistence

The MariaDB outbox and inbox support at-least-once delivery with idempotent database consumption. Message retention and archival remain operational policies to define before production scale.
