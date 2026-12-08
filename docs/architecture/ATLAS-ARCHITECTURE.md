# ATLAS — Architecture Baseline

**Product:** ATLAS  
**Type:** Enterprise Operations Platform  
**Architecture status:** Initial architectural baseline  
**Runtime baseline:** .NET 10 / C#  
**Repository:** `sadra1388ppp/ATLAS`

This document is the architectural source of truth for the initial implementation. Changes to these boundaries should be deliberate and documented.

## 1. Architectural decisions

| Concern | Decision |
|---|---|
| Overall backend style | Modular Monolith |
| API | ASP.NET Core Web API |
| Background processing | Separate .NET Worker Service |
| Desktop client | Independent WPF application using MVVM |
| Client/server communication | HTTP REST, JSON, documented with OpenAPI |
| Database | MariaDB |
| Data access | Entity Framework Core |
| Database administration | HeidiSQL (administration client; not the database engine) |
| Messaging | RabbitMQ |
| Logging | Serilog |
| Telemetry | OpenTelemetry |
| Metrics | Prometheus |
| Dashboards | Grafana |
| Local infrastructure | Docker Compose |
| API documentation | OpenAPI / Swagger |
| Kafka | Deferred; not part of the initial implementation |

## 2. System context

ATLAS is organized into independently deployable runtime processes with strict ownership boundaries:

- **ATLAS Desktop** is the user-facing WPF application. It communicates with the backend only through the published HTTP API.
- **ATLAS API** is the entry point for client requests. It authenticates and authorizes requests, validates input, invokes application use cases, and returns API contracts.
- **Application** coordinates use cases and transactions. It does not contain UI concerns or infrastructure implementations.
- **Domain** contains enterprise rules, entities, value objects, domain services, and domain events. It must not depend on outer layers or frameworks.
- **Infrastructure** implements persistence, messaging integrations, external services, and other technical adapters.
- **ATLAS Worker** runs background and scheduled work and consumes messages from RabbitMQ. It uses the same Application/Domain capabilities through dependency injection; it is not a second API and does not own a separate business-rule implementation.
- **MariaDB** is the system's primary relational data store. EF Core is the data-access technology. HeidiSQL is only an optional administration tool.
- **RabbitMQ** transports asynchronous messages between backend processes and integrations. The desktop client never connects to it.

## 3. Repository layout

The intended solution layout is:

```text
ATLAS/
├── Backend/
│   ├── ATLAS.sln
│   ├── src/
│   │   ├── ATLAS.Api/
│   │   ├── ATLAS.Application/
│   │   ├── ATLAS.Domain/
│   │   ├── ATLAS.Infrastructure/
│   │   ├── ATLAS.Worker/
│   │   └── ATLAS.Contracts/
│   └── tests/
│       ├── ATLAS.UnitTests/
│       ├── ATLAS.IntegrationTests/
│       └── ATLAS.ArchitectureTests/
│
├── Frontend/
│   └── ATLAS.Desktop/
│       ├── Views/
│       ├── ViewModels/
│       ├── Models/
│       ├── Services/
│       ├── ApiClient/
│       ├── Navigation/
│       ├── Resources/
│       └── Converters/
│
├── Infrastructure/
│   ├── docker/
│   ├── observability/
│   └── messaging/
│
├── docs/
│   └── architecture/
│
├── .editorconfig
├── .gitignore
└── README.md
```

The solution file lives under `Backend/`; the WPF project is deliberately outside the backend solution and is built independently. This keeps the desktop application independent of backend assemblies.

## 4. Backend project responsibilities

### ATLAS.Api
- HTTP endpoints, API versioning, request/response pipeline, authentication and authorization configuration.
- Dependency-injection composition root for the API process.
- OpenAPI/Swagger documentation and centralized exception handling.
- No domain rules and no direct UI dependencies.

### ATLAS.Application
- Use cases, commands/queries, application services, validation, and transaction orchestration.
- Coordinates Domain behavior through explicit interfaces.
- Defines ports/interfaces required by application use cases.
- Must not depend on Api, Worker, WPF, or concrete Infrastructure implementations.

### ATLAS.Domain
- Enterprise entities, aggregates, value objects, domain services, domain events, and invariants.
- Framework-independent business rules.
- Must not reference EF Core, MariaDB providers, RabbitMQ, WPF, or ASP.NET Core.

### ATLAS.Infrastructure
- EF Core DbContext and configurations, MariaDB provider, migrations, repositories where justified, and external adapters.
- RabbitMQ publisher/consumer adapters and integrations.
- Implements interfaces defined by inner layers.
- Must not become a place for application use cases or domain rules.

### ATLAS.Worker
- Independent host process for scheduled tasks, message consumers, retries, and long-running background jobs.
- Reuses Application and Infrastructure; does not duplicate business logic.
- Has its own dependency-injection composition root and health/telemetry configuration.

### ATLAS.Contracts
- Backend-owned integration and messaging contracts shared between backend processes.
- Contains stable message/event DTOs and integration schemas only.
- It is **not** referenced by the WPF project. Public HTTP request/response schemas are exposed through OpenAPI and consumed by the desktop API client.

