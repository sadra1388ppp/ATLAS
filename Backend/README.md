# Backend

The backend solution contains the API host, Application, Domain, Infrastructure, Worker host, Contracts and automated tests.

Open `ATLAS.sln` from this folder or build it from the repository root. Run `dotnet run` from this folder to start the API through the lightweight `ATLAS.csproj` launcher. The WPF Desktop application is not part of this solution.

## Worker and messaging

The Worker is a separate host. Run it independently from the API with:

```powershell
cd Backend
dotnet run --project .\\src\\ATLAS.Worker\\ATLAS.Worker.csproj
```

It runs a transactional outbox publisher and a RabbitMQ consumer. Application use cases write integration events to the outbox in the same unit-of-work transaction as business data changes. The Worker publishes confirmed persistent messages, processes deliveries with manual acknowledgements and an inbox idempotency record, and routes transient failures through delayed retries before dead-lettering exhausted messages.

See `docs/infrastructure/MESSAGING.md` and `Backend/database/README.md` for setup and design.

## Current API

- `GET /health/live` — confirms that the API process is running.
- `GET /health/ready` — checks MariaDB connectivity and the complete ATLAS baseline schema (required tables, migration record, InnoDB and utf8mb4).
- `GET /api/v1/system/info` — basic API information.
- `GET /api/v1/dashboard/summary` — operational counters.
- `GET /api/v1/dashboard/recent-activity` — latest audit history entries.
- `GET /api/v1/users` — searchable, filterable, paginated user directory.
- `GET /api/v1/organization/branches` — branches with active department counts.

The API endpoints depend on Application query contracts. The Infrastructure project implements those queries and owns MariaDB access. Endpoint classes do not execute SQL directly.

Swagger UI is enabled in the Development environment at `/swagger`.

The current read endpoints are not authenticated. The development launch profile binds to loopback; do not expose the API outside the local machine until authentication and authorization have been implemented.

See `Backend/database/README.md` for the MariaDB setup, schema validation and EF Core database-first workflow.
