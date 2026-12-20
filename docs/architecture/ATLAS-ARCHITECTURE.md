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
| Asynchronous messaging | MariaDB transactional outbox/inbox queue |
| Local development database | MariaDB Server on Windows |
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
ATLAS Worker -> MariaDB (queue tables)
ATLAS API / Worker -> OTLP Collector (observability phase)
```

Desktop never connects directly to MariaDB, queue tables, Prometheus or Grafana. The HTTP API is the only supported application communication boundary between Desktop and Backend.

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
│   │   │   ├── Persistence/ (EF Core context and generated model)
│   │   │   ├── ReadServices/
│   │   │   ├── HealthChecks/
│   │   │   └── InfrastructureServiceRegistration.cs
│   │   ├── ATLAS.Worker/
│   │   └── ATLAS.Contracts/
│   └── tests/
│       ├── ATLAS.IntegrationTests/
│       └── ATLAS.ArchitectureTests/
├── Frontend/
│   ├── ATLAS.Desktop.sln
│   └── ATLAS.Desktop/
│       ├── Configuration/
│       ├── Models/
│       ├── Services/
│       ├── ViewModels/
│       ├── Resources/
│       ├── App.xaml
│       └── MainWindow.xaml
├── docs/
│   ├── architecture/
│   ├── database/
│   ├── development/
│   └── infrastructure/ (messaging and observability plans)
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
- No dependency on EF Core, MariaDB, message brokers, ASP.NET Core, WPF or infrastructure libraries.
- No HTTP DTOs or persistence models.

### ATLAS.Application

Owns use cases, orchestration, validation policies and interfaces (ports) required by application workflows.

Rules:
- May reference Domain and the shared Contracts project.
- Must not reference Infrastructure, API, Worker or Desktop.
- Must not contain database-provider or transport-specific code.

### ATLAS.Infrastructure

Implements technical adapters such as EF Core persistence, MariaDB access, database-backed queue processing and external integrations.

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

Owns stable backend-to-backend integration message contracts used by Application and Worker.

Rules:
- Does not reference other ATLAS projects.
- Does not contain public HTTP DTOs.
- Is never referenced by Desktop.
- Message contracts are versioned deliberately.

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

- MariaDB 11.4 is the primary database.
- HeidiSQL is the administration tool; it is not the database engine.
- The database is Database-First: SQL scripts are the schema source of truth.
- SQL migrations live in Backend/database/migrations and are applied in order.
- A simple schema_migrations table records which scripts have been applied.
- Runtime EF Core 10 entities and mappings are maintained in Infrastructure/Persistence and reviewed against MariaDB.
- ScaffoldDatabase.ps1 generates a disposable reverse-engineering preview; it never overwrites the runtime model.
- All application reads and writes use EF Core LINQ, tracked entities or EF Core bulk updates. Runtime ADO.NET commands and handwritten SQL query strings are prohibited.
- Do not use EF Core migrations, EnsureCreated or EnsureDeleted.
- The first version uses one organization per ATLAS installation, with branches and departments inside it.
- Primary keys use auto-incrementing BIGINT values.
- Relationships use foreign keys; common lookups have explicit indexes.
- Tables use InnoDB and utf8mb4.
- Timestamps are stored in UTC.
- Users are deactivated rather than physically deleted when their history must be retained.
- API and Worker are the only processes with database access.
- Connection strings and passwords are supplied through environment variables or a secret store.
- Every later schema change is a new numbered SQL script; applied scripts are never edited.

### Provider compatibility

ATLAS uses Microting.EntityFrameworkCore.MySql 10.0.14 with EF Core 10. The package targets .NET 10 and supports MySQL-compatible databases; its package metadata lists EF Core Relational 10.0.14 as a dependency. MariaDB 11.4 support and reverse-engineering are documented by the provider. ATLAS CI applies the SQL script to MariaDB, scaffolds the database model and compiles the Backend. Production readiness still requires real workload, backup-restore and operational testing. [NuGet package](https://www.nuget.org/packages/Microting.EntityFrameworkCore.MySql/10.0.14)

## 9. Messaging

MariaDB is the durable asynchronous queue. The Worker claims outbox rows through EF Core conditional lease updates. Each update compares the previously observed lease value, so only one competing Worker can claim a row. The Worker processes events with an idempotent inbox, retries transient failures and records exhausted events in a dead-letter state. No broker or separate queue application is required. See docs/infrastructure/MESSAGING.md.

Kafka and external message brokers are not part of the current architecture.

## 10. Observability

- Serilog provides structured application logs.
- OpenTelemetry instruments traces and metrics.
- OTLP is the export boundary for telemetry.
- Prometheus scrapes metrics exposed by the telemetry pipeline.
- Grafana hosts operational dashboards.
- Health endpoints distinguish process liveness from dependency readiness.

The collector, Prometheus scrape configuration and Grafana provisioning are documented under `docs/infrastructure/OBSERVABILITY.md` and added as an explicit deployment increment.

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

- Add a unit-test project when the first Domain invariants or Application use cases are implemented; do not keep an empty test project.
- Integration tests cover API behavior and actual MariaDB persistence.
- Architecture tests enforce project-reference boundaries, including the Desktop isolation rule.
- End-to-end tests validate the important user workflows through the HTTP API.
- CI builds Backend and Desktop separately on Windows and runs automated tests.

## 14. Delivery sequence

1. **Foundation:** repository conventions, separate solutions, project boundaries, SQL-first MariaDB schema, generated EF Core model, API health/OpenAPI, Desktop HTTP connectivity, CI and architecture tests.
2. **Core platform:** requirements-driven identity, authorization, audit and first confirmed business capabilities.
3. **Observability and deployment:** OTLP collector, Prometheus, Grafana dashboards and deployment configuration.
5. **Expansion:** further modules and integrations based on validated requirements.

Do not mark a phase complete until its build and relevant automated tests have passed on the target environment.