## 5. Dependency rules

The dependency direction is inward:

```text
ATLAS.Api            ──> ATLAS.Application
ATLAS.Api            ──> ATLAS.Infrastructure (composition root only)
ATLAS.Worker         ──> ATLAS.Application
ATLAS.Worker         ──> ATLAS.Infrastructure (composition root only)
ATLAS.Infrastructure ──> ATLAS.Application
ATLAS.Infrastructure ──> ATLAS.Domain
ATLAS.Infrastructure ──> ATLAS.Contracts
ATLAS.Application    ──> ATLAS.Domain
ATLAS.Contracts      ──> (standalone backend contracts)

Api and Worker may reference Infrastructure only to compose their processes and register technical adapters. Application and Domain must never depend on Infrastructure.
```

Additional rules:

1. Domain has no project dependency on other ATLAS projects.
2. Application depends on Domain, never on Infrastructure.
3. Infrastructure implements abstractions owned by inner layers.
4. Api and Worker are separate hosts; neither references the other.
5. Frontend has no project reference to any Backend project.
6. Frontend communicates with Api using HTTP/JSON only.
7. No project may bypass these rules for convenience.

## 6. Frontend boundary

The WPF client uses MVVM:

- **Views:** XAML presentation only.
- **ViewModels:** presentation state and user interaction orchestration.
- **ApiClient:** typed HTTP communication with the backend.
- **Services:** client-side concerns such as session handling and navigation.
- **Models:** client-facing presentation models; not backend Domain entities.
- **Resources / Converters:** visual resources and presentation conversion.

The desktop client must not:
- Connect directly to MariaDB.
- Reference backend project assemblies or ATLAS.Contracts.
- Publish or consume RabbitMQ messages.
- Contain authoritative enterprise business rules.

The backend remains the source of truth for authorization, validation, and business decisions.

## 7. Data and messaging

### MariaDB and EF Core
- MariaDB is the primary persistent store.
- EF Core mappings, migrations, and provider configuration belong to Infrastructure.
- Database schema changes are versioned through migrations.
- DbContext lifetime is scoped to the relevant operation; long-lived shared DbContext instances are prohibited.
- Database access is performed by backend processes only.

### RabbitMQ
- Use asynchronous messaging for work that should not block an HTTP request, background processing, and decoupled backend integrations.
- Define message contracts explicitly in ATLAS.Contracts.
- Consumers must be designed for retries and duplicate delivery; handlers should be idempotent where applicable.
- Delivery guarantees, dead-letter handling, and an Outbox strategy will be specified before critical workflows rely on them.
- RabbitMQ is not a replacement for MariaDB and is not exposed to the desktop client.

## 8. Observability and operations

- **Serilog:** structured application logs, with correlation identifiers where available.
- **OpenTelemetry:** traces, metrics, and instrumentation across API and Worker.
- **Prometheus:** metrics collection.
- **Grafana:** operational dashboards and visualization.
- **Health checks:** expose process and dependency health for API and Worker.
- **Docker Compose:** local development infrastructure for dependencies such as MariaDB, RabbitMQ, and the observability stack.

Secrets and environment-specific configuration must not be committed to the repository.

## 9. Modular Monolith boundaries

The backend is one deployable modular application at the business-domain level, not a collection of premature microservices. Business capabilities will be divided into bounded modules as the requirements are defined.

Each module should own its application behavior and domain model. Cross-module communication should use explicit application interfaces or domain/integration events rather than reaching into another module's internal tables or implementation.

The initial domain-module catalogue will be documented before implementing those modules. Module names and boundaries must come from actual ATLAS requirements rather than being guessed in the repository bootstrap.

## 10. Testing strategy

- **Unit tests:** Domain rules and Application use cases.
- **Integration tests:** EF Core/MariaDB persistence, API behavior, and RabbitMQ adapters.
- **Architecture tests:** enforce project dependency boundaries and frontend/backend isolation.
- **End-to-end tests:** validate important workflows through the public HTTP API.

## 11. Delivery phases

1. **Foundation:** repository conventions, solution/project skeleton, configuration, dependency boundaries, MariaDB + EF Core, API/OpenAPI, and basic health checks.
2. **Core platform:** identity/access control, auditability, shared operational capabilities, and the first confirmed business modules.
3. **Asynchronous processing:** RabbitMQ topology, Worker consumers, retry/dead-letter policies, and Outbox where required.
4. **Observability and deployment:** OpenTelemetry, Prometheus, Grafana dashboards, Docker Compose, and deployment configuration.
5. **Expansion:** remaining business modules and integrations based on validated requirements.

Kafka is intentionally deferred until a demonstrated throughput, retention, replay, or streaming requirement justifies the additional operational complexity.

## 12. First implementation increment

The first repository increment establishes this architecture baseline only. It does not generate application code, database migrations, containers, or speculative business modules.

The next increment can create the solution and empty project skeleton while enforcing the dependency rules above. Each increment should remain small, buildable, and reviewable.
