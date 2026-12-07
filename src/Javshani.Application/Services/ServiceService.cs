namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Services;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Domain.Entities;
using Javshani.Persistence;

public class ServiceService : IServiceService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<ServiceService> _logger;

    public ServiceService(TenantDbContext db, ILogger<ServiceService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<ServiceDto>> GetServicesAsync(bool? activeOnly = null)
    {
        var query = _db.Service.AsNoTracking().Where(s => !s.IsDeleted);

        if (activeOnly == true)
            query = query.Where(s => s.IsActive);

        var services = await query.OrderBy(s => s.SortOrder).ToListAsync();

        var serviceIds = services.Select(s => s.Id).ToList();
        var specialistLinks = await _db.SpecialistService.AsNoTracking()
            .Where(ss => serviceIds.Contains(ss.ServiceId))
            .ToListAsync();
        var specialistLookup = specialistLinks
            .GroupBy(ss => ss.ServiceId)
            .ToDictionary(g => g.Key, g => g.Select(ss => ss.SpecialistId).ToList());

        return services.Select(s => new ServiceDto
        {
            Id = s.Id, Name = s.Name, Duration = s.Duration, Price = s.Price,
            Description = s.Description, Gender = s.Gender, IsActive = s.IsActive, SortOrder = s.SortOrder,
            SpecialistIds = specialistLookup.GetValueOrDefault(s.Id, [])
        }).ToList();
    }

    public async Task<ServiceDto> GetServiceByIdAsync(int id)
    {
        var service = await _db.Service.FindAsync(id)
            ?? throw new NotFoundException("სერვისი", id);

        var specialistIds = await _db.SpecialistService.AsNoTracking()
            .Where(ss => ss.ServiceId == id)
            .Select(ss => ss.SpecialistId)
            .ToListAsync();

        return new ServiceDto
        {
            Id = service.Id, Name = service.Name, Duration = service.Duration, Price = service.Price,
            Description = service.Description, Gender = service.Gender, IsActive = service.IsActive, SortOrder = service.SortOrder,
            SpecialistIds = specialistIds
        };
    }

    public async Task<ServiceDto> CreateServiceAsync(CreateServiceRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            throw new ValidationException("name", "სერვისის სახელი სავალდებულოა");

        if (request.Duration <= 0)
            throw new ValidationException("duration", "ხანგრძლივობა უნდა იყოს დადებითი");

        if (request.Price < 0)
            throw new ValidationException("price", "ფასი არ შეიძლება იყოს უარყოფითი");

        if (request.SpecialistIds is null || request.SpecialistIds.Count == 0)
            throw new ValidationException("specialistIds", "სპეციალისტი სავალდებულოა");

        var service = new Service
        {
            Name = request.Name,
            Duration = request.Duration,
            Price = request.Price,
            Description = request.Description,
            Gender = request.Gender ?? Domain.Enums.Gender.Unisex,
            SortOrder = request.SortOrder,
            CreatedAt = DateTime.UtcNow
        };

        _db.Service.Add(service);
        await _db.SaveChangesAsync();

        if (request.SpecialistIds is { Count: > 0 })
        {
            foreach (var specialistId in request.SpecialistIds)
            {
                _db.SpecialistService.Add(new SpecialistService
                {
                    SpecialistId = specialistId,
                    ServiceId = service.Id
                });
            }
            await _db.SaveChangesAsync();
        }

        _logger.LogInformation("სერვისი შეიქმნა: {ServiceId}", service.Id);

        return new ServiceDto
        {
            Id = service.Id, Name = service.Name, Duration = service.Duration, Price = service.Price,
            Description = service.Description, Gender = service.Gender, IsActive = service.IsActive, SortOrder = service.SortOrder,
            SpecialistIds = request.SpecialistIds ?? []
        };
    }

    public async Task<ServiceDto> UpdateServiceAsync(int id, UpdateServiceRequest request)
    {
        var service = await _db.Service.FindAsync(id)
            ?? throw new NotFoundException("სერვისი", id);

        if (request.SpecialistIds is not null && request.SpecialistIds.Count == 0)
            throw new ValidationException("specialistIds", "სპეციალისტი სავალდებულოა");

        if (request.Name is not null) service.Name = request.Name;
        if (request.Duration.HasValue) service.Duration = request.Duration.Value;
        if (request.Price.HasValue) service.Price = request.Price.Value;
        if (request.Description is not null) service.Description = request.Description;
        if (request.Gender.HasValue) service.Gender = request.Gender.Value;
        if (request.IsActive.HasValue) service.IsActive = request.IsActive.Value;
        if (request.SortOrder.HasValue) service.SortOrder = request.SortOrder.Value;

        service.UpdatedAt = DateTime.UtcNow;

        if (request.SpecialistIds is not null)
        {
            var existing = await _db.SpecialistService
                .Where(ss => ss.ServiceId == id)
                .ToListAsync();
            _db.SpecialistService.RemoveRange(existing);

            foreach (var specialistId in request.SpecialistIds)
            {
                _db.SpecialistService.Add(new SpecialistService
                {
                    SpecialistId = specialistId,
                    ServiceId = id
                });
            }
        }

        await _db.SaveChangesAsync();

        var specialistIds = await _db.SpecialistService.AsNoTracking()
            .Where(ss => ss.ServiceId == id)
            .Select(ss => ss.SpecialistId)
            .ToListAsync();

        return new ServiceDto
        {
            Id = service.Id, Name = service.Name, Duration = service.Duration, Price = service.Price,
            Description = service.Description, Gender = service.Gender, IsActive = service.IsActive, SortOrder = service.SortOrder,
            SpecialistIds = specialistIds
        };
    }

    public async Task DeleteServiceAsync(int id)
    {
        var service = await _db.Service.FindAsync(id)
            ?? throw new NotFoundException("სერვისი", id);

        service.IsDeleted = true;
        service.IsActive = false;
        service.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        _logger.LogInformation("სერვისი წაიშალა (soft delete): {ServiceId}", id);
    }
}
