# Georgian UI Standard - TLine Reservation Backend

## პრინციპი

User-facing ტექსტი ქართულად, კოდი და technical ტერმინები ინგლისურად.

## სად ქართულად

### Error Messages (ValidationException, NotFoundException, ConflictException)

```csharp
throw new NotFoundException("კლიენტი", id);         // "კლიენტი ვერ მოიძებნა (ID: 5)"
throw new ValidationException("phone", "ტელეფონი სავალდებულოა");
throw new ConflictException("ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს");
throw new ConflictException("ამ დროს უკვე არის ჯავშანი");
```

### Success Messages

```csharp
return OkResponse(true, "კლიენტი წაიშალა");
return OkResponse(true, "ჯავშანი წაიშალა");
return OkResponse(true, "სერვისი წაიშალა");
return OkResponse(true, "შეხსენება დამუშავდა");
```

### SMS Templates

```
გამარჯობა {FirstName}! შეგახსენებთ, რომ ხვალ {Time} საათზე გაქვთ ვიზიტი TLine-ში. მისამართი: ვახუშტის ქუჩა 10.
```

### Log Messages (Serilog)

```csharp
_logger.LogInformation("კლიენტი შეიქმნა: {ClientId}", client.Id);
```

## სად ინგლისურად

### კოდი

```csharp
// Class names, method names, variables - English
public class ClientService : IClientService
public async Task<ClientDto> CreateClientAsync(CreateClientRequest request)
var existingClient = await _db.Set<Client>().FindAsync(id);
```

### Comments

კომენტარები ინგლისურად, მხოლოდ რთული ლოგიკისთვის. პრეფერენცია: თვით-დოკუმენტირებული კოდი.

```csharp
// Check for time conflicts with existing appointments
// Calculate end time based on service duration
```

### Commit Messages

```
feat: add appointment calendar endpoint
fix: resolve time conflict detection
```

### SQL Scripts

```sql
-- Comments in English
-- Stored procedure names in English
CREATE OR ALTER PROCEDURE [dbo].[CreateAppointment]
```

## Entity/DTO ტერმინოლოგია

| English | ქართული (Error Messages) |
|---------|--------------------------|
| Client | კლიენტი |
| Service | სერვისი |
| Appointment | ჯავშანი |
| Reminder | შეხსენება |
| Setting | პარამეტრი |
| Phone | ტელეფონი |
| Name | სახელი / გვარი |
| Duration | ხანგრძლივობა |
| Price | ფასი |
| Status | სტატუსი |
| Time | დრო |
| Date | თარიღი |

## წესები

1. **Errors ქართულად** - ყველა user-facing error ქართულად
2. **Code English** - class names, methods, variables ინგლისურად
3. **NVARCHAR** - SQL-ში NVARCHAR ქართული ტექსტისთვის
4. **UTF-8** - ყველა ფაილი UTF-8 encoding
5. **N prefix** - SQL string literals: N'ქართული ტექსტი'

## როდის გამოვიყენო?

ყოველთვის, როცა user-facing ტექსტს წერ (errors, messages, SMS).
