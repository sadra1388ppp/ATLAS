# Local Development

## Prerequisites

- Windows 10/11
- .NET 10 SDK
- MariaDB Server
- HeidiSQL
- Git

## Restore and build

From the repository root:

```powershell
dotnet restore .\Backend\ATLAS.sln
dotnet build .\Backend\ATLAS.sln

dotnet restore .\Frontend\ATLAS.Desktop.sln
dotnet build .\Frontend\ATLAS.Desktop.sln
```

## Start MariaDB and create the database

Make sure the MariaDB Windows service is running. Connect to it with HeidiSQL and create the database:

```sql
CREATE DATABASE IF NOT EXISTS atlas
CHARACTER SET utf8mb4
COLLATE utf8mb4_unicode_ci;
```

## Create the initial database schema

Select the `atlas` database in HeidiSQL and run this file once:

Backend/database/migrations/001_initial_schema.sql

The script creates the initial tables, relationships, indexes and three standard roles. It does not create a user account or a default password.

Apply the remaining schema migrations once each, in order:

- `Backend/database/migrations/002_add_messaging_outbox_and_inbox.sql`
- `Backend/database/migrations/003_upgrade_database_queue.sql`

If a migration version is already present in `schema_migrations`, do not run it again.

## Configure the API connection

Set the connection string in the current terminal using your local MariaDB credentials. Do not commit it to source files:

```powershell
$env:ConnectionStrings__AtlasDatabase = "Server=127.0.0.1;Port=3306;Database=atlas;User=YOUR_LOCAL_DB_USER;Password=YOUR_LOCAL_DB_PASSWORD;"
```

## Generate EF Core classes

Run this after the SQL schema has been applied:

```powershell
.\Backend\database\scripts\ScaffoldDatabase.ps1
```

This reads the real MariaDB schema and generates AtlasDbContext and entity classes under ATLAS.Infrastructure/Persistence. It does not change the database.

## Run API, Worker and Desktop

Terminal 1:

```powershell
dotnet run --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
```

Terminal 2 — Worker (using the same MariaDB connection string):

```powershell
dotnet run --project .\Backend\src\ATLAS.Worker\ATLAS.Worker.csproj
```

Terminal 3 — Desktop:

```powershell
dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj
```

The Worker uses MariaDB as its queue. No RabbitMQ, Kafka, Redis or Docker installation is required.

The API listens on http://127.0.0.1:5078 when launched with the supplied launch profile. Swagger is available at /swagger in Development. Liveness is available at /health/live; readiness includes the database check.

## Run tests

```powershell
dotnet test .\Backend\ATLAS.sln
```

## Changing the database

- Add a new numbered SQL file in Backend/database/migrations.
- Run the new SQL file in HeidiSQL.
- Insert its version into schema_migrations at the end of the script.
- Run ScaffoldDatabase.ps1 again.
- Build and test the backend.

Never edit a migration that has already been applied. Do not use EF Core migrations or EnsureCreated; SQL is the only schema source of truth.
