# ATLAS

ATLAS is an enterprise operations platform built as a modular backend and an independently deployable Windows desktop client.

## Technology baseline

- .NET 10 / C# 14
- ASP.NET Core Web API
- WPF with MVVM
- MariaDB with Entity Framework Core 10 Code-First migrations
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
| Backend/ | Backend launcher, solution, source projects and tests |
| Backend/src/ATLAS.Infrastructure/Persistence/ | EF Core model, migrations and model snapshot |
| Frontend/ | Independent WPF desktop solution |
| docs/ | Architecture decisions and development guidance |

## API surface

| Method | Endpoint | Purpose |
|---|---|---|
| GET | /health/live | Process liveness |
| GET | /health/ready | Dependency readiness, including MariaDB |
| GET | /api/v1/system/info | Basic API information |
| GET | /api/v1/dashboard/summary | Organization and workload counters |
| GET | /api/v1/dashboard/recent-activity?take=8 | Latest audit events |
| GET | /api/v1/users?page=1&pageSize=25 | Paged user directory |
| GET | /api/v1/organization/branches | Branch directory |

The user endpoint also accepts search and isActive query parameters. Page size is capped by the backend. Swagger UI is available in Development at /swagger.

**Security boundary:** the current development launch profile binds the API to loopback. The read endpoints do not yet have authentication or authorization. Do not expose the API to a network or production environment until the authentication and permission layer is implemented.

## Build

Run these commands from the repository root:

    dotnet restore .\Backend\ATLAS.sln
    dotnet build .\Backend\ATLAS.sln --no-restore
    dotnet run --project .\Backend\tests\ATLAS.IntegrationTests\ATLAS.IntegrationTests.csproj --configuration Release
    dotnet run --project .\Backend\tests\ATLAS.ArchitectureTests\ATLAS.ArchitectureTests.csproj --configuration Release

    dotnet restore .\Frontend\ATLAS.Desktop.sln
    dotnet build .\Frontend\ATLAS.Desktop.sln --no-restore

The WPF application is intentionally not referenced by the backend solution.

## Local database

1. Make sure the MariaDB Windows service is running.
2. Open HeidiSQL and create an empty database named atlas with the utf8mb4 character set and utf8mb4_unicode_ci collation.
3. Store the database connection value in .NET user-secrets. The API and Worker share the atlas-local-development user-secrets ID. To enter the value without putting it into a source file or command history, run this PowerShell from the repository root:

    $secret = Read-Host "Enter the local MariaDB connection settings" -AsSecureString
    $plainSecret = [System.Net.NetworkCredential]::new("", $secret).Password
    dotnet user-secrets set "ConnectionStrings:AtlasDatabase" $plainSecret --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
    Remove-Variable secret, plainSecret

4. Start the API. EF Core creates or updates the schema before the API opens its endpoints.
5. Start the Worker in another terminal. Its Development launch profile uses the same user-secrets store.
6. Start the desktop client:

    dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj

The desktop client calls the API at http://127.0.0.1:5078. Override the address with the ATLAS_API_BASE_URL environment variable.

## Database rules

- EF Core migrations and the model snapshot are the schema source of truth.
- Do not add handwritten SQL migration files or raw SQL queries to application code.
- Do not use EnsureCreated or EnsureDeleted.
- Add a new C# migration for every schema change; never edit a migration already applied.
- Never commit passwords or database connection values.

See Backend/database/README.md and docs/database/DATABASE-ARCHITECTURE.md for the database workflow.

## Local queue and Worker

MariaDB is both the application database and the durable message queue. No RabbitMQ, Kafka, Redis, Docker, or other queue software is needed. The API writes events to the outbox in the same database transaction as business changes; the independent Worker claims and processes them.

Start the Worker separately from the API:

    cd Backend
    dotnet run --project .\src\ATLAS.Worker\ATLAS.Worker.csproj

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
