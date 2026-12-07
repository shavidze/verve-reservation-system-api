---
name: ef-migration
description: Add, list or remove an EF Core migration for the right DbContext - TenantDbContext (per-tenant databases, Migrations/Tenant) or CatalogDbContext (catalog database, Migrations/Catalog). Use after changing an entity, DbSet or OnModelCreating configuration.
argument-hint: "<tenant|catalog> <MigrationName>"
allowed-tools: Bash(dotnet tool restore), Bash(dotnet ef migrations *), Bash(dotnet build *)
---

Arguments: $ARGUMENTS (context and PascalCase migration name, e.g. `tenant AddWaitlist`).

## Which context

| Changed | Context | Output dir |
|---------|---------|------------|
| `Domain/Entities/*`, `TenantDbContext.cs` | `TenantDbContext` | `Migrations/Tenant` |
| `Domain/Platform/*`, `CatalogDbContext.cs` | `CatalogDbContext` | `Migrations/Catalog` |

If unsure, check which DbContext has the changed entity's `DbSet`. Both contexts are in
`src/Javshani.Persistence`; there are two contexts, so `--context` is always required.

## Commands

```bash
dotnet tool restore            # dotnet-ef 9.0.0 from dotnet-tools.json
dotnet build Javshani.sln

# Tenant database
dotnet ef migrations add <Name> --context TenantDbContext --output-dir Migrations/Tenant \
  --project src/Javshani.Persistence --startup-project src/Javshani.Api

# Catalog database
dotnet ef migrations add <Name> --context CatalogDbContext --output-dir Migrations/Catalog \
  --project src/Javshani.Persistence --startup-project src/Javshani.Api

# List / remove the last (unapplied) migration
dotnet ef migrations list   --context TenantDbContext --project src/Javshani.Persistence --startup-project src/Javshani.Api
dotnet ef migrations remove --context TenantDbContext --project src/Javshani.Persistence --startup-project src/Javshani.Api
```

Design-time factories (`DesignTimeFactories.cs`) build the model without a real database, so
`migrations add` needs no connection string. `migrations list/remove` try to reach a local design
database and may warn that they cannot connect; that is expected.

## After generating

1. Read the generated `<timestamp>_<Name>.cs`: it must contain only the intended changes, in the right
   folder and namespace, and the `*ModelSnapshot.cs` must be updated.
2. Make it safe for existing data on every tenant database: defaults for new NOT NULL columns,
   `RenameColumn` instead of drop + add, explicit `migrationBuilder.Sql(...)` for backfills.
3. `dotnet build Javshani.sln`.
4. Apply locally by starting the API (migrations run at startup for the catalog and every active tenant)
   or with `dotnet run --project src/Javshani.Api -- tenant migrate`.
   Do not run `dotnet ef database update`: the design-time connection string is not a real tenant database.
5. Commit the migration together with the model change.
