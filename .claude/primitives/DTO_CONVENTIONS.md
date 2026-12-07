# DTO_CONVENTIONS

## Record DTOs კონვენციები

DTOs არის `record` types, განლაგებული `Application/DTOs/{Feature}/` ფოლდერებში.
ერთი ფაილი თითო feature-ზე (e.g., `ClientDtos.cs`).

### DTO Types

```csharp
namespace Javshani.Application.DTOs.Clients;

// Read DTO (list view)
public record ClientDto(
    int Id,
    string FirstName,
    string LastName,
    string Phone,
    string? Notes,
    DateTime CreatedAt
);

// Detail DTO (full view)
public record ClientDetailDto(
    int Id,
    string FirstName,
    string LastName,
    string Phone,
    string? Notes,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    int AppointmentCount
);

// Create Request
public record CreateClientRequest(
    string FirstName,
    string LastName,
    string Phone,
    string? Notes
);

// Update Request (all nullable for partial update)
public record UpdateClientRequest(
    string? FirstName,
    string? LastName,
    string? Phone,
    string? Notes
);

// Filter Request (with defaults)
public record ClientFilterRequest(
    int Page = 1,
    int PageSize = 20,
    string? Search = null
);
```

### Naming Rules

- Read: `[Entity]Dto`
- Detail: `[Entity]DetailDto`
- Create: `Create[Entity]Request`
- Update: `Update[Entity]Request`
- Filter: `[Entity]FilterRequest`

### არასწორი მაგალითი

```csharp
// არა - class DTO
public class ClientDto { }

// არა - ცალკე ფაილები
ClientDto.cs
ClientDetailDto.cs
CreateClientRequest.cs  // ყველა ერთ ფაილში!
```

## როდის გამოვიყენო?

როცა DTO-ს ქმნი.
