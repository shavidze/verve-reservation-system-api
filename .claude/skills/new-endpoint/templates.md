# Endpoint templates

Placeholders: `Feature` (PascalCase, e.g. `Waitlist`), `Features` (plural), `feature` (camelCase),
`features` (route, kebab-case), `ENTITY_KA` (Georgian noun, e.g. "კლიენტი").

## DTOs - `Application/DTOs/Features/FeatureDtos.cs`

```csharp
namespace Javshani.Application.DTOs.Features;

public class FeatureDto
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public record CreateFeatureRequest(string Name);

public record UpdateFeatureRequest(string? Name);

public record FeatureFilterRequest(int Page = 1, int PageSize = 20, string? Search = null);
```

## Interface - `Application/Interfaces/IFeatureService.cs`

```csharp
namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Features;
using Javshani.Common.Models;

public interface IFeatureService
{
    Task<PagedResult<FeatureDto>> GetFeaturesAsync(FeatureFilterRequest filter);
    Task<FeatureDto> GetFeatureByIdAsync(int id);
    Task<FeatureDto> CreateFeatureAsync(CreateFeatureRequest request);
    Task<FeatureDto> UpdateFeatureAsync(int id, UpdateFeatureRequest request);
    Task DeleteFeatureAsync(int id);
}
```

## Service - `Application/Services/FeatureService.cs`

```csharp
namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Features;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Common.Models;
using Javshani.Domain.Entities;
using Javshani.Persistence;

public class FeatureService : IFeatureService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<FeatureService> _logger;

    public FeatureService(TenantDbContext db, ILogger<FeatureService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<FeatureDto>> GetFeaturesAsync(FeatureFilterRequest filter)
    {
        var query = _db.Feature.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
            query = query.Where(x => EF.Functions.Like(x.Name, $"%{filter.Search}%"));

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(x => new FeatureDto { Id = x.Id, Name = x.Name, CreatedAt = x.CreatedAt })
            .ToListAsync();

        return new PagedResult<FeatureDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<FeatureDto> GetFeatureByIdAsync(int id)
        => await _db.Feature.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new FeatureDto { Id = x.Id, Name = x.Name, CreatedAt = x.CreatedAt })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("ENTITY_KA", id);

    public async Task<FeatureDto> CreateFeatureAsync(CreateFeatureRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ValidationException("name", "სახელი სავალდებულოა");

        var entity = new Feature { Name = request.Name.Trim(), CreatedAt = DateTime.UtcNow };
        _db.Feature.Add(entity);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Feature created: {Id}", entity.Id);
        return new FeatureDto { Id = entity.Id, Name = entity.Name, CreatedAt = entity.CreatedAt };
    }

    public async Task<FeatureDto> UpdateFeatureAsync(int id, UpdateFeatureRequest request)
    {
        var entity = await _db.Feature.FindAsync(id)
            ?? throw new NotFoundException("ENTITY_KA", id);

        if (request.Name is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Name))
                throw new ValidationException("name", "სახელი სავალდებულოა");
            entity.Name = request.Name.Trim();
        }

        entity.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        return new FeatureDto { Id = entity.Id, Name = entity.Name, CreatedAt = entity.CreatedAt };
    }

    public async Task DeleteFeatureAsync(int id)
    {
        var entity = await _db.Feature.FindAsync(id)
            ?? throw new NotFoundException("ENTITY_KA", id);

        _db.Feature.Remove(entity);
        await _db.SaveChangesAsync();
    }
}
```

## Controller - `Api/Controllers/FeaturesController.cs`

```csharp
namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Api.Filters;
using Javshani.Application.DTOs.Features;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

[RequiresModule(ModuleKeys.Feature)]   // only if the feature is a module
[Route("api/features")]
[Authorize]
public class FeaturesController : BaseApiController
{
    private readonly IFeatureService _featureService;

    public FeaturesController(IFeatureService featureService)
    {
        _featureService = featureService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<FeatureDto>>>> GetFeatures([FromQuery] FeatureFilterRequest filter)
        => OkResponse(await _featureService.GetFeaturesAsync(filter));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<FeatureDto>>> GetFeature(int id)
        => OkResponse(await _featureService.GetFeatureByIdAsync(id));

    [HttpPost]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<FeatureDto>>> CreateFeature(CreateFeatureRequest request)
        => CreatedResponse(await _featureService.CreateFeatureAsync(request));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<FeatureDto>>> UpdateFeature(int id, UpdateFeatureRequest request)
        => OkResponse(await _featureService.UpdateFeatureAsync(id, request));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteFeature(int id)
    {
        await _featureService.DeleteFeatureAsync(id);
        return OkResponse(true, "ENTITY_KA წაიშალა");
    }
}
```

Role choice per action is a product decision: ask if unclear. Prefer deactivation (`IsActive = false`)
over hard delete for data that appointments or payments reference.
