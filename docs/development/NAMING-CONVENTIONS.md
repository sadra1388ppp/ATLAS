# Naming and File Organization

## Projects

Use explicit layer names:
- ATLAS.Api
- ATLAS.Application
- ATLAS.Domain
- ATLAS.Infrastructure
- ATLAS.Worker
- ATLAS.Contracts
- ATLAS.Desktop

## C# files

- Keep one primary type per file.
- Match the file name to the primary type exactly.
- Name services by the capability they read or perform: `DashboardReadService.cs`, `BranchReadService.cs` and `UserDirectoryReadService.cs`.
- Name interfaces after the capability they represent: `IDashboardReadService.cs` and `IBranchReadService.cs`.
- Use complete names for data types: `DashboardMetrics.cs`, `BranchListItem.cs` and `UserDirectoryEntry.cs`.
- Avoid vague names such as `Helper.cs`, `Manager.cs`, `Utility.cs`, `Data.cs`, `Item.cs` and `Summary.cs`.
- Do not add empty assembly-marker classes or placeholder types.

## Backend folders

Organize Infrastructure by technical responsibility:
- `Persistence/` — EF Core context, design-time factory and generated database entities.
- `ReadServices/` — database-backed read implementations.
- `HealthChecks/` — readiness and dependency health checks.
- `InfrastructureServiceRegistration.cs` — dependency-injection registration.

Keep SQL schema migrations under `Backend/database/migrations/`. Do not create an EF Core `Migrations/` folder; SQL is the schema source of truth.

## Folders and dependencies

Organize Application by capability, then keep the implementation in the matching Infrastructure read-service area. Do not create broad catch-all folders.

Add project references only when permitted by the architecture dependency matrix. Desktop must never reference Backend projects or access MariaDB directly.
