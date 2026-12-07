# New API Endpoint - Composition

## აღწერა

ახალი API ენდფოინთის სრული workflow TLine Reservation Backend-ისთვის (EF Core only).

**ავტორიზაცია**: ყველა controller-ზე `[Authorize]`. `[AllowAnonymous]` მხოლოდ login-ზე.

## Workflow Steps

### Step 1: DTOs (`Application/DTOs/{Feature}/{Feature}Dtos.cs`)

**Primitive:** `DTO_CONVENTIONS.md`

1. შექმენი `{Feature}Dto` record (list view)
2. შექმენი `{Feature}DetailDto` record (detail view, optional)
3. შექმენი `Create{Feature}Request` record
4. შექმენი `Update{Feature}Request` record (nullable fields)
5. შექმენი `{Feature}FilterRequest` record (pagination, optional)

### Step 2: Entity (`Domain/Entities/{Feature}.cs`) — თუ ახალი entity

**Primitive:** `ENTITY_CONVENTIONS.md`

1. შექმენი entity class (BaseEntity-დან თუ საჭიროა)
2. დაამატე properties + navigation properties
3. დაამატე `DbSet<{Feature}>` `TenantDbContext`-ში
4. დააკონფიგურირე `OnModelCreating`-ში: indexes, FK, decimal precision, enum-as-string
5. შექმენი EF migration:
   ```bash
   dotnet ef migrations add Add{Feature} \
     --project src/Javshani.Persistence \
     --startup-project src/Javshani.Api
   ```

### Step 3: Interface (`Application/Interfaces/I{Feature}Service.cs`)

```csharp
namespace Javshani.Application.Interfaces;

public interface I{Feature}Service
{
    Task<PagedResult<{Feature}Dto>> GetAllAsync({Feature}FilterRequest filter);
    Task<{Feature}DetailDto> GetByIdAsync(int id);
    Task<{Feature}Dto> CreateAsync(Create{Feature}Request request);
    Task<{Feature}Dto> UpdateAsync(int id, Update{Feature}Request request);
    Task DeleteAsync(int id);
}
```

### Step 4: Service (`Application/Services/{Feature}Service.cs`)

**Primitives:** `EF_DATA_ACCESS.md`, `VALIDATION.md`, `EXCEPTION_HANDLING.md`, `PAGINATION_FILTERING.md`

1. Inject `TenantDbContext` + `ILogger<{Feature}Service>`
2. Reads — `AsNoTracking` + `Select` projection
3. Writes — `Find` → mutate → `SaveChangesAsync`
4. Validation service-ში (ქართული შეცდომები)

გამოიყენე template: `.claude/prompts/new-service.md`

### Step 5: DI Registration (`Application/DependencyInjection.cs`)

```csharp
services.AddScoped<I{Feature}Service, {Feature}Service>();
```

### Step 6: Controller (`Api/Controllers/{Feature}Controller.cs`)

**Primitive:** `MINIMAL_CONTROLLER.md`

1. Extend `BaseApiController`
2. Inject `I{Feature}Service`
3. CRUD endpoints, expression-bodied methods
4. `ApiResponse<T>` wrapping
5. `[Authorize]` controller-ზე (default-ად ყველა action)
6. SUPERADMIN-only action-ზე — `[Authorize(Roles = "SUPERADMIN")]`

### Step 7: Test

1. `dotnet build` — 0 errors
2. Scalar UI (`/scalar/v1`) → endpoints
3. CRUD flow

## Checklist

- [ ] DTOs created (record types)
- [ ] Entity created (if new) + DbSet + ModelBuilder config
- [ ] EF migration generated
- [ ] Interface created
- [ ] Service implemented (EF only — `TenantDbContext`, `AsNoTracking`, projections)
- [ ] Validation added (Georgian messages)
- [ ] DI registered
- [ ] Controller created (`[Authorize]`)
- [ ] Build succeeds
- [ ] Endpoints work in Scalar

## როდის გამოვიყენო?

როცა ახალ API ენდფოინთს ქმნი (CRUD ან ცალკეული endpoint).
