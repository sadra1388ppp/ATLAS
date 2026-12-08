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

## Files

- One primary type per C# file.
- The file name must match the primary type.
- Use descriptive names such as `DatabaseHealthCheck.cs`, `AtlasDbContext.cs` and `ApiConnectionService.cs`.
- Avoid vague names such as `Helper.cs`, `Manager.cs`, `Utility.cs` and `Data.cs`.

## Folders

Organize by responsibility first. When business modules are agreed, organize their code within each layer by the module's capability. Do not put unrelated files into a broad catch-all folder.

## Dependencies

Add a project reference only when it is permitted by the architecture dependency matrix. Desktop must never reference Backend projects.
