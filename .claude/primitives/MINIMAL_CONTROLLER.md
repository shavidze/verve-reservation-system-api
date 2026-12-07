# MINIMAL_CONTROLLER

## Controller-ის წესები

### კონტროლერში მხოლოდ:
- Route definition (`[HttpGet]`, `[HttpPost]`, etc.)
- Service method გამოძახება
- `OkResponse()` / `CreatedResponse()` wrapping
- **სულ 1-2 ხაზი მეთოდის body-ში**

### კონტროლერში არასოდეს:
- Business logic
- DTOs/Classes განსაზღვრა
- Helper methods (private methods, გარდა BaseApiController-ის)
- Data transformation
- Validation logic
- Logging
- Try-catch (გლობალური ExceptionHandlingMiddleware გვაქვს)
- If/else პირობები
- LINQ operations
- [Authorize] attribute (No Auth სისტემა)

### Base Controller

ყველა controller მემკვიდრეობს `BaseApiController`-სგან:

```csharp
public abstract class BaseApiController : ControllerBase
{
    protected ActionResult<ApiResponse<T>> OkResponse<T>(T data, string? message = null)
        => Ok(ApiResponse<T>.Ok(data, message));

    protected ActionResult<ApiResponse<T>> CreatedResponse<T>(T data, string? message = null)
        => StatusCode(201, ApiResponse<T>.Ok(data, message));
}
```

> **შენიშვნა:** GetCurrentUserId() / GetCurrentUserRole() არ არის - სისტემა No Auth-ია.

### სწორი მაგალითი

```csharp
namespace Javshani.Api.Controllers;

[Route("api/clients")]
public class ClientsController : BaseApiController
{
    private readonly IClientService _clientService;

    public ClientsController(IClientService clientService)
    {
        _clientService = clientService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<ClientDto>>>> GetClients(
        [FromQuery] ClientFilterRequest filter)
        => OkResponse(await _clientService.GetClientsAsync(filter));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<ClientDetailDto>>> GetClient(int id)
        => OkResponse(await _clientService.GetClientByIdAsync(id));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<ClientDto>>> CreateClient(CreateClientRequest request)
        => CreatedResponse(await _clientService.CreateClientAsync(request));
}
```

### არასწორი მაგალითი

```csharp
// არა - business logic კონტროლერში
[HttpGet("{id}")]
public async Task<ActionResult<ApiResponse<ClientDto>>> GetClient(int id)
{
    if (id <= 0)
        return BadRequest("Invalid id");
    var client = await _clientService.GetClientByIdAsync(id);
    if (client == null) return NotFound();
    return Ok(ApiResponse<ClientDto>.Ok(client));
}

// არა - try-catch (ExceptionHandlingMiddleware გვაქვს)
try {
    var result = await _service.GetAsync();
    return Ok(ApiResponse.Ok(result));
} catch (Exception ex) {
    return BadRequest(ex.Message);
}

// არა - LINQ/transformation
var filtered = items.Where(x => x.IsActive).ToList();

// არა - logging
_logger.LogInformation("Getting client {Id}", id);

// არა - [Authorize] (No Auth სისტემა)
[Authorize]
[HttpGet]
public async Task<...> GetClients() { }
```

### Route Conventions

- lowercase with hyphens: `api/clients`, `api/appointments`
- Route constraints: `{id:int}`

## როდის გამოვიყენო?

ყოველთვის, როცა Controller-ს ქმნი ან არედაქტირებ.
