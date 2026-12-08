This folder is not used for schema changes.

ATLAS is Database-First. The authoritative, numbered SQL scripts are in `Backend/database/migrations/`.

Do not create EF Core migrations here. After applying a SQL change, regenerate the EF Core model with `Backend/database/scripts/scaffold-db.ps1`.
