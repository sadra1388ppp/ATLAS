# ATLAS — Architecture Baseline

**Product:** ATLAS  
**System type:** Enterprise Operations Platform  
**Architecture style:** Modular Monolith backend + independent desktop client  
**Runtime:** .NET 10 LTS / C# 14

This file is the architecture source of truth. A change to a project boundary, data owner, runtime process or integration protocol must be reflected here or in a linked Architecture Decision Record.

## 1. Goals

- Keep business rules independent from UI, database and transport frameworks.
- Keep Desktop and Backend independently buildable and deployable.
- Keep project and file names explicit, predictable and feature-oriented.
- Establish a reliable foundation for persistence, health checks, diagnostics and testing.
- Add business modules only after their requirements and ownership boundaries are understood.

## 2. Technology decisions

| Concern | Decision |
|---|---|
| Backend runtime | .NET 10 LTS |
| Backend style | Modular Monolith |
| HTTP host | ASP.NET Core Minimal API |
| Background host | Independent .NET Worker Service |
| Desktop | Independent WPF application using MVVM |
| Client/server protocol | HTTP REST + JSON |
| API contract documentation | OpenAPI / Swagger |
| Database | MariaDB |
| Data access and schema changes | Entity Framework Core 10 Code-First migrations |
| MariaDB EF provider | Microting.EntityFrameworkCore.MySql 10.x |
| Database administration | HeidiSQL; it is not the database engine |
| Structured logging | Serilog |
| Tracing and metrics instrumentation | OpenTelemetry |
| Asynchronous messaging | MariaDB transactional outbox/inbox queue |
| Local development database | MariaDB Server on Windows |
| Kafka | Deferred |

## 3. Runtime topology

- Desktop communicates with the API only through HTTP/JSON.
- API and Worker use Infrastructure adapters to access MariaDB.
- API applies pending EF Core migrations before exposing HTTP endpoints.
- Worker is a separate process and starts after schema initialization.
- Desktop never connects directly to MariaDB, queue tables, Prometheus or Grafana.

## 4. Repository layout

    ATLAS/
    ├── Backend/
    │   ├── ATLAS.sln
    │   ├── src/
    │   │   ├── ATLAS.Api/
    │   │   ├── ATLAS.Application/
    │   │   ├── ATLAS.Domain/
    │   │   ├── ATLAS.Infrastructure/
    │   │   │   ├── Persistence/
    │   │   │   │   ├── Entities/
    │   │   │   │   └── Migrations/
    │   │   │   ├── ReadServices/
    │   │   │   └── HealthChecks/
    │   │   ├── ATLAS.Worker/
    │   │   └── ATLAS.Contracts/
    │   └── tests/
    ├── Frontend/
    │   ├── ATLAS.Desktop.sln
    │   └── ATLAS.Desktop/
    ├── docs/
    ├── Directory.Build.props
    └── README.md

The backend and desktop each have their own solution. This prevents convenience references from coupling the two applications.

## 5. Backend project responsibilities

### Domain
Owns business entities, aggregates, value objects, domain services and invariants.
- No project reference to another ATLAS project.
- No dependency on EF Core, MariaDB, message brokers, ASP.NET Core, WPF or infrastructure libraries.

### Application
Owns use cases, orchestration, validation policies and interfaces required by application workflows.
- May reference Domain and shared Contracts.
- Must not reference Infrastructure, API, Worker or Desktop.
- Must not contain database-provider or transport-specific code.

### Infrastructure
Implements EF Core persistence, MariaDB access, database-backed queue processing and external integrations.
- Owns AtlasDbContext, entity configuration, migration classes and the model snapshot.
- Implements abstractions owned by inner layers.
- Receives connection settings from environment-specific configuration or a secret store.
- Contains no handwritten SQL query or direct ADO.NET database-access code.

### API
Owns HTTP endpoints, HTTP DTOs, authentication middleware, API validation boundary, Swagger and exception handling.
- May reference Application and Infrastructure only for host composition and registration.
- Does not expose persistence entities as public API contracts.

### Worker
Owns background execution and message-consumer hosting.
- Is an independent process with its own entry point.
- May reference Application, Infrastructure and Contracts.
- Must not reference API or Desktop.

### Contracts
Owns stable backend-to-backend integration message contracts.
- Does not reference other ATLAS projects.
- Is never referenced by Desktop.

## 6. Dependency matrix

| Project | Allowed ATLAS project references |
|---|---|
| Domain | None |
| Application | Domain, Contracts |
| Infrastructure | Application, Domain, Contracts |
| API | Application, Infrastructure |
| Worker | Application, Infrastructure, Contracts |
| Contracts | None |
| Desktop | None |

## 7. Desktop boundary

Desktop is an independent WPF application using MVVM. Views contain XAML presentation, ViewModels coordinate presentation state, and services call documented HTTP endpoints. Desktop models are owned by the client, not shared backend entities.

## 8. Database and persistence

- MariaDB is the primary database.
- EF Core 10 Code-First migrations and the model snapshot are the only schema source of truth.
- Entity configurations, indexes, constraints and seed data live in Infrastructure.
- The API applies pending migrations at startup.
- A one-time baseline adoption path recognizes the complete previous ATLAS schema only when all four legacy migration records and all expected tables are present.
- Baseline adoption records the initial EF migration using EF Core's migration history services and an EF entity write. It does not drop or recreate existing tables or data.
- Unknown or incomplete schemas fail startup rather than being reset.
- New databases are initialized from the first EF Core migration.
- No handwritten SQL migration files, reverse-engineering scripts, raw SQL application queries, direct ADO.NET commands, EnsureCreated or EnsureDeleted.
- Connection values and passwords are stored in .NET user-secrets locally or deployment secret stores/environment variables elsewhere.
- Tables use InnoDB and utf8mb4; timestamps are stored in UTC.
- Users are deactivated rather than physically deleted when their history must be retained.

## 9. Messaging

MariaDB is the durable asynchronous queue. The Worker claims outbox rows using EF Core operations, processes them with an idempotent inbox, retries transient failures and records exhausted events in a dead-letter state. No external broker is required.

## 10. Observability

- Serilog provides structured logs.
- OpenTelemetry instruments traces and metrics.
- OTLP is the export boundary for telemetry.
- Health endpoints distinguish process liveness from dependency readiness.

## 11. API conventions

- Version public routes from the beginning (/api/v1).
- Use explicit request and response DTOs owned by the API.
- Use Problem Details for API errors.
- Keep endpoint handlers thin; application use cases own workflow orchestration.
- Do not expose database exceptions, SQL or secrets in HTTP responses.

## 12. Testing strategy

- Unit tests cover Domain invariants and Application use cases as they are implemented.
- Integration tests cover API behavior and actual MariaDB persistence.
- Architecture tests enforce project-reference boundaries, EF Core-only persistence and configuration-secret boundaries.
- End-to-end tests validate important user workflows through the HTTP API.
- Backend and Desktop are built separately.

## 13. Delivery sequence

1. Foundation: repository conventions, separate solutions, project boundaries, EF Core MariaDB persistence, API health/OpenAPI, Desktop HTTP connectivity and architecture tests.
2. Core platform: requirements-driven identity, authorization, audit and confirmed business capabilities.
3. Observability and deployment: OTLP collector, metrics dashboards and deployment configuration.
4. Expansion: further modules and integrations based on validated requirements.

Do not mark a phase complete until its build and relevant automated tests have passed on the target environment.
