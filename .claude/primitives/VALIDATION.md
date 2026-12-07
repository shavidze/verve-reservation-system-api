# VALIDATION

## Service-Layer Validation

### პრინციპი

ვალიდაცია მხოლოდ **Service layer-ში** (Application პროექტი). არასოდეს Controller-ში.

### ვალიდაციის თანმიმდევრობა

1. **Required** - სავალდებულო ველები
2. **Format** - ფორმატის შემოწმება (ტელეფონი, ფასი)
3. **Reference** - FK references (Client/Service exists)
4. **Business** - ბიზნეს ლოგიკა (time conflicts)
5. **Uniqueness** - უნიკალურობა (phone number)

### სწორი მაგალითი

```csharp
public async Task<ClientDto> CreateClientAsync(CreateClientRequest request)
{
    // 1. Required
    if (string.IsNullOrWhiteSpace(request.FirstName))
        throw new ValidationException("firstName", "სახელი სავალდებულოა");

    if (string.IsNullOrWhiteSpace(request.Phone))
        throw new ValidationException("phone", "ტელეფონი სავალდებულოა");

    // 5. Uniqueness
    var exists = await _db.Set<Client>().AnyAsync(c => c.Phone == request.Phone);
    if (exists)
        throw new ConflictException("ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს");
}

public async Task<AppointmentDto> CreateAppointmentAsync(CreateAppointmentRequest request)
{
    // 3. Reference
    var client = await _db.Set<Client>().FindAsync(request.ClientId)
        ?? throw new NotFoundException("კლიენტი", request.ClientId);

    var service = await _db.Set<Service>().FindAsync(request.ServiceId)
        ?? throw new NotFoundException("სერვისი", request.ServiceId);

    // 4. Business - time conflict
    var endTime = request.StartTime.AddMinutes(service.Duration);
    var hasConflict = await _db.Set<Appointment>().AnyAsync(a =>
        a.Status == AppointmentStatus.Scheduled &&
        a.StartTime < endTime &&
        a.EndTime > request.StartTime);

    if (hasConflict)
        throw new ConflictException("არჩეულ დროს უკვე არსებობს ჯავშანი");
}
```

### Update Request ვალიდაცია

```csharp
// მხოლოდ მოწოდებული ველების ვალიდაცია
if (request.Duration.HasValue && request.Duration.Value <= 0)
    throw new ValidationException("duration", "ხანგრძლივობა უნდა იყოს დადებითი");

if (request.Price.HasValue && request.Price.Value < 0)
    throw new ValidationException("price", "ფასი არ შეიძლება იყოს უარყოფითი");
```

### ქართული ვალიდაციის მესიჯები

| ველი | მესიჯი |
|------|--------|
| firstName | "სახელი სავალდებულოა" |
| phone | "ტელეფონი სავალდებულოა" |
| phone (format) | "ტელეფონის ფორმატი არასწორია" |
| phone (unique) | "ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს" |
| name (service) | "სერვისის სახელი სავალდებულოა" |
| duration | "ხანგრძლივობა უნდა იყოს დადებითი" |
| price | "ფასი არ შეიძლება იყოს უარყოფითი" |
| startTime | "ჯავშნის დრო სავალდებულოა" |
| conflict | "არჩეულ დროს უკვე არსებობს ჯავშანი" |

### არასწორი მაგალითი

```csharp
// არა - DataAnnotations
public record CreateClientRequest
{
    [Required] public string FirstName { get; set; }  // არა!
}

// არა - FluentValidation
public class ClientValidator : AbstractValidator<CreateClientRequest> { }

// არა - Controller-ში ვალიდაცია
[HttpPost]
public async Task<ActionResult> Create(CreateClientRequest request)
{
    if (string.IsNullOrEmpty(request.FirstName))
        return BadRequest("Name required");  // არა! Service-ში!
}

// არა - ინგლისური messages
throw new ValidationException("phone", "Phone is required");
```

## როდის გამოვიყენო?

როცა Service-ში input validation-ს წერ.
