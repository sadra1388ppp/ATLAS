# ATLAS

ATLAS is an enterprise operations platform built as a modular backend and an independently deployable Windows desktop client.

## Technology baseline

- .NET 10 / C# 14
- ASP.NET Core Web API
- WPF with MVVM
- MariaDB with Entity Framework Core 10
- Database-First: SQL files are the schema source of truth
- HTTP/JSON and OpenAPI between Desktop and API
- MariaDB-backed durable queue with a separate Worker host
- Serilog and OpenTelemetry foundations

## Current application capabilities

- Desktop workspace with overview, people directory and branch directory.
- Dashboard counters for users, branches, departments, requests and tasks.
- Recent activity from the audit history.
- User directory with search, active-state filtering and server-side pagination.
- Branch directory with active department counts.
- Standardized API error responses with a trace identifier.

The current people and organization endpoints are read-only. User creation, access changes and authentication will be implemented as a separate secured feature.

The Worker runs independently and processes versioned integration events from the MariaDB outbox. Its first concrete handler creates notifications. Application workflows will enqueue business events through the transactional outbox as those workflows are implemented.

## Repository map

| Path | Purpose |
|---|---|
| Backend/ | Backend launcher, solution, source projects, database scripts and tests |
| Frontend/ | Independent WPF desktop solution |
| docs/infrastructure/ | Database queue and observability plans |
| docs/ | Architecture decisions and development guidance |

## API surface

| Method | Endpoint | Purpose |
|---|---|---|
| GET | `/health/live` | Process liveness |
| GET | `/health/ready` | Dependency readiness, including MariaDB |
| GET | `/api/v1/system/info` | Basic API information |
| GET | `/api/v1/dashboard/summary` | Organization and workload counters |
| GET | `/api/v1/dashboard/recent-activity?take=8` | Latest audit events |
| GET | `/api/v1/users?page=1&pageSize=25` | Paged user directory |
| GET | `/api/v1/organization/branches` | Branch directory |

The user endpoint also accepts `search` and `isActive` query parameters. Page size is capped by the backend.

Swagger UI is available in the Development environment at `/swagger`.

**Security boundary:** the current development launch profile binds the API to loopback. The read endpoints do not yet have authentication or authorization. Do not expose the API to a network or production environment until the authentication and permission layer is implemented.

## Build

Run these commands from the repository root:

```powershell
dotnet restore .\Backend\ATLAS.sln
dotnet build .\Backend\ATLAS.sln --no-restore
dotnet test .\Backend\ATLAS.sln --no-build

dotnet restore .\Frontend\ATLAS.Desktop.sln
dotnet build .\Frontend\ATLAS.Desktop.sln --no-restore
```

The WPF application is intentionally not referenced by the backend solution.

## Local database

1. Make sure the MariaDB Windows service is running.
2. Open HeidiSQL and connect to your local MariaDB server.
3. Create the database if it does not exist:

```sql
CREATE DATABASE IF NOT EXISTS atlas
CHARACTER SET utf8mb4
COLLATE utf8mb4_unicode_ci;
```

4. Select the `atlas` database and apply migrations in order, exactly once each:
   - `Backend/database/migrations/001_initial_schema.sql`
   - `Backend/database/migrations/002_add_messaging_outbox_and_inbox.sql`
   - `Backend/database/migrations/003_upgrade_database_queue.sql`
   - `Backend/database/migrations/004_use_utc_queue_timestamps.sql`

   Apply only migrations that are not already recorded in `schema_migrations`. The current baseline ends at 004.

5. Set the API connection string in the current PowerShell session:

```powershell
$env:ConnectionStrings__AtlasDatabase = "Server=127.0.0.1;Port=3306;Database=atlas;User=YOUR_LOCAL_DB_USER;Password=YOUR_LOCAL_DB_PASSWORD;"
```

6. Refresh the optional EF Core reverse-engineering preview to compare the live schema with the checked-in mapping:

```powershell
.\Backend\database\scripts\ScaffoldDatabase.ps1
```

7. Start the API:

```powershell
dotnet run --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
```

8. Start the desktop client in another terminal:

```powershell
dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj
```

The desktop client calls the API at http://127.0.0.1:5078. Override the address with the ATLAS_API_BASE_URL environment variable.

The runtime data model is maintained in `Backend/src/ATLAS.Infrastructure/Persistence/AtlasDbContext.cs` and `Persistence/Entities`. Application reads and writes use EF Core LINQ and change tracking; runtime ADO.NET commands and handwritten SQL query strings are not used. The scaffold script writes a comparison snapshot under `Persistence/ScaffoldPreview` and does not overwrite the runtime model.

## Database rules

- SQL migrations in Backend/database/migrations are the database source of truth.
- Do not use EF Core migrations, EnsureCreated or EnsureDeleted.
- Add a new numbered SQL file for every schema change; never edit a migration already applied.
- Re-run the scaffold script after changing the schema.
- Never commit passwords or connection strings.

See docs/database/DATABASE-ARCHITECTURE.md for the database tables and workflow.

## Local queue and Worker

MariaDB is both the application database and the durable message queue. No RabbitMQ, Kafka, Redis, Docker, or other queue software is needed. The API writes events to the outbox in the same database transaction as business changes; the independent Worker claims and processes them.

Set `ConnectionStrings__AtlasDatabase` for the Worker and start it separately from the API:

```powershell
cd Backend
dotnet run --project .\src\ATLAS.Worker\ATLAS.Worker.csproj
```

The Worker is not started automatically with the API.

## Important boundaries

- Desktop has no project or assembly reference to any backend project.
- Desktop communicates with the API only through HTTP/JSON.
- Only backend processes may connect to MariaDB.
- Domain has no dependency on Application, Infrastructure, API, Worker, WPF or external frameworks.
- Application depends on Domain and shared Contracts only.
- The API writes events to the MariaDB transactional outbox; the Worker processes them after commit.
- API and Worker are separate host processes.
- Do not add business modules until their requirements and ownership boundaries are documented.

See docs/architecture/ATLAS-ARCHITECTURE.md before introducing new projects or dependencies.
