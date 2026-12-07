# TLine Reservation Backend - Claude Instructions

## Project Overview

**პროექტი:** Javshani — ჯავშნის პლატფორმა რამდენიმე ბიზნესისთვის (ესთეტიკა, სტომატოლოგია...), ბექენდი
**Multi-tenant:** კატალოგის ბაზა (`CatalogDbContext`) + თითო ორგანიზაციას საკუთარი ბაზა (`TenantDbContext`).
ორგანიზაცია დგინდება `X-Tenant` header-ით ან დომენით (`TenantResolutionMiddleware`); მოდულები `[RequiresModule]`-ით.
ახალი ორგანიზაცია: `dotnet run --project src/Javshani.Api -- tenant create ...` (იხ. `Api/Tenancy/TenantCli.cs`).
მიგრაციები: `--context TenantDbContext --output-dir Migrations/Tenant` ან `--context CatalogDbContext --output-dir Migrations/Catalog`.
**Type:** .NET 10 Web API + MSSQL Server
**Architecture:** Entity Framework Core (writes + reads, LINQ queries, code-first migrations)
**Purpose:** REST API ესთეტიკური ცენტრის ჯავშნის მართვისთვის
**Auth:** JWT (HttpOnly cookie `auth-token`), 2 როლი: SUPERADMIN, ADMIN
**Timezone:** Asia/Tbilisi (UTC+4)

---

## Tech Stack

| Layer | Technology |
|-------|------------|
| Runtime | .NET 10 (target net10.0) |
| Framework | ASP.NET Core 10 (Web API) |
| ORM | Entity Framework Core 9 (writes + reads, LINQ) |
| Migrations | EF Core code-first (`dotnet ef migrations`) |
| Database | Microsoft SQL Server |
| Auth | JWT Bearer + BCrypt.Net password hashing |
| Logging | Serilog 9.0 (Console + File) |
| SMS | Twilio 7.7.1 |
| API Docs | Scalar (OpenAPI) |
| Serialization | System.Text.Json |
| Language | C# 14 / .NET 10 |

---

## Project Structure

