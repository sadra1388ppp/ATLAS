# Backend

The backend solution contains the API host, Application, Domain, Infrastructure, Worker host, Contracts and automated tests.

Run the xUnit v3 test executables directly with dotnet run after building the solution.

Open ATLAS.sln from this folder or build it from the repository root. Run dotnet run from this folder to start the API through the lightweight ATLAS.csproj launcher. The WPF Desktop application is not part of this solution.

## Database

ATLAS uses MariaDB with EF Core 10 Code-First migrations. The Infrastructure project owns the DbContext, mappings, seed data, migrations and model snapshot. The API applies pending migrations at startup. Existing databases from the previous ATLAS schema are adopted only after all known legacy migration records and tables have been verified.

Configure ConnectionStrings:AtlasDatabase through .NET user-secrets locally or through an environment/deployment secret store elsewhere. Do not put connection values in appsettings.json or source code. See Backend/database/README.md.

## Worker and queue

The Worker is a separate host and uses MariaDB as its durable queue. It claims pending outbox rows with EF Core set-based operations, dispatches events to handlers, records inbox idempotency, retries transient failures and retains exhausted events in a dead-letter state. No external message broker or queue application is required.

Start the API first so it can apply migrations, then run the Worker independently:

    cd Backend
    dotnet run --project .\src\ATLAS.Worker\ATLAS.Worker.csproj

See docs/infrastructure/MESSAGING.md for the queue design.

## Current API

- GET /health/live — confirms that the API process is running.
- GET /health/ready — checks MariaDB connectivity, schema and migration state.
- GET /api/v1/system/info — basic API information.
- GET /api/v1/dashboard/summary — operational counters.
- GET /api/v1/dashboard/recent-activity — latest audit history entries.
- GET /api/v1/users — searchable, filterable, paginated user directory.
- GET /api/v1/organization/branches — branches with active department counts.

The API endpoints depend on Application query contracts. The Infrastructure project implements those queries using EF Core. Endpoint classes do not execute SQL or access the database directly.

Swagger UI is enabled in the Development environment at /swagger.

The current read endpoints are not authenticated. The development launch profile binds to loopback; do not expose the API outside the local machine until authentication and authorization have been implemented.
