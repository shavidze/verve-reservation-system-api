---
paths:
  - "src/Javshani.Application/**/*.cs"
  - "src/Javshani.Infrastructure/**/*.cs"
---

# Services: data access, validation, errors

## Data access (EF Core only)

- Inject `TenantDbContext` (concrete type, not `DbContext`) and `ILogger<T>`. No repositories,
  Dapper, stored procedures or raw SQL. Use the singular DbSets: `_db.Client`, `_db.Appointment`,
  `_db.SpecialistService`, ... (not `_db.Set<T>()`).
- Reads: `AsNoTracking()` + `Select(...)` projection into the DTO; no `Include` in projections.
- Writes: load tracked (`FindAsync` / `FirstOrDefaultAsync`, `Include` if needed) -> mutate ->
  `SaveChangesAsync()`. Set `CreatedAt = DateTime.UtcNow` on insert and `UpdatedAt = DateTime.UtcNow`
  on update yourself (no interceptor does it).
- Pagination: apply filters, `CountAsync()`, then `OrderBy...Skip((page - 1) * pageSize).Take(pageSize)`
  on the same query; return `PagedResult<T>`. Defaults `Page = 1`, `PageSize = 20`.
- Search: `EF.Functions.Like(c.Phone, $"%{s}%")`. Enum filters:
  `Enum.TryParse<AppointmentStatus>(filter.Status, true, out var status)`.
- Watch for N+1 queries: project in one query instead of looping with awaits.
- Register every service in `Application/DependencyInjection.cs` (`AddScoped<IX, X>()`), infrastructure
  services in `Infrastructure/DependencyInjection.cs`.

## Validation

Validate in the service only (no DataAnnotations, no FluentValidation, nothing in controllers), in this
order: required -> format -> referenced entities exist -> business rules (time conflicts) -> uniqueness.
For updates validate only the fields that were supplied (nullable request properties).

## Exceptions (`Javshani.Common.Exceptions`)

| Exception | Status | Example |
|-----------|--------|---------|
| `ValidationException(field, message)` or `(Dictionary<string,string>)` | 422 | `new ValidationException("phone", "ტელეფონი სავალდებულოა")` |
| `NotFoundException(entityKa, id)` or `(message)` | 404 | `new NotFoundException("კლიენტი", id)` -> "კლიენტი ვერ მოიძებნა (ID: 5)" |
| `ConflictException(message)` | 409 | "ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს", "არჩეულ დროს უკვე არსებობს ჯავშანი" |
| `UnauthorizedException` / `ForbiddenException` | 401 / 403 | default Georgian messages |
| `BusinessException(message, status = 400)` | 400 | other expected failures |

Unknown exceptions become 500 "სერვერის შეცდომა". Never throw `Exception`, never return `null` for
"not found", never write English user-facing messages.

```csharp
var client = await _db.Client.FindAsync(id)
    ?? throw new NotFoundException("კლიენტი", id);

if (string.IsNullOrWhiteSpace(request.FirstName))
    throw new ValidationException("firstName", "სახელი სავალდებულოა");

if (await _db.Client.AnyAsync(c => c.Phone == request.Phone && c.Id != id))
    throw new ConflictException("ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს");
```

## Appointments

Check time conflicts for the specialist before saving; keep status transitions valid
(Scheduled -> Completed / Cancelled / NoShow); record changes in `AppointmentHistory`; enqueue SMS
reminders on create and cancel pending ones on cancel/reschedule via `ISmsReminderEnqueuer`.