```
Javshani.sln
src/
├── Javshani.Api/                     # Web API Layer
│   ├── Controllers/
│   │   ├── BaseApiController.cs              # აბსტრაქტული base controller
│   │   ├── AuthController.cs                 # api/auth - login/logout/me
│   │   ├── ClientsController.cs              # api/clients - CRUD + phone search
│   │   ├── ServicesController.cs             # api/services - CRUD + products by service
│   │   ├── SpecialistsController.cs          # api/specialists - CRUD
│   │   ├── AppointmentsController.cs         # api/appointments - CRUD + calendar
│   │   ├── ProductsController.cs             # api/products - CRUD + stock
│   │   ├── PaymentsController.cs             # api/payments - mark paid (single/batch)
│   │   ├── ReportsController.cs              # api/reports - revenue, appointments, products
│   │   ├── SmsController.cs                  # api/sms - queue status + process
│   │   └── SettingsController.cs             # api/settings - GET/PUT
│   ├── Middleware/
│   │   └── ExceptionHandlingMiddleware.cs    # გლობალური exception handler
│   └── Program.cs                            # App startup + DI + JWT config
│
├── Javshani.Application/             # Business Logic Layer
│   ├── Interfaces/
│   │   ├── IAuthService.cs
│   │   ├── IClientService.cs
│   │   ├── IServiceService.cs
│   │   ├── ISpecialistService.cs
│   │   ├── IAppointmentService.cs
│   │   ├── IProductService.cs
│   │   ├── IPaymentService.cs
│   │   ├── IReportService.cs
│   │   ├── ISmsService.cs
│   │   └── ISettingService.cs
│   ├── Services/
│   │   ├── AuthService.cs
│   │   ├── ClientService.cs
│   │   ├── ServiceService.cs
│   │   ├── SpecialistServiceImpl.cs
│   │   ├── AppointmentService.cs
│   │   ├── ProductService.cs
│   │   ├── PaymentService.cs
│   │   ├── ReportService.cs
│   │   └── SettingService.cs
│   ├── DTOs/
│   │   ├── Auth/AuthDtos.cs
│   │   ├── Clients/ClientDtos.cs
│   │   ├── Services/ServiceDtos.cs
│   │   ├── Specialists/SpecialistDtos.cs
│   │   ├── Appointments/AppointmentDtos.cs
│   │   ├── Products/ProductDtos.cs
│   │   ├── Payments/PaymentDtos.cs
│   │   ├── Reports/ReportDtos.cs
│   │   ├── Sms/SmsDtos.cs
│   │   └── Settings/SettingDtos.cs
│   ├── Configuration/
│   │   └── TwilioSettings.cs
│   └── DependencyInjection.cs
│
├── Javshani.Domain/                  # Domain Entities
│   ├── Entities/
│   │   ├── BaseEntity.cs                     # Id, CreatedAt, UpdatedAt
│   │   ├── User.cs                           # Username, PasswordHash, Role
│   │   ├── Client.cs
│   │   ├── Service.cs
│   │   ├── Specialist.cs
│   │   ├── SpecialistService.cs              # Junction: Specialist ↔ Service
│   │   ├── Appointment.cs
│   │   ├── AppointmentServiceEntity.cs       # Junction: Appointment ↔ Service
│   │   ├── AppointmentServiceProduct.cs      # Junction: AppointmentService ↔ Product
│   │   ├── Product.cs
│   │   ├── ServiceProduct.cs                 # Junction: Service ↔ Product
│   │   ├── SmsReminder.cs
│   │   └── Setting.cs                        # Key/Value (არ იყენებს BaseEntity-ს)
│   └── Enums/
│       ├── AppointmentStatus.cs              # Scheduled, Completed, Cancelled, NoShow
│       ├── PaymentMethod.cs                  # Cash, Card
│       ├── UserRole.cs                       # SuperAdmin, Admin
│       ├── ReminderType.cs                   # DayBefore, HoursBefore
│       └── ReminderStatus.cs                 # Pending, Queued, Sent, Failed, Cancelled
│
├── Javshani.Infrastructure/          # External Services
│   ├── Services/
│   │   └── TwilioSmsService.cs
│   └── DependencyInjection.cs
│
├── Javshani.Persistence/             # Data Access (EF Core)
│   ├── TenantDbContext.cs          # EF Core DbContext + ModelBuilder config
│   ├── Migrations/                           # `dotnet ef migrations add ...`
│   └── DependencyInjection.cs
│
└── Javshani.Common/                  # Shared
    ├── Exceptions/
    │   └── BusinessException.cs              # NotFoundException, ValidationException, ConflictException
    └── Models/
        ├── ApiResponse.cs                    # Ok/Fail wrapper
        └── PagedResult.cs                    # Paginated results
```

---

## Database Approach

- **EF Core code-first** — სქემა `TenantDbContext.OnModelCreating`-ში
- **Migrations** — `src/Javshani.Persistence/Migrations/`
- **Writes & Reads** — ორივე EF-ით (LINQ + `SaveChangesAsync`); არ არსებობს Dapper/SP
- **DbContext injection** — service-ები იღებენ `TenantDbContext`-ს პირდაპირ (არა ბაზის `DbContext`-ს)
- **Table names** — singular (Client, Service, Appointment)

### Migration Commands

```bash
dotnet ef migrations add <Name> \
  --project src/Javshani.Persistence \
  --startup-project src/Javshani.Api

dotnet ef database update \
  --project src/Javshani.Persistence \
  --startup-project src/Javshani.Api
```

---

## Auth

- JWT token stored in HttpOnly cookie `auth-token`
- Backend reads cookie via `OnMessageReceived` event in JwtBearerEvents
- Login: POST `/api/auth/login` → sets cookie
- Logout: POST `/api/auth/logout` → deletes cookie
- Me: GET `/api/auth/me` → current user info
- Password hashing: BCrypt.Net
- 2 roles: `SUPERADMIN` (full access), `ADMIN` (limited)
- `[Authorize]` on all controllers, `[AllowAnonymous]` on login

