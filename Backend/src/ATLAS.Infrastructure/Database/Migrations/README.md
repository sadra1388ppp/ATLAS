# Database Migrations

EF Core migration files are generated here by Entity Framework tooling.

Do not create an empty initial migration. Add the first migration only after the first approved Domain entity and its persistence mapping exist.

Before creating a migration, set the API database connection string in the environment and restore the local tool manifest:

```powershell
dotnet tool restore
```
