# New DTO Template

## Usage

გამოიყენე ახალი DTO record-ების შესაქმნელად.

## Template

```csharp
namespace Javshani.Application.DTOs.{{FEATURE_PLURAL}};

// List view DTO
public record {{FEATURE}}Dto(
    int Id,
    // TODO: Add required fields
    string Name,
    DateTime CreatedAt
);

// Detail view DTO (with related data)
public record {{FEATURE}}DetailDto(
    int Id,
    // TODO: Add all fields
    string Name,
    DateTime CreatedAt,
    DateTime? UpdatedAt
    // TODO: Add related counts or nested DTOs
);

// Create request (all required fields non-nullable)
public record Create{{FEATURE}}Request(
    // TODO: Add required fields
    string Name
    // TODO: Add optional fields as nullable
);

// Update request (all fields nullable for partial update)
public record Update{{FEATURE}}Request(
    // TODO: All fields nullable
    string? Name
);

// Filter/pagination request (with defaults)
public record {{FEATURE}}FilterRequest(
    int Page = 1,
    int PageSize = 20,
    string? Search = null
    // TODO: Add feature-specific filters
);
```

## Placeholders

- `{{FEATURE}}` - PascalCase (e.g., Client, Service, Appointment)
- `{{FEATURE_PLURAL}}` - Plural (e.g., Clients, Services, Appointments)

## Rules

1. **record type** - არა class
2. **Primary constructor** - properties constructor-ში
3. **ერთი ფაილი** - ყველა DTO ერთ `{Feature}Dtos.cs` ფაილში
4. **Naming convention:**
   - `{Feature}Dto` - list view
   - `{Feature}DetailDto` - detail view
   - `Create{Feature}Request` - POST body
   - `Update{Feature}Request` - PUT body (nullable fields)
   - `{Feature}FilterRequest` - GET query params
5. **No validation attributes** - validation Service layer-ში
6. **No mapping attributes** - manual mapping
7. **Nullable** - optional fields `string?`, Update fields `string?`
8. **Default values** - filter DTOs: Page = 1, PageSize = 20

## როდის გამოვიყენო?

DTO-ს შექმნამდე წაიკითხე ეს template.
