# ATLAS — Architecture Baseline

**Product:** ATLAS  
**System type:** Enterprise Operations Platform  
**Architecture style:** Modular Monolith backend + independent desktop client  
**Runtime:** .NET 10 LTS / C# 14  
**Architecture status:** Foundation baseline

This file is the architecture source of truth. A change to a project boundary, data owner, runtime process or integration protocol must be reflected here or in a linked Architecture Decision Record (ADR).

## 1. Goals and non-goals

### Goals

- Keep business rules independent from UI, database and transport frameworks.
- Keep Desktop and Backend independently buildable and deployable.
- Keep project and file names explicit, predictable and feature-oriented.
- Establish a reliable foundation for persistence, health checks, diagnostics and testing.
- Add business modules only after their requirements and ownership boundaries are understood.

### Non-goals for the foundation

- Do not invent business modules or database tables before requirements exist.
- Do not split the backend into microservices prematurely.
- Do not add Kafka without an evidenced streaming, replay, retention or throughput requirement.
- Do not let the desktop application access backend assemblies, databases or message brokers.

## 2. Technology decisions

| Concern | Decision |
|---|---|
| Backend runtime | .NET 10 LTS |
| Backend style | Modular Monolith |
| HTTP host | ASP.NET Core Minimal API initially |
| Background host | Independent .NET Worker Service |
| Desktop | Independent WPF application using MVVM |
| Client/server protocol | HTTP REST + JSON |
| API contract documentation | OpenAPI / Swagger |
| Database | MariaDB |
| Data access | Entity Framework Core 10 |
| MariaDB EF provider | Microting.EntityFrameworkCore.MySql 10.x |
| Database administration | HeidiSQL; it is not the database engine |
| Structured logging | Serilog |
| Tracing and metrics instrumentation | OpenTelemetry |
| Metrics collection and dashboards | Prometheus + Grafana in the observability phase |
| Asynchronous messaging | RabbitMQ in the messaging phase |
| Local infrastructure | Docker Compose |
| Kafka | Deferred |

.NET 10 is retained because it is an LTS release. A newer STS release is not an automatic reason to change the runtime baseline.

## 3. Runtime topology

```text
+---------------------------+
| ATLAS Desktop (WPF)       |
| MVVM + typed HTTP client  |
+-------------+-------------+
              |
              | HTTP / JSON only
              | OpenAPI documents the public contract
              v
+---------------------------+
| ATLAS API                 |
| Authentication boundary  |
| Validation / HTTP routes  |
+-------------+-------------+
              |
              v
+---------------------------+
| Application               |
| Use cases / orchestration |
+-------------+-------------+
              |
              v
+---------------------------+
| Domain                    |
| Business rules / model    |
+---------------------------+

ATLAS API ----> Infrastructure ----> MariaDB
ATLAS Worker -> Infrastructure ----> MariaDB
ATLAS Worker -> RabbitMQ (messaging phase)
ATLAS API / Worker -> OTLP Collector (observability phase)
```

Desktop never connects directly to MariaDB, RabbitMQ, Prometheus or Grafana. The HTTP API is the only supported application communication boundary between Desktop and Backend.

## 4. Repository layout

```text
ATLAS/
├── Backend/
│   ├── ATLAS.sln
│   ├── src/
│   │   ├── ATLAS.Api/
│   │   │   ├── Endpoints/
│   │   │   ├── Contracts/
│   │   │   ├── Properties/
│   │   │   ├── Program.cs
│   │   │   └── appsettings.json
│   │   ├── ATLAS.Application/
│   │   ├── ATLAS.Domain/
│   │   ├── ATLAS.Infrastructure/
│   │   │   ├── Database/
│   │   │   ├── Health/
│   │   │   └── DependencyInjection.cs
│   │   ├── ATLAS.Worker/
│   │   └── ATLAS.Contracts/
│   └── tests/
│       ├── ATLAS.UnitTests/
│       ├── ATLAS.IntegrationTests/
│       └── ATLAS.ArchitectureTests/
├── Frontend/
│   ├── ATLAS.Desktop.sln
│   └── ATLAS.Desktop/
│       ├── Configuration/
│       ├── Models/
│       ├── Services/
│       ├── ViewModels/
│       ├── Views/
│       ├── Resources/
│       ├── App.xaml
│       └── MainWindow.xaml
├── Infrastructure/
│   ├── docker/
│   ├── messaging/
│   └── observability/
├── docs/
│   ├── architecture/
│   └── development/
├── .github/workflows/
├── .config/
├── Directory.Build.props
├── Directory.Packages.props
├── .editorconfig
├── .gitattributes
├── .gitignore
└── README.md
```

The backend and desktop each have their own solution. This is intentional and prevents a convenience reference from coupling the two applications.

## 5. Backend project responsibilities

### ATLAS.Domain

Owns entities, aggregates, value objects, domain services, domain events and invariants after business capabilities have been specified.

Rules:
- No project reference to another ATLAS project.
- No dependency on EF Core, MariaDB, RabbitMQ, ASP.NET Core, WPF or infrastructure libraries.
- No HTTP DTOs or persistence models.

### ATLAS.Application

Owns use cases, orchestration, validation policies and interfaces (ports) required by application workflows.

Rules:
- May reference Domain only.
- Must not reference Infrastructure, API, Worker, Contracts or Desktop.
- Must not contain database-provider or transport-specific code.

### ATLAS.Infrastructure

Implements technical adapters such as EF Core persistence, MariaDB access, message transport and external integrations.

