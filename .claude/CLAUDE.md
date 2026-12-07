# Javshani API

REST API for **Javshani**, a multi-tenant booking platform for several kinds of business
(aesthetics centres, dental clinics, ...): appointments, clients, specialists, services, products,
payments, discounts, reviews, SMS reminders, web push, reports and analytics.
Forked from the single-tenant "Verve" / `tline-reservation-backend`.

- Frontend: separate repo `shavidze/verve-reservation-system` (React SPA).
- User-facing text (error messages, SMS, seeded settings) is **Georgian**. Code, comments, logs
  meant for developers, commits and everything in `.claude/` are English.

## Commands

```bash
dotnet build Javshani.sln                    # must finish with 0 errors; keep warnings at 0
dotnet run --project src/Javshani.Api        # http://localhost:5114, Scalar UI at /scalar/v1 (Development)
dotnet tool restore                          # local dotnet-ef 9.0.0 (dotnet-tools.json)

# Tenant management (admin password from env, never on the command line)
export JAVSHANI_ADMIN_PASSWORD='...'
dotnet run --project src/Javshani.Api -- tenant create --slug sense --name "Dental Clinic Sense" \
  --industry dental --admin admin --host sense.localhost --seed seeds/clinic-sense.json
dotnet run --project src/Javshani.Api -- tenant migrate   # migrate catalog + every tenant database
```

EF migrations: use the `/ef-migration` skill (two DbContexts, two migration folders).
There is no test project; verify with `dotnet build` and by calling the endpoints.

Local configuration lives in `src/Javshani.Api/appsettings.Development.local.json` (git-ignored; see
`appsettings.Development.local.json.example` and `README.md`). Never commit connection strings,
JWT secrets, SMS or web-push keys.

## Stack

.NET 10 / C# 14, ASP.NET Core controllers, EF Core 9 (SQL Server, code-first), JWT bearer read from
the HttpOnly `auth-token` cookie, BCrypt.Net, Serilog (console + `logs/`), Scalar/OpenAPI,
SMS via smsoffice.ge (`SmsOfficeSmsService`), Web Push (`WebPushNotificationService`).
Deploy: Azure App Service + Azure SQL (`infra/main.bicep`, `.github/workflows/deploy.yml`, `infra/README.md`).

## Architecture

```
src/
  Javshani.Api/            Controllers/, Filters/RequiresModuleAttribute.cs,
                           Middleware/ (ExceptionHandling, TenantResolution), Tenancy/TenantCli.cs, Program.cs
  Javshani.Application/    Services/, Interfaces/, DTOs/<Feature>/<Feature>Dtos.cs, Sms/,
                           Tenancy/TenantProvisioner.cs, Configuration/, DependencyInjection.cs
  Javshani.Infrastructure/ Services/ (SMS, web push), BackgroundServices/ (daily workers)
  Javshani.Persistence/    TenantDbContext, CatalogDbContext, Migrations/{Tenant,Catalog}/,
                           TenantCatalog, TenantScopes, DatabaseInitializer, DesignTimeFactories
  Javshani.Domain/         Entities/, Enums/, Platform/Tenant.cs (catalog entities)
  Javshani.Common/         Exceptions/, Models/ (ApiResponse, PagedResult), Tenancy/, Time/TimeZoneHelper.cs
```

Project references: Api -> Application, Infrastructure, Persistence, Common;
Application -> Persistence, Domain, Common; Infrastructure -> Application, Common;
Persistence -> Domain, Common; Domain -> Common.

- Controllers are thin and call one service method. Services hold all logic and validation and use
  `TenantDbContext` directly (no repositories, no Dapper, no stored procedures, no raw SQL).
- Every response is `ApiResponse<T>`; errors are `BusinessException` subclasses translated by
  `ExceptionHandlingMiddleware`.

### Multi-tenancy

- **Catalog database** (`ConnectionStrings:Catalog`, `CatalogDbContext`): tenants, domains, enabled modules.
- **One database per tenant** (`TenantDbContext`), connection string from
  `Tenancy:TenantConnectionTemplate` with `{database}` -> `javshani-<slug>`.
- `TenantResolutionMiddleware` resolves the tenant from the `X-Tenant` header, then the host (catalog
  domains), then the first subdomain, and sets `ITenantContext` before authentication.
  `/openapi`, `/scalar`, `/health` and non-`/api` paths are tenant-free.
- JWTs carry a `tenant` claim; `OnTokenValidated` rejects a token used on another tenant.
- Modules (`Javshani.Common/Tenancy/ModuleKeys.cs`) are toggled per tenant; gate controllers or actions
  with `[RequiresModule(ModuleKeys.X)]` (returns 404 when off). Industry templates
  (`IndustryTemplates.cs`) set default modules and terminology (client/patient, specialist/doctor).
- Background work must run per tenant via `TenantScopes.ForEachTenantAsync(...)`.
- Migrations are applied at startup to the catalog and every active tenant database.

### Auth

Roles `SUPERADMIN` (full access) and `ADMIN`. `[Authorize]` on every controller; role-restricted actions
use `[Authorize(Roles = "SUPERADMIN")]`. `[AllowAnonymous]` only on login/logout, `GET /api/tenant`
and the public review endpoints.

## Conventions

Detailed rules live in `.claude/rules/` and load automatically for matching files:
`csharp-style.md`, `controllers.md`, `services.md`, `dtos.md`, `entities.md`, `date-time.md`,
`multi-tenancy.md`, `sms.md`, `georgian-text.md`, `git.md`, `plans.md`.

## Workflow

- Before committing: `/check` (build, 0 errors, no new warnings).
- After changes touching 3+ files: run the `code-reviewer` agent (or `/review`).
- Schema change: `/ef-migration`. New endpoint: `/new-endpoint`. New tenant module: `/add-module`.
- Approved plans go to `docs/plans/` (see `.claude/rules/plans.md`).
- Changing a DTO or endpoint? Update the frontend's `src/lib/api-client.ts` / `api.ts` in step.

## Skills and agents

| Name | Kind | Use for |
|------|------|---------|
| `/check` | skill (user) | Build and summarise errors/warnings |
| `/review` | skill | Review changes with the `code-reviewer` agent |
| `/new-endpoint` | skill | DTOs, service, DI, controller for a new endpoint |
| `/ef-migration` | skill | Add/remove/list migrations for TenantDbContext or CatalogDbContext |
| `/add-module` | skill | New tenant-toggleable module (backend side) |
| `code-reviewer` | agent | Review C# changes against these conventions |
| `backend-developer` | agent | Delegated implementation of a well-defined backend task |
| `qa-engineer` | agent | Exercise endpoints, with safe test-data cleanup |
| `architect` | agent | Schema, module, tenancy and breaking-change decisions |
| `docs-explorer` | agent | Look up current .NET / EF Core / library docs |
