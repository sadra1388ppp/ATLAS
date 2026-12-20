# ATLAS Database Design

## Purpose

This is the initial database design for ATLAS. It intentionally stays small and understandable. The SQL migration files under Backend/database/migrations are the source of truth.

## Scope of the first version

One ATLAS installation manages one organization, with multiple branches and departments. Independent companies in one shared database (multi-tenancy) are not part of this first version.

The first version contains these tables (work_tasks stores ordinary work items):

| Table | What it stores |
|---|---|
| users | Usernames, password hashes and account status |
| roles | Administrator, Manager and Employee roles |
| permissions | The list of available actions in the system |
| user_roles | Which roles belong to each user |
| role_permissions | Which actions each role is allowed to perform |
| branches | Organization branches |
| departments | Departments and optional parent departments |
| employees | Employee details and optional linked user account |
| request_types | Categories of operational requests |
| requests | Requests, their owner, assignee, status and priority |
| request_history | Status, assignment and other request changes |
| work_tasks | Work items, optionally linked to a request |
| notifications | Notifications belonging to a user |
| audit_logs | A simple history of important system actions |

## Basic design rules

- Primary keys use auto-incrementing BIGINT; this is simple to read and works well for this single-database installation.
- Foreign keys protect relationships between tables.
- Unique constraints prevent duplicate usernames, branch codes, employee numbers and request numbers.
- Indexes support common lookups: active users, branch departments, request status, assigned work, notifications and audit history.
- Tables use InnoDB and utf8mb4.
- Timestamps use DATETIME(6) and are stored as UTC.
- Priority is a number from 1 to 5.
- Status values are stored as text, not MariaDB ENUM, so new states can be introduced with an application update.
- Users are deactivated rather than physically deleted. Request history and audit logs are retained.
- Passwords are never stored as plain text; only the password hash is stored.

## Database-First workflow

1. Write a numbered SQL migration.
2. Run it in HeidiSQL against the local MariaDB database.
3. Confirm that the migration version appears in schema_migrations.
4. Run the EF Core scaffold preview script to compare the live schema with the checked-in entity mappings.
5. Update the runtime EF Core entity and mapping files when required, then build/test the backend.

EF Core migrations are deliberately not used. There must be only one schema source of truth: the SQL migration files. Runtime queries and writes are expressed through EF Core; raw SQL query strings are not used in application code.

## Asynchronous messaging persistence

| Table | What it stores |
|---|---|
| outbox_messages | Events committed atomically with application data changes, pending/published status, retry schedule and lease |
| inbox_messages | Processed message IDs per consumer to prevent duplicate database side effects |

Outbox/inbox persistence supports at-least-once delivery with idempotent database consumption. Message retention and archival remain an operational policy to define before production scale.

## Scope boundary

Generic workflow designers, document storage, financial modules, inventory, procurement, multi-tenancy, Kafka and reporting warehouses remain deferred until their requirements are confirmed.