Rules:
- May reference Application, Domain and backend-owned Contracts.
- Implements abstractions owned by inner layers.
- Does not own use cases or business rules.
- Database connection configuration comes from environment-specific configuration, not committed secrets.

### ATLAS.Api

Owns HTTP endpoints, HTTP request/response DTOs, authentication middleware, API validation boundary, Swagger and HTTP exception handling.

Rules:
- May reference Application and Infrastructure only for host composition and registration.
- Does not reference Worker or Desktop.
- Does not expose Domain entities as public API contracts.

### ATLAS.Worker

Owns scheduled/background execution and message-consumer hosting.

Rules:
- Is an independent process with its own entry point.
- May reference Application, Infrastructure and backend Contracts.
- Must not reference API or Desktop.
- Reuses Application use cases rather than duplicating business behavior.

### ATLAS.Contracts

Owns stable backend-to-backend integration message contracts only.

Rules:
- Does not reference other ATLAS projects.
- Does not contain public HTTP DTOs.
- Is never referenced by Desktop.
- Message contracts are versioned deliberately.

## 6. Dependency matrix

| Project | Allowed ATLAS project references |
|---|---|
| Domain | None |
| Application | Domain |
| Infrastructure | Application, Domain, Contracts |
| API | Application, Infrastructure |
| Worker | Application, Infrastructure, Contracts |
| Contracts | None |
| Desktop | None |

API and Worker can reference Infrastructure only at their composition roots to register concrete adapters. Application and Domain must never depend on Infrastructure.

## 7. Desktop boundary

Desktop is an independent WPF application and uses MVVM.

- Views contain XAML presentation.
- ViewModels coordinate presentation state and user actions.
- Services contain client-side concerns.
- ApiClient/HTTP services call documented HTTP endpoints.
- Models are desktop-owned presentation/API models, not Domain entities.

The Desktop project must have zero ProjectReference entries to Backend projects. No backend DLL is copied to or loaded by Desktop. JSON payloads are mapped into desktop-owned types.

## 8. Database and persistence

- MariaDB is the primary persistent data store.
- HeidiSQL is an optional administration tool only.
- EF Core mappings, migrations and DbContext live in Infrastructure.
- DbContext instances are scoped to an operation; long-lived shared contexts are prohibited.
- API and Worker are the only processes with database access.
- Connection strings and passwords are supplied through environment variables or a secret store.
- Migrations are created only after the first real domain model is agreed.

### Provider compatibility decision

The established Pomelo provider line currently documents EF Core 8 and 9 compatibility, not EF Core 10 compatibility. For the .NET 10 / EF Core 10 baseline, the initial scaffold uses the Microting.EntityFrameworkCore.MySql 10.0.x provider line. It is a separately maintained fork and must be validated with MariaDB integration tests before production use. Provider changes require an ADR and a migration/test review.

## 9. Messaging

RabbitMQ is planned for asynchronous work and backend-to-backend messaging. It is not part of the first database/API bootstrap.

Before critical consumers are introduced, define:
- Exchange, queue, routing-key and message-version conventions.
- Retry and dead-letter policies.
- Idempotency and duplicate-delivery handling.
- Transactional outbox requirements.
- Consumer observability and operational ownership.

Kafka remains deferred.

## 10. Observability

- Serilog provides structured application logs.
- OpenTelemetry instruments traces and metrics.
- OTLP is the export boundary for telemetry.
- Prometheus scrapes metrics exposed by the telemetry pipeline.
- Grafana hosts operational dashboards.
- Health endpoints distinguish process liveness from dependency readiness.

The collector, Prometheus scrape configuration and Grafana provisioning are added as an explicit observability deployment increment.

## 11. API conventions

- Version public routes from the beginning (initial route prefix: `/api/v1`).
- Use explicit request and response DTOs owned by the API.
- Use Problem Details for API errors.
- Keep endpoint handlers thin; application use cases own workflow orchestration.
- Do not leak database exceptions, SQL or secrets in HTTP responses.
- Keep OpenAPI generated from the public endpoint contract.

## 12. Naming and file organization

- Project names use `ATLAS.<Layer>`.
- C# namespaces follow project and folder names.
- One main type per file.
- File names match their main type exactly.
- Avoid generic names such as `Helper.cs`, `Manager.cs`, `CommonStuff.cs` and `Utils.cs`.
- Group files by responsibility, then by business capability once modules exist.
- Do not create empty placeholder classes or speculative business modules just to populate folders.

## 13. Testing strategy

- Unit tests cover Domain invariants and Application use cases.
- Integration tests cover API behavior and actual MariaDB persistence.
- Architecture tests enforce project-reference boundaries, including the Desktop isolation rule.
- End-to-end tests validate the important user workflows through the HTTP API.
- CI builds Backend and Desktop separately on Windows and runs automated tests.

## 14. Delivery sequence

1. **Foundation:** repository conventions, separate solutions, project boundaries, database registration, API health/OpenAPI, Desktop HTTP connectivity, CI and architecture tests.
2. **Core platform:** requirements-driven identity, authorization, audit and first confirmed business capabilities.
3. **Asynchronous processing:** RabbitMQ topology, Worker consumers, retry/dead-letter policies and outbox when needed.
4. **Observability and deployment:** OTLP collector, Prometheus, Grafana dashboards, Docker Compose and deployment configuration.
5. **Expansion:** further modules and integrations based on validated requirements.

Do not mark a phase complete until its build and relevant automated tests have passed on the target environment.
