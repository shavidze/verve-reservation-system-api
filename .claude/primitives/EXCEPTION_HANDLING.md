# EXCEPTION_HANDLING

## BusinessException იერარქია

### Exception Types

```csharp
public class BusinessException : Exception
{
    public int StatusCode { get; }
    public BusinessException(string message, int statusCode = 400)
        : base(message) { StatusCode = statusCode; }
}

public class NotFoundException : BusinessException
{
    public NotFoundException(string entity, int id)
        : base($"{entity} ვერ მოიძებნა (ID: {id})", 404) { }
    public NotFoundException(string message)
        : base(message, 404) { }
}

public class ConflictException : BusinessException
{
    public ConflictException(string message) : base(message, 409) { }
}

public class ValidationException : BusinessException
{
    public Dictionary<string, string> Errors { get; }
    public ValidationException(Dictionary<string, string> errors)
        : base("ვალიდაციის შეცდომა", 422) { Errors = errors; }
    public ValidationException(string field, string error)
        : base("ვალიდაციის შეცდომა", 422)
    {
        Errors = new Dictionary<string, string> { { field, error } };
    }
}
```

> **შენიშვნა:** UnauthorizedException და ForbiddenException არ არის - სისტემა No Auth-ია.

### Service-ში გამოყენება

```csharp
var client = await _db.Set<Client>().FindAsync(id)
    ?? throw new NotFoundException("კლიენტი", id);

if (string.IsNullOrWhiteSpace(request.FirstName))
    throw new ValidationException("firstName", "სახელი სავალდებულოა");

if (await _db.Set<Client>().AnyAsync(c => c.Phone == phone))
    throw new ConflictException("ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს");

if (hasTimeConflict)
    throw new ConflictException("არჩეულ დროს უკვე არსებობს ჯავშანი");
```

### ExceptionHandlingMiddleware

```
NotFoundException     → 404 + ApiResponse.Fail("კლიენტი ვერ მოიძებნა (ID: 5)")
ValidationException  → 422 + ApiResponse.Fail("ვალიდაციის შეცდომა", errors)
ConflictException    → 409 + ApiResponse.Fail(message)
BusinessException    → 400 + ApiResponse.Fail(message)
Exception (unknown)  → 500 + ApiResponse.Fail("სერვერის შეცდომა")
```

### არასწორი მაგალითი

```csharp
// არა - try-catch Controller-ში
try { ... } catch (Exception ex) { return BadRequest(ex.Message); }

// არა - null return not found-ის ნაცვლად
if (client == null) return null;

// არა - ინგლისური error messages
throw new NotFoundException("Client not found");

// არა - generic Exception
throw new Exception("Something went wrong");

// არა - Auth exceptions (No Auth სისტემა)
throw new UnauthorizedException();
throw new ForbiddenException();
```

### ქართული Error Messages

- "ვერ მოიძებნა" - not found
- "ვალიდაციის შეცდომა" - validation error
- "სერვერის შეცდომა" - server error
- "უკვე არსებობს" - already exists
- "სავალდებულოა" - required

## როდის გამოვიყენო?

როცა Service-ში error handling ლოგიკას წერ. არასოდეს Controller-ში.
