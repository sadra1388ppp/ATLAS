# Local Development

## Prerequisites

- Windows 10/11
- .NET 10 SDK
- Docker Desktop with Docker Compose
- HeidiSQL
- Git

## Restore and build

From the repository root:

\`\`\`powershell
dotnet restore .\Backend\ATLAS.sln
dotnet build .\Backend\ATLAS.sln

dotnet restore .\Frontend\ATLAS.Desktop.sln
dotnet build .\Frontend\ATLAS.Desktop.sln
\`\`\`

## Start MariaDB

Copy Infrastructure/docker/.env.example to Infrastructure/docker/.env, edit the local-only passwords, and start MariaDB:

\`\`\`powershell
docker compose --env-file Infrastructure/docker/.env -f Infrastructure/docker/docker-compose.yml up -d mariadb
\`\`\`

## Create the initial database schema

Open the atlas database in HeidiSQL and run this file once:

Backend/database/migrations/001_initial_schema.sql

The script creates the initial tables, relationships, indexes and three standard roles. It does not create a user account or a default password.

## Configure the API connection

Set the connection string in the current terminal. Do not commit it to appsettings files:

\`\`\`powershell
$env:ConnectionStrings__AtlasDatabase = "Server=127.0.0.1;Port=3306;Database=atlas;User=atlas_app;Password=YOUR_LOCAL_PASSWORD;"
\`\`\`

## Generate EF Core classes

Run this after the SQL schema has been applied:

\`\`\`powershell
.\Backend\database\scripts\scaffold-db.ps1
\`\`\`

This reads the real MariaDB schema and generates AtlasDbContext and entity classes under ATLAS.Infrastructure/Database. It does not change the database.

## Run API and Desktop

Terminal 1:

\`\`\`powershell
dotnet run --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
\`\`\`

Terminal 2:

\`\`\`powershell
dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj
\`\`\`

The API listens on http://127.0.0.1:5078 when launched with the supplied launch profile. Swagger is available at /swagger in Development. Liveness is available at /health/live; readiness includes the database check.

## Run tests

\`\`\`powershell
dotnet test .\Backend\ATLAS.sln
\`\`\`

## Changing the database

- Add a new numbered SQL file in Backend/database/migrations.
- Run the new SQL file in HeidiSQL.
- Insert its version into schema_migrations at the end of the script.
- Run scaffold-db.ps1 again.
- Build and test the backend.

Never edit a migration that has already been applied. Do not use EF Core migrations or EnsureCreated; SQL is the only schema source of truth.
