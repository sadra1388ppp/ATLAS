# ATLAS Database

ATLAS uses a simple Database-First workflow.

- MariaDB is the database.
- SQL files in this folder are the source of truth.
- HeidiSQL is used to run and inspect SQL.
- EF Core classes are generated from the existing database.
- Do not use EF Core migrations or EnsureCreated().

## First setup

1. Make sure the MariaDB Windows service is running.
2. In HeidiSQL, create the `atlas` database if it does not exist.
3. Select `atlas` and run migrations/001_initial_schema.sql once.
4. Set ConnectionStrings__AtlasDatabase in PowerShell using your local MariaDB credentials.
5. From the repository root run:

```powershell
.\Backend\database\scripts\ScaffoldDatabase.ps1
```

This generates the EF Core context and entity classes from MariaDB.

## Changing the database later

1. Add a new numbered SQL file, for example 002_add_asset_code.sql.
2. Run it against MariaDB.
3. Record the version in schema_migrations (the SQL file should insert its own version at the end).
4. Run the scaffold script again.
5. Review the generated code and build the backend.

Never edit a migration that has already been applied. Add a new numbered file instead.

## Important rules

- Every table has a primary key.
- Relationships use foreign keys.
- Use InnoDB and utf8mb4.
- Store timestamps in UTC.
- Disable accounts instead of deleting users who have history.
- Do not delete requests, tasks or audit history just to hide them from the UI.
- Never put real passwords or connection strings in SQL files or Git.
