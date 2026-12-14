# Local Development

## Prerequisites

- Windows 10/11
- .NET 10 SDK
- MariaDB Server
- HeidiSQL
- Git

## Restore and build

From the repository root:

    dotnet restore .\Backend\ATLAS.sln
    dotnet build .\Backend\ATLAS.sln

    dotnet restore .\Frontend\ATLAS.Desktop.sln
    dotnet build .\Frontend\ATLAS.Desktop.sln

## Start MariaDB and create the database

Make sure the MariaDB Windows service is running. Connect to it with HeidiSQL and create an empty database named atlas using utf8mb4 character set and utf8mb4_unicode_ci collation. Do not create tables manually.

## Configure the local database secret

The API and Worker share the atlas-api-local-development .NET user-secrets ID. Run this PowerShell from the repository root to enter the setting without writing it into a source file or shell command history:

    $secret = Read-Host "Enter the local MariaDB connection settings" -AsSecureString
    $plainSecret = [System.Net.NetworkCredential]::new("", $secret).Password
    dotnet user-secrets set "ConnectionStrings:AtlasDatabase" $plainSecret --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
    Remove-Variable secret, plainSecret

The API's Development launch profile and the Worker's Development launch profile both load this same secrets store. Production must use a deployment secret store or environment variable.

## Run API, Worker and Desktop

Terminal 1 — API:

    dotnet run --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj

The API applies EF Core migrations before opening its endpoints. For an existing ATLAS database, it adopts the previous schema only if all four legacy migration records and every expected table are present. This baseline path preserves existing rows; an incomplete or unknown schema causes startup to fail safely.

Terminal 2 — Worker:

    dotnet run --project .\Backend\src\ATLAS.Worker\ATLAS.Worker.csproj

Start the Worker after the API has completed schema initialization.

Terminal 3 — Desktop:

    dotnet run --project .\Frontend\ATLAS.Desktop\ATLAS.Desktop.csproj

The Worker uses MariaDB as its queue. No RabbitMQ, Kafka, Redis or Docker installation is required.

The API listens on http://127.0.0.1:5078 when launched with the supplied launch profile. Swagger is available at /swagger in Development. Liveness is available at /health/live; readiness includes the database and EF Core migration checks.

## Run tests

    dotnet run --project .\Backend\tests\ATLAS.IntegrationTests\ATLAS.IntegrationTests.csproj --configuration Release
    dotnet run --project .\Backend\tests\ATLAS.ArchitectureTests\ATLAS.ArchitectureTests.csproj --configuration Release

The MariaDB integration tests use ConnectionStrings__AtlasDatabase when supplied. Without it, database-dependent tests are skipped; architecture and API liveness tests still run.

## Changing the database

1. Update the EF Core entity configuration in Infrastructure.
2. Create a new migration:

       dotnet ef migrations add DescribeTheChange --project .\Backend\src\ATLAS.Infrastructure\ATLAS.Infrastructure.csproj --startup-project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj --context AtlasDbContext --output-dir Persistence\Migrations

3. Review the generated C# migration and model snapshot.
4. Build and test the Backend.
5. Apply the migration by starting the API, or use dotnet ef database update after setting ConnectionStrings__AtlasDatabase in the current terminal.

Never edit a migration that has already been applied. Do not add handwritten SQL schema scripts, raw SQL queries or direct ADO.NET database access.
