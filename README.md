# ATLAS

ATLAS is an enterprise operations platform built as a modular backend and an independently deployable Windows desktop client.

## Technology baseline

- .NET 10 LTS / C# 14
- ASP.NET Core Web API
- WPF with MVVM
- MariaDB with Entity Framework Core
- HTTP/JSON and OpenAPI between Desktop and API
- Serilog and OpenTelemetry foundations
- RabbitMQ is reserved for the asynchronous-processing phase
- Prometheus and Grafana are reserved for the observability deployment phase
- Kafka is deliberately out of scope until a verified streaming requirement exists

## Repository map

| Path | Purpose |
|---|---|
| `Backend/` | Backend solution, source projects and tests |
| `Frontend/` | Independent WPF desktop solution |
| `Infrastructure/` | Local infrastructure and operational configuration |
| `docs/` | Architecture decisions and development guidance |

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

1. Copy `Infrastructure/docker/.env.example` to `Infrastructure/docker/.env`.
2. Replace both example passwords with local-only values.
3. Start MariaDB:

```powershell
docker compose --env-file Infrastructure/docker/.env -f Infrastructure/docker/docker-compose.yml up -d
```

4. Set the API connection string in the current PowerShell session:

```powershell
$env:ConnectionStrings__AtlasDatabase = "Server=127.0.0.1;Port=3306;Database=atlas;User=atlas_app;Password=YOUR_LOCAL_PASSWORD;"
```

5. Start the API:

```powershell
dotnet run --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
```

6. Start the desktop client in another terminal:

```powershell
dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj
```

The desktop client checks the API at `http://127.0.0.1:5078/health/live`. Override the address with the `ATLAS_API_BASE_URL` environment variable.

## Important boundaries

- Desktop has no project or assembly reference to any backend project.
- Desktop communicates with the API only through HTTP/JSON.
- Only backend processes may connect to MariaDB or messaging infrastructure.
- Domain has no dependency on Application, Infrastructure, API, Worker, WPF or external frameworks.
- Application depends only on Domain.
- API and Worker are separate host processes.
- Do not add business modules until their requirements and ownership boundaries are documented.

See [the architecture baseline](docs/architecture/ATLAS-ARCHITECTURE.md) before introducing new projects or dependencies.
