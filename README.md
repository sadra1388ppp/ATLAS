# ATLAS

ATLAS is an enterprise operations platform built as a modular backend and an independently deployable Windows desktop client.

## Technology baseline

- .NET 10 LTS / C# 14
- ASP.NET Core Web API
- WPF with MVVM
- MariaDB with Entity Framework Core 10
- Database-First: SQL files are the schema source of truth
- HTTP/JSON and OpenAPI between Desktop and API
- Serilog and OpenTelemetry foundations

## Repository map

| Path | Purpose |
|---|---|
| Backend/ | Backend solution, source projects, database scripts and tests |
| Frontend/ | Independent WPF desktop solution |
| Infrastructure/ | Future messaging and observability configuration |
| docs/ | Architecture decisions and development guidance |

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

4. Select the `atlas` database and run this SQL file once:

`Backend/database/migrations/001_initial_schema.sql`

5. Set the API connection string in the current PowerShell session, using your local MariaDB credentials:

```powershell
$env:ConnectionStrings__AtlasDatabase = "Server=127.0.0.1;Port=3306;Database=atlas;User=YOUR_LOCAL_DB_USER;Password=YOUR_LOCAL_DB_PASSWORD;"
```

6. Generate the EF Core classes from the database:

```powershell
.\Backend\database\scripts\scaffold-db.ps1
```

7. Start the API:

```powershell
dotnet run --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
```

8. Start the desktop client in another terminal:

```powershell
dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj
```

The desktop client checks the API at http://127.0.0.1:5078/health/live. Override the address with the ATLAS_API_BASE_URL environment variable.

## Database rules

- SQL migrations in Backend/database/migrations are the database source of truth.
- Do not use EF Core migrations, EnsureCreated or EnsureDeleted.
- Add a new numbered SQL file for every schema change; never edit a migration already applied.
- Re-run the scaffold script after changing the schema.
- Never commit passwords or connection strings.

See docs/database/DATABASE-ARCHITECTURE.md for the database tables and workflow.

## Important boundaries

- Desktop has no project or assembly reference to any backend project.
- Desktop communicates with the API only through HTTP/JSON.
- Only backend processes may connect to MariaDB.
- Domain has no dependency on Application, Infrastructure, API, Worker, WPF or external frameworks.
- Application depends only on Domain.
- API and Worker are separate host processes.
- Do not add business modules until their requirements and ownership boundaries are documented.

See docs/architecture/ATLAS-ARCHITECTURE.md before introducing new projects or dependencies.
