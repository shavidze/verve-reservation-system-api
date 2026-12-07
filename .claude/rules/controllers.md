---
paths:
  - "src/Javshani.Api/Controllers/**/*.cs"
  - "src/Javshani.Api/Filters/**/*.cs"
---

# Controllers and API responses

Controllers are thin: route + auth attributes, one service call, wrap the result.

- Inherit `BaseApiController` (`[ApiController]`, `OkResponse(data, message?)`,
  `CreatedResponse(data, message?)` -> 201). Always return `ActionResult<ApiResponse<T>>`;
  never `Ok(entity)`, `BadRequest(...)` or bare strings.
- Explicit route: `[Route("api/<plural-kebab-noun>")]`, `{id:int}` constraints, `[FromQuery]` for filters.
- Auth: `[Authorize]` on the class; `[Authorize(Roles = "SUPERADMIN")]` on restricted actions
  (or `"ADMIN,SUPERADMIN"`); `[AllowAnonymous]` only for login/logout, `GET /api/tenant` and public
  review endpoints.
- Module-gated features: `[RequiresModule(ModuleKeys.X)]` on the class or action
  (from `Javshani.Api.Filters`; returns 404 "ეს ფუნქცია ჩართული არ არის" when the tenant has it off).
- No business logic, validation, LINQ, `if/else`, logging or `try/catch` in controllers; the service
  validates and throws, `ExceptionHandlingMiddleware` turns exceptions into `ApiResponse.Fail`.
  (The cookie handling in `AuthController` is the one accepted exception.)

```csharp
[Route("api/clients")]
[Authorize]
public class ClientsController : BaseApiController
{
    private readonly IClientService _clientService;

    public ClientsController(IClientService clientService)
    {
        _clientService = clientService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ClientDto>>>> GetClients([FromQuery] ClientFilterRequest filter)
        => OkResponse(await _clientService.GetClientsAsync(filter));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteClient(int id)
    {
        await _clientService.DeleteClientAsync(id);
        return OkResponse(true, "კლიენტი წაიშალა");
    }
}
```

Response envelope (camelCase JSON, enums as strings):
`{ "success": true, "data": ..., "message": null, "errors": null }`; paged data is
`{ items, totalCount, page, pageSize, totalPages, hasNextPage, hasPreviousPage }`;
errors are `{ "success": false, "message": "ვალიდაციის შეცდომა", "errors": { "phone": "..." } }`.
