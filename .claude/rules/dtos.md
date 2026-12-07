---
paths:
  - "src/Javshani.Application/DTOs/**/*.cs"
---

# DTOs

- One file per feature: `Application/DTOs/<Feature>/<Feature>Dtos.cs`, namespace
  `Javshani.Application.DTOs.<Feature>`.
- Names: `<Entity>Dto` (list), `<Entity>DetailDto` (detail), `Create<Entity>Request`,
  `Update<Entity>Request`, `<Entity>FilterRequest`.
- **Requests** are positional `record`s. Update requests make every field nullable (partial update).
  Filter requests have defaults: `int Page = 1, int PageSize = 20, string? Search = null`.
- **Responses** built in LINQ `Select` projections are classes with `{ get; set; }` properties and
  defaults (`= ""`, `= []`), as in `ClientDto`; small responses built in code may be positional records.
  Match the style already used in the feature's file.
- No validation or mapping attributes; validation lives in the service, mapping is manual.
- JSON is camelCase and enums serialise as strings. Any change here is an API contract change: update
  the frontend `Backend*Dto` types in `src/lib/api-client.ts` (frontend repo) too.

```csharp
public class ClientDto
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }
}

public record CreateClientRequest(string FirstName, string LastName, string Phone, string? Notes);
public record UpdateClientRequest(string? FirstName, string? LastName, string? Phone, string? Notes);
public record ClientFilterRequest(int Page = 1, int PageSize = 20, string? Search = null);
```
