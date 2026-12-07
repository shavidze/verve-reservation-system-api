# New Service Template

## Usage

გამოიყენე ახალი service class-ის შესაქმნელად.

## Template

```csharp
namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.{{FEATURE_PLURAL}};
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Common.Models;
using Javshani.Domain.Entities;
using Javshani.Persistence;

public class {{FEATURE}}Service : I{{FEATURE}}Service
{
    private readonly TenantDbContext _db;
    private readonly ILogger<{{FEATURE}}Service> _logger;

    public {{FEATURE}}Service(
        TenantDbContext db,
        ILogger<{{FEATURE}}Service> logger)
    {
        _db = db;
        _logger = logger;
    }

    // READ - paginated
    public async Task<PagedResult<{{FEATURE}}Dto>> Get{{FEATURE_PLURAL}}Async(
        {{FEATURE}}FilterRequest filter)
    {
        var query = _db.{{FEATURE}}.AsNoTracking().AsQueryable();

        // TODO: apply filters

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(x => new {{FEATURE}}Dto
            {
                // TODO: map fields
            })
            .ToListAsync();

        return new PagedResult<{{FEATURE}}Dto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    // READ by ID
    public async Task<{{FEATURE}}DetailDto> Get{{FEATURE}}ByIdAsync(int id)
    {
        var item = await _db.{{FEATURE}}.AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new {{FEATURE}}DetailDto
            {
                // TODO: map fields
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("{{ENTITY_KA}}", id);

        return item;
    }

    // WRITE - Create
    public async Task<{{FEATURE}}Dto> Create{{FEATURE}}Async(
        Create{{FEATURE}}Request request)
    {
        // TODO: validation

        var entity = new {{FEATURE}}
        {
            // TODO: map properties
            CreatedAt = DateTime.UtcNow
        };

        _db.{{FEATURE}}.Add(entity);
        await _db.SaveChangesAsync();

        _logger.LogInformation("{{ENTITY_KA}} შეიქმნა: {Id}", entity.Id);

        return new {{FEATURE}}Dto(/* TODO: map */);
    }

    // WRITE - Update
    public async Task<{{FEATURE}}Dto> Update{{FEATURE}}Async(
        int id, Update{{FEATURE}}Request request)
    {
        var entity = await _db.{{FEATURE}}.FindAsync(id)
            ?? throw new NotFoundException("{{ENTITY_KA}}", id);

        // TODO: patch fields
        entity.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return new {{FEATURE}}Dto(/* TODO: map */);
    }

    // WRITE - Delete
    public async Task Delete{{FEATURE}}Async(int id)
    {
        var entity = await _db.{{FEATURE}}.FindAsync(id)
            ?? throw new NotFoundException("{{ENTITY_KA}}", id);

        _db.{{FEATURE}}.Remove(entity);
        await _db.SaveChangesAsync();
    }
}
```

## Placeholders

- `{{FEATURE}}` — PascalCase (e.g., Client)
- `{{FEATURE_PLURAL}}` — Plural (e.g., Clients)
- `{{ENTITY_KA}}` — ქართული სახელი (e.g., კლიენტი)

## Rules

- `TenantDbContext` — პირდაპირ inject (არა base `DbContext`)
- `AsNoTracking` ყველა read-only query-ზე
- ქართული error messages exception-ებში
- Structured logging (Serilog)
- `Async` suffix ყველა method-ზე
- Read-ებიც EF-ით, არა Dapper

## როდის გამოვიყენო?

Service-ის შექმნამდე წაიკითხე ეს template.
