---
name: add-module
description: Add a new tenant-toggleable module (e.g. waitlist, online booking) or put an existing feature behind one - module key, endpoint gating, background jobs, industry defaults, frontend key. Use when a feature should only exist for tenants that enable it.
argument-hint: "<module-key> - <feature>"
---

Module to add or wire: $ARGUMENTS

Core features (calendar, clients, specialists, services, payments, SMS, analytics) are always on and
are not modules.

## Steps

1. **Key**: add a kebab-case constant to `src/Javshani.Common/Tenancy/ModuleKeys.cs` and to its `All`
   list (e.g. `public const string Waitlist = "waitlist";`). Reuse an existing key if it already exists.
2. **Defaults**: decide per industry in `src/Javshani.Common/Tenancy/IndustryTemplates.cs`
   (`DefaultModules` of `Aesthetics` / `Dental`). Templates only apply to new tenants; existing tenants
   get the module by inserting a `TenantModule` row in the catalog database.
3. **Endpoints**: put `[RequiresModule(ModuleKeys.X)]` on the controller (or on the specific actions)
   in addition to `[Authorize]`. Public endpoints of the module need it too.
4. **Data**: new entities go in the tenant database (`TenantDbContext`) and need a migration
   (`/ef-migration tenant Add<X>`). The tables exist for every tenant even if the module is off; that
   is fine.
5. **Side effects**: background jobs pass `requiredModule: ModuleKeys.X` to
   `TenantScopes.ForEachTenantAsync`. Hooks inside core services (e.g. appointment creation) check
   `ITenantContext.Required.HasModule(ModuleKeys.X)` before doing module work.
6. **Terminology**: if the module introduces an industry-dependent noun, add it to both templates'
   terminology.
7. **Frontend**: the SPA needs the same key in `MODULES` (`src/lib/tenant.ts`), a `RequireModule`
   route and nav gating (its own `add-module` skill). Mention this in your report.
8. `dotnet build Javshani.sln`, then test with the module on and off (off -> 404
   "ეს ფუნქცია ჩართული არ არის").

## Checklist

- [ ] `ModuleKeys` constant + `All`
- [ ] Industry template defaults decided
- [ ] `[RequiresModule]` on every endpoint of the module
- [ ] Background jobs / core hooks check the module
- [ ] Migration for new tables
- [ ] Frontend key and gating listed as follow-up
