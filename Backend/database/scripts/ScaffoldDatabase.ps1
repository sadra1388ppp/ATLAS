$ErrorActionPreference = "Stop"

if ([string]::IsNullOrWhiteSpace($env:ConnectionStrings__AtlasDatabase)) {
    throw "Set ConnectionStrings__AtlasDatabase before running database scaffolding."
}

$repositoryRoot = Resolve-Path (Join-Path $PSScriptRoot "..\..\..")
Push-Location $repositoryRoot

try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) {
        throw "Could not restore the local .NET tools."
    }

    dotnet restore ".\Backend\ATLAS.sln"
    if ($LASTEXITCODE -ne 0) {
        throw "Could not restore the backend projects."
    }

    $arguments = @(
        "dbcontext", "scaffold",
        $env:ConnectionStrings__AtlasDatabase,
        "Microting.EntityFrameworkCore.MySql",
        "--project", ".\Backend\src\ATLAS.Infrastructure\ATLAS.Infrastructure.csproj",
        "--startup-project", ".\Backend\src\ATLAS.Api\ATLAS.Api.csproj",
        "--context", "AtlasDbContext",
        "--context-dir", "Persistence\ScaffoldPreview",
        "--output-dir", "Persistence\ScaffoldPreview\Entities",
        "--context-namespace", "ATLAS.Infrastructure.Persistence",
        "--namespace", "ATLAS.Infrastructure.Persistence.Entities",
        "--table", "users",
        "--table", "roles",
        "--table", "permissions",
        "--table", "user_roles",
        "--table", "role_permissions",
        "--table", "branches",
        "--table", "departments",
        "--table", "employees",
        "--table", "request_types",
        "--table", "requests",
        "--table", "request_history",
        "--table", "work_tasks",
        "--table", "notifications",
        "--table", "audit_logs",
        "--table", "outbox_messages",
        "--table", "inbox_messages",
        "--no-onconfiguring",
        "--force"
    )

    dotnet ef @arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Database scaffolding failed. Check MariaDB and migrations 001 and 002."
    }
}
finally {
    Pop-Location
}
