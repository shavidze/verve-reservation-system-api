# EF_DATA_ACCESS

## EF Core Data Access Pattern

Javshani იყენებს **მხოლოდ Entity Framework Core**-ს. არ არსებობს Dapper, არ არსებობს Stored Procedures, არ არის Repository ფენა — service-ები პირდაპირ მუშაობენ `TenantDbContext`-თან.

### Service კონსტრუქტორი

```csharp
public class ClientService : IClientService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<ClientService> _logger;

    public ClientService(TenantDbContext db, ILogger<ClientService> logger)
    {
        _db = db;
        _logger = logger;
    }
}
```

**მნიშვნელოვანი:** ვიყენებთ კონკრეტულ `TenantDbContext`-ს, არა base `DbContext`-ს.

---

## ძირითადი წესები

### Reads (ყოველთვის `AsNoTracking`)
```csharp
var clients = await _db.Client.AsNoTracking()
    .Where(c => c.IsActive)
    .OrderBy(c => c.CreatedAt)
    .ToListAsync();
```

### Projection ვიდრე Entity
DTO-ს რომ დააბრუნოთ, გამოიყენეთ `Select` რათა მხოლოდ საჭირო ველები წამოვა SQL-ით:

```csharp
return await _db.Client.AsNoTracking()
    .Select(c => new ClientDto
    {
        Id = c.Id,
        FirstName = c.FirstName,
        // ...
    })
    .ToListAsync();
```

### Pagination
```csharp
var totalCount = await query.CountAsync();
var items = await query
    .OrderByDescending(x => x.CreatedAt)
    .Skip((page - 1) * pageSize)
    .Take(pageSize)
    .ToListAsync();
```

### Joins navigation property-ით (Include არ ვიყენებთ projection-თან ერთად)
```csharp
// კარგი - projection კითხავს მხოლოდ საჭიროს
.Select(a => new AppointmentDto
{
    ClientName = a.Client.FirstName + " " + a.Client.LastName,
    SpecialistName = a.Specialist != null ? a.Specialist.Name : null,
    ...
})
```

```csharp
// Update-სთვის Include ნორმალურია (entity tracking-ისთვის)
var appointment = await _db.Appointment
    .Include(a => a.Client)
    .Include(a => a.Service)
    .FirstOrDefaultAsync(a => a.Id == id);
```

### Search/Filter (LIKE)
```csharp
query = query.Where(c => EF.Functions.Like(c.Phone, $"%{search}%"));
```

### Enum filtering
```csharp
if (Enum.TryParse<AppointmentStatus>(filter.Status, true, out var status))
    query = query.Where(a => a.Status == status);
```

---

## DbSet სახელები

`TenantDbContext`-ში DbSet-ები სინგულარულია (`Client`, `Appointment`, `Service`...). გამოიძახე პირდაპირ:

```csharp
_db.Client.Where(...)
_db.Appointment.Include(...)
_db.SpecialistService.Where(ss => ss.SpecialistId == id)
```

---

## SaveChanges

```csharp
_db.Client.Add(client);
await _db.SaveChangesAsync();

// Update
client.FirstName = request.FirstName;
client.UpdatedAt = DateTime.UtcNow;
await _db.SaveChangesAsync();

// Delete
_db.Client.Remove(client);
await _db.SaveChangesAsync();
```

`UpdatedAt = DateTime.UtcNow` ხელით უნდა დააყენო Update-ის დროს.

---

## Migrations

```bash
dotnet ef migrations add <Name> \
  --project src/Javshani.Persistence \
  --startup-project src/Javshani.Api

dotnet ef database update \
  --project src/Javshani.Persistence \
  --startup-project src/Javshani.Api
```

---

## ყურადღება

- `AsNoTracking` = **read-only** (DTO-ზე mapping); ნუ გამოიყენებ Update-სთვის
- სქემა DbContext-ში — `OnModelCreating` (FK, indexes, decimal precision, enum-to-string)
- Decimal columns: `entity.Property(e => e.Price).HasColumnType("decimal(10,2)")`
- Enum-as-string: `entity.Property(e => e.Status).HasConversion<string>()`
- DateTime ყოველთვის UTC-ად ინახება; ფრონტენდი აკეთებს Asia/Tbilisi კონვერტაციას
