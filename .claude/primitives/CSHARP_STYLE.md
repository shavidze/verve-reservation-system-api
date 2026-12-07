# CSHARP_STYLE

## C# კოდის სტილი

### Namespace

```csharp
// სწორი - file-scoped namespace (;)
namespace Javshani.Application.Services;

// არასწორი - block namespace
namespace Javshani.Application.Services
{
    // ...
}
```

### Indentation

- **4 spaces** (არა tabs)

### Naming

| ტიპი | Convention | მაგალითი |
|------|-----------|---------|
| Classes, Records | PascalCase | `ClientService`, `ClientDto` |
| Interfaces | IPascalCase | `IClientService` |
| Methods | PascalCase | `GetClientsAsync` |
| Properties | PascalCase | `FirstName`, `IsActive` |
| Private fields | _camelCase | `_clientService`, `_db` |
| Parameters | camelCase | `clientId`, `request` |
| Local variables | camelCase | `client`, `totalCount` |
| Constants | PascalCase | `DefaultPageSize` |
| Enums | PascalCase | `AppointmentStatus.Scheduled` |

### Async Methods

```csharp
// სწორი - Async suffix
public async Task<ClientDto> GetClientByIdAsync(int id)
public async Task CreateClientAsync(CreateClientRequest request)

// არასწორი
public async Task<ClientDto> GetClientById(int id)  // no Async suffix
```

### Using Directives

```csharp
// თანმიმდევრობა:
using System.Data;                                  // 1. System
using Microsoft.EntityFrameworkCore;                 // 2. Microsoft
using Javshani.Application.DTOs.Clients;     // 3. Javshani
using Javshani.Common.Exceptions;            // 3. Javshani
```

### var Usage

```csharp
// სწორი - var obvious types
var client = new Client();
var result = await _clientService.GetClientsAsync(filter);
var parameters = new DynamicParameters();
```

### Expression-Bodied Members

```csharp
public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
public bool HasNextPage => Page < TotalPages;
```

### Nullable Reference Types

```csharp
public string? Notes { get; set; }                  // nullable
public string FirstName { get; set; } = string.Empty; // non-nullable with default
public Client Client { get; set; } = null!;          // trust assertion
```

### Blank Lines

```csharp
namespace Javshani.Application.Services;

public class ClientService : IClientService
{
    private readonly DbContext _db;
    private readonly ILogger<ClientService> _logger;

    public ClientService(DbContext db, ILogger<ClientService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<ClientDto> GetClientByIdAsync(int id)
    {
        // ...
    }

    public async Task<ClientDto> CreateClientAsync(CreateClientRequest request)
    {
        // ...
    }
}
```

## როდის გამოვიყენო?

ყოველთვის, როცა C# კოდს წერ.
