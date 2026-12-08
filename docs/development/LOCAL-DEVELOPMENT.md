# Local Development

## Prerequisites

- Windows 10/11
- .NET 10 SDK
- Docker Desktop with Docker Compose
- Git

## Restore and build

From the repository root:

```powershell
dotnet restore .\Backend\ATLAS.sln
dotnet build .\Backend\ATLAS.sln

dotnet restore .\Frontend\ATLAS.Desktop.sln
dotnet build .\Frontend\ATLAS.Desktop.sln
```

## Run MariaDB

Copy `Infrastructure/docker/.env.example` to `Infrastructure/docker/.env`, edit the local-only passwords, and start the database:

```powershell
docker compose --env-file Infrastructure/docker/.env -f Infrastructure/docker/docker-compose.yml up -d
```

## Configure the API connection

Set the connection string in the current terminal. Do not commit it to appsettings files:

```powershell
$env:ConnectionStrings__AtlasDatabase = "Server=127.0.0.1;Port=3306;Database=atlas;User=atlas_app;Password=YOUR_LOCAL_PASSWORD;"
```

## Run API and Desktop

Terminal 1:

```powershell
dotnet run --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
```

Terminal 2:

```powershell
dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj
```

The API listens on `http://127.0.0.1:5078` when launched with the supplied launch profile. Swagger is available at `/swagger` in Development. Liveness is available at `/health/live`; readiness includes the database check.

## Run tests

```powershell
dotnet test .\Backend\ATLAS.sln
```

Integration tests currently exercise the process liveness endpoint. Database integration tests will be added with the first persisted use case.

## EF Core tools

The repository includes a local tool manifest:

```powershell
dotnet tool restore
```

Create the first migration only after the first domain entity and persistence mapping have been reviewed. Do not create an empty initial migration.
