# New Controller Template

## Usage

გამოიყენე ახალი controller-ის შესაქმნელად.

## Template

```csharp
namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.{{FEATURE_PLURAL}};
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/{{route}}")]
public class {{FEATURE_PLURAL}}Controller : BaseApiController
{
    private readonly I{{FEATURE}}Service _{{featureLower}}Service;

    public {{FEATURE_PLURAL}}Controller(I{{FEATURE}}Service {{featureLower}}Service)
    {
        _{{featureLower}}Service = {{featureLower}}Service;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<{{FEATURE}}Dto>>>> Get{{FEATURE_PLURAL}}(
        [FromQuery] {{FEATURE}}FilterRequest filter)
        => OkResponse(await _{{featureLower}}Service.Get{{FEATURE_PLURAL}}Async(filter));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<{{FEATURE}}DetailDto>>> Get{{FEATURE}}(int id)
        => OkResponse(await _{{featureLower}}Service.Get{{FEATURE}}ByIdAsync(id));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<{{FEATURE}}Dto>>> Create{{FEATURE}}(
        Create{{FEATURE}}Request request)
        => CreatedResponse(await _{{featureLower}}Service.Create{{FEATURE}}Async(request));

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<{{FEATURE}}Dto>>> Update{{FEATURE}}(
        int id, Update{{FEATURE}}Request request)
        => OkResponse(await _{{featureLower}}Service.Update{{FEATURE}}Async(id, request));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<bool>>> Delete{{FEATURE}}(int id)
    {
        await _{{featureLower}}Service.Delete{{FEATURE}}Async(id);
        return OkResponse(true, "{{ENTITY_KA}} წაიშალა");
    }
}
```

## Placeholders

- `{{FEATURE}}` - PascalCase entity name (e.g., Client)
- `{{FEATURE_PLURAL}}` - Plural form (e.g., Clients)
- `{{featureLower}}` - camelCase (e.g., client)
- `{{route}}` - API route (e.g., clients)
- `{{ENTITY_KA}}` - ქართული entity name (e.g., კლიენტი)

## Rules

- NO [Authorize] attribute
- NO userId parameter
- Expression-bodied for single-line methods
- ApiResponse<T> wrapper on all returns
- {id:int} route constraint
- [FromQuery] for filter parameters

## როდის გამოვიყენო?

Controller-ის შექმნამდე წაიკითხე ეს template.
