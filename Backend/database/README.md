# ATLAS Database

ATLAS uses MariaDB with Entity Framework Core 10 Code-First migrations. The entity model and the C# migration history under Backend/src/ATLAS.Infrastructure/Persistence are the only schema source of truth.

## Runtime behavior

- The API applies pending EF Core migrations before opening its HTTP endpoints.
- The first migration creates the schema on an empty atlas database.
- When the API detects the complete legacy ATLAS schema (versions 001–004), it records the initial EF migration as the baseline and continues without dropping or recreating existing tables or rows.
- The adoption check requires all four legacy migration records and verifies that every legacy application table is accessible through EF Core.
- An incomplete or unknown schema is not automatically adopted. The API fails startup rather than attempting a destructive reset.
- The Worker uses the same local configuration and expects the API's migration step to have completed before it starts.

## Local setup

1. Start the MariaDB Windows service.
2. In HeidiSQL, create an empty database named atlas with utf8mb4 character set and utf8mb4_unicode_ci collation. No schema SQL needs to be pasted or executed.
3. Store the database connection value in .NET user-secrets for the shared atlas-api-local-development secrets ID. The API and Worker projects use that same ID.
4. Start the API. EF Core creates or updates the application tables.
5. Start the Worker in a separate terminal after the API reports ready.

To enter the connection value without placing it in source files or command history, use PowerShell:

    $secret = Read-Host "Enter the local MariaDB connection settings" -AsSecureString
    $plainSecret = [System.Net.NetworkCredential]::new("", $secret).Password
    dotnet user-secrets set "ConnectionStrings:AtlasDatabase" $plainSecret --project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj
    Remove-Variable secret, plainSecret

The Worker reads the same user-secrets store when started with its Development launch profile. Production deployments should provide the same configuration key through the deployment secret store or environment variables.

## Adding a schema change

From the repository root:

    dotnet ef migrations add DescribeTheSchemaChange --project .\Backend\src\ATLAS.Infrastructure\ATLAS.Infrastructure.csproj --startup-project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj --context AtlasDbContext --output-dir Persistence\Migrations

Review the generated C# migration and model snapshot, then build and test the full backend. Apply pending migrations by starting the API or by running:

    dotnet ef database update --project .\Backend\src\ATLAS.Infrastructure\ATLAS.Infrastructure.csproj --startup-project .\Backend\src\ATLAS.Api\ATLAS.Api.csproj --context AtlasDbContext

Never edit a migration that has already been applied to a shared database. Add a new migration instead. Do not use handwritten SQL migration files, direct ADO.NET commands, EnsureCreated or EnsureDeleted.

## Data and security rules

- Store timestamps in UTC with microsecond precision.
- Never commit a connection value, password, or other credential.
- Deactivate user accounts rather than deleting accounts that have related history.
- Retain request history and audit logs.
- Keep foreign-key restrictions; business history must not be cascade-deleted.
- Back up the database before deploying schema changes and verify that backups can be restored.
