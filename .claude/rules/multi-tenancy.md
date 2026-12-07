---
paths:
  - "src/**/*.cs"
---

# Multi-tenancy

- Request code never chooses a database: `TenantDbContext` is built from `ITenantContext.Required`,
  which `TenantResolutionMiddleware` sets from `X-Tenant`, the host, or the subdomain. Do not inject
  `CatalogDbContext` into feature services; tenant metadata comes from `ITenantContext` / `ITenantCatalog`.
- Background or startup work has no request: iterate tenants with
  `TenantScopes.ForEachTenantAsync(scopeFactory, logger, async (scope, tenant) => ..., requiredModule: ModuleKeys.X)`
  and resolve services from that `scope`. One failing tenant must not stop the others (already handled there).
- Optional features are modules: add the key to `src/Javshani.Common/Tenancy/ModuleKeys.cs` (and `All`), gate
  endpoints with `[RequiresModule(ModuleKeys.X)]`, pass `requiredModule` in background jobs, and decide
  the default per industry in `IndustryTemplates.cs`. The frontend `MODULES` must use the same key.
  See the `add-module` skill.
- Per-tenant configuration (SMS templates, clinic name, working hours, toggles) is stored in the
  tenant's `Setting` table; defaults are seeded by `TenantProvisioner`. Never hard-code a business
  name, address or phone number.
- Industry wording (client/patient, specialist/doctor, service/procedure) comes from tenant
  terminology; keep server messages neutral where possible.
- JWTs are tenant-bound (`tenant` claim checked in `Program.cs`). Never accept a tenant id from the
  request body or query for authorisation.
- Caches keyed by tenant data must include the tenant slug in the key.
