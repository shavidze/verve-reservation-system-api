---
name: new-endpoint
description: Build a new API endpoint or CRUD resource in the Javshani API - DTOs, entity and migration if needed, service interface and implementation, DI registration, controller with auth and module gating. Use when adding endpoints.
argument-hint: "<Feature> - <what it does>"
---

Build: $ARGUMENTS

Templates for each file are in [templates.md](templates.md). The matching rules
(`controllers.md`, `services.md`, `dtos.md`, `entities.md`) load automatically when you open the files.

## Steps

1. **DTOs**: `src/Javshani.Application/DTOs/<Feature>/<Feature>Dtos.cs` - `<Feature>Dto`,
   `<Feature>DetailDto` (optional), `Create<Feature>Request`, `Update<Feature>Request` (nullable fields),
   `<Feature>FilterRequest` (paging).
2. **Entity** (only if new): `src/Javshani.Domain/Entities/<Feature>.cs` inheriting `BaseEntity`;
   `DbSet<<Feature>> <Feature>` plus configuration in `TenantDbContext.OnModelCreating`; then
   `/ef-migration tenant Add<Feature>`.
3. **Interface**: `src/Javshani.Application/Interfaces/I<Feature>Service.cs`.
4. **Service**: `src/Javshani.Application/Services/<Feature>Service.cs` - `TenantDbContext` + logger,
   `AsNoTracking` projections for reads, validation with Georgian messages, `BusinessException`s.
5. **DI**: `services.AddScoped<I<Feature>Service, <Feature>Service>();` in
   `src/Javshani.Application/DependencyInjection.cs`.
6. **Controller**: `src/Javshani.Api/Controllers/<Features>Controller.cs` - inherits `BaseApiController`,
   `[Route("api/<features>")]`, `[Authorize]`, `[Authorize(Roles = "SUPERADMIN")]` on admin-only
   actions, `[RequiresModule(ModuleKeys.X)]` if it belongs to a module.
7. **Verify**: `dotnet build Javshani.sln`; with the API running, call the endpoints in Scalar
   (`/scalar/v1`) or with curl (send `X-Tenant`).
8. **Frontend impact**: list the new DTOs/endpoints the SPA must add to `src/lib/api-client.ts` / `api.ts`.

## Checklist

- [ ] DTOs (request records, response classes/records), no validation attributes
- [ ] Entity + DbSet + configuration + migration (if new)
- [ ] Interface + service (EF only, `AsNoTracking`, projections, Georgian errors, `CreatedAt`/`UpdatedAt`)
- [ ] DI registration
- [ ] Controller: thin, `ApiResponse<T>`, `[Authorize]`, roles, `[RequiresModule]` if needed
- [ ] Build clean; endpoints exercised