---

## Controllers (10)

| Controller | Route | აღწერა |
|------------|-------|--------|
| `AuthController` | `api/auth` | POST login, POST logout, GET me |
| `ClientsController` | `api/clients` | GET list, GET {id}, POST, PUT {id}, DELETE {id}, GET search?phone= |
| `ServicesController` | `api/services` | GET list?activeOnly=, GET {id}, POST, PUT {id}, DELETE {id}, GET {id}/products |
| `SpecialistsController` | `api/specialists` | GET list, GET {id}, POST, PUT {id}, DELETE {id} |
| `AppointmentsController` | `api/appointments` | GET list, GET {id}, POST, PUT {id}, DELETE {id}, GET calendar?startDate=&endDate= |
| `ProductsController` | `api/products` | GET list, GET {id}, POST, PUT {id}, DELETE {id} |
| `PaymentsController` | `api/payments` | POST mark-paid (single), POST batch-mark-paid |
| `ReportsController` | `api/reports` | GET revenue, GET appointments, GET products |
| `SmsController` | `api/sms` | GET status, POST process |
| `SettingsController` | `api/settings` | GET all, GET {key}, PUT {key} |

---

## Quick Commands

```bash
# Build
dotnet build

# Run
dotnet run --project src/Javshani.Api

# Run with watch
dotnet watch run --project src/Javshani.Api

# API URL
http://localhost:5114

# Scalar API Reference
http://localhost:5114/scalar/v1
```

---

## Exception Hierarchy

```
BusinessException (base, 400)
├── NotFoundException (404) - "კლიენტი ვერ მოიძებნა (ID: 5)"
├── ValidationException (422) - Dictionary<string, string> Errors
└── ConflictException (409) - "ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს"
```

---

## Primitives

| Primitive | აღწერა |
|-----------|--------|
| `CSHARP_STYLE.md` | C# კოდის სტილი და კონვენციები |
| `MINIMAL_CONTROLLER.md` | მინიმალური კონტროლერის პატერნი |
| `EF_DATA_ACCESS.md` | EF Core LINQ პატერნები (queries, AsNoTracking, Include, projections) |
| `API_RESPONSE.md` | ApiResponse<T> wrapper პატერნი |
| `EXCEPTION_HANDLING.md` | BusinessException იერარქია |
| `DTO_CONVENTIONS.md` | Record DTOs კონვენციები |
| `ENTITY_CONVENTIONS.md` | BaseEntity და Domain entities |
| `PAGINATION_FILTERING.md` | PagedResult + EF pagination (Skip/Take) |
| `VALIDATION.md` | Service-layer validation |
| `GIT_RULES.md` | Git workflow და commit სტილი |
| `GEORGIAN_DOCS.md` | ქართული UI სტანდარტი |
| `SMS_PATTERNS.md` | Twilio SMS + queue + templates |
| `DATE_TIME.md` | Asia/Tbilisi timezone handling |
| `TASK_ANALYZER.md` | ამოცანის ანალიზი და primitive mapping |

## Compositions

| Composition | აღწერა |
|-------------|--------|
| `new-api-endpoint.md` | ახალი API ენდფოინთის სრული workflow |

## Agents

| Agent | აღწერა |
|-------|--------|
| `code-reviewer.md` | C# კოდის სრული review |
| `docs-explorer.md` | .NET/EF Core/Twilio დოკუმენტაციის lookup |

## Commands

| Command | აღწერა |
|---------|--------|
| `/check` | Build + warnings check |
| `/review` | კოდის review code-reviewer agent-ით |

## Auto-Load Templates

**Controller-ის შექმნამდე** - წაიკითხე `.claude/prompts/new-controller.md`
**Service-ის შექმნამდე** - წაიკითხე `.claude/prompts/new-service.md`
**DTO-ს შექმნამდე** - წაიკითხე `.claude/prompts/new-dto.md`
