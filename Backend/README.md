# Backend

The backend solution contains the API host, Application, Domain, Infrastructure, Worker host, Contracts and automated tests.

Open `ATLAS.sln` from this folder or build it from the repository root. Run `dotnet run` from this folder to start the API through the lightweight `ATLAS.csproj` launcher. The WPF Desktop application is not part of this solution.

## Worker and queue

The Worker is a separate host and uses MariaDB as its durable queue. It claims pending outbox rows using row locks and leases, dispatches events to handlers, records inbox idempotency, retries transient failures and retains exhausted events in a dead-letter state. No external message broker or queue application is required.

Run it independently from the API:

```powershell
cd Backend
dotnet run --project .\src\ATLAS.Worker\ATLAS.Worker.csproj
```

See `docs/infrastructure/MESSAGING.md` and `Backend/database/README.md` for setup and design.

## Current API

- `GET /health/live` — confirms that the API process is running.
- `GET /health/ready` — checks MariaDB connectivity and the complete ATLAS baseline schema.
- `GET /api/v1/system/info` — basic API information.
- `GET /api/v1/dashboard/summary` — operational counters.
- `GET /api/v1/dashboard/recent-activity` — latest audit history entries.
- `GET /api/v1/users` — searchable, filterable, paginated user directory.
- `GET /api/v1/organization/branches` — branches with active department counts.

The API endpoints depend on Application query contracts. The Infrastructure project implements those queries and owns MariaDB access. Endpoint classes do not execute SQL directly.

Swagger UI is enabled in the Development environment at `/swagger`.

The current read endpoints are not authenticated. The development launch profile binds to loopback; do not expose the API outside the local machine until authentication and authorization have been implemented.

See `Backend/database/README.md` for the MariaDB setup, schema validation and EF Core database-first workflow.
