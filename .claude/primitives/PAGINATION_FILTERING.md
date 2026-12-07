# PAGINATION_FILTERING

## PagedResult + EF Core Pagination

### PagedResult<T>

```csharp
public class PagedResult<T>
{
    public List<T> Items { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasNextPage => Page < TotalPages;
    public bool HasPreviousPage => Page > 1;
}
```

### FilterRequest Pattern

```csharp
public record AppointmentFilterRequest(
    int Page = 1,
    int PageSize = 20,
    DateTime? StartDate = null,
    DateTime? EndDate = null,
    int? ClientId = null,
    string? Status = null
);
```

### EF Core Pagination

```csharp
public async Task<PagedResult<AppointmentDto>> GetAppointmentsAsync(AppointmentFilterRequest filter)
{
    var query = _db.Appointment.AsNoTracking().AsQueryable();

    if (filter.StartDate.HasValue)
        query = query.Where(a => a.StartTime >= filter.StartDate.Value);
    if (filter.EndDate.HasValue)
        query = query.Where(a => a.StartTime <= filter.EndDate.Value);
    if (filter.ClientId.HasValue)
        query = query.Where(a => a.ClientId == filter.ClientId.Value);

    if (!string.IsNullOrWhiteSpace(filter.Status)
        && Enum.TryParse<AppointmentStatus>(filter.Status, true, out var status))
    {
        query = query.Where(a => a.Status == status);
    }

    var totalCount = await query.CountAsync();

    var items = await query
        .OrderByDescending(a => a.CreatedAt)
        .Skip((filter.Page - 1) * filter.PageSize)
        .Take(filter.PageSize)
        .Select(a => new AppointmentDto
        {
            Id = a.Id,
            ClientName = a.Client.FirstName + " " + a.Client.LastName,
            ServiceName = a.Service.Name,
            // ...
        })
        .ToListAsync();

    return new PagedResult<AppointmentDto>
    {
        Items = items,
        TotalCount = totalCount,
        Page = filter.Page,
        PageSize = filter.PageSize
    };
}
```

### Search (LIKE) ფილტრი

```csharp
if (!string.IsNullOrWhiteSpace(filter.Search))
{
    var s = filter.Search;
    query = query.Where(c =>
        EF.Functions.Like(c.FirstName, $"%{s}%") ||
        EF.Functions.Like(c.LastName, $"%{s}%") ||
        EF.Functions.Like(c.Phone, $"%{s}%"));
}
```

### Controller

```csharp
[HttpGet]
public async Task<ActionResult<ApiResponse<PagedResult<AppointmentDto>>>> GetAppointments(
    [FromQuery] AppointmentFilterRequest filter)
    => OkResponse(await _appointmentService.GetAppointmentsAsync(filter));
```

## ყურადღება

- `Count()` და `Skip/Take` **ერთსა და იმავე query**-ზე — ფილტრები ადრე უნდა იყოს გამოყენებული
- `AsNoTracking` უნდა იყოს ყველა read-only query-ზე
- `Select` projection-ით — მხოლოდ საჭირო ველები წამოვა SQL-ით
- Enum filtering-სთვის გამოიყენე `Enum.TryParse(..., true, out var)` (case-insensitive)

## როდის გამოვიყენო?

როცა pagination ან filtering ფუნქციონალს ქმნი.
