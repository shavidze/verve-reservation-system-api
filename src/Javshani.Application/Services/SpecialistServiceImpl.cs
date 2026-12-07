namespace Javshani.Application.Services;

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Services;
using Javshani.Application.DTOs.Specialists;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Domain.Entities;
using Javshani.Persistence;

public class SpecialistServiceImpl : ISpecialistService
{
    private const string DateFormat = "yyyy-MM-dd";

    private readonly TenantDbContext _db;
    private readonly ILogger<SpecialistServiceImpl> _logger;

    public SpecialistServiceImpl(TenantDbContext db, ILogger<SpecialistServiceImpl> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<SpecialistDto>> GetSpecialistsAsync(bool activeOnly = false)
    {
        var query = _db.Specialist.AsNoTracking().AsQueryable();
        if (activeOnly)
            query = query.Where(s => s.IsActive);

        var rows = await query
            .OrderBy(s => s.SortOrder).ThenBy(s => s.FirstName).ThenBy(s => s.LastName)
            .Select(s => new
            {
                s.Id,
                s.FirstName,
                s.LastName,
                s.Phone,
                s.Specialty,
                s.Color,
                s.IsActive,
                s.SortOrder,
                s.CommissionRate,
                s.CreatedAt,
                Dates = s.WorkingDates.OrderBy(d => d.Date).Select(d => d.Date).ToList()
            })
            .ToListAsync();

        return rows.Select(s => new SpecialistDto
        {
            Id = s.Id,
            FirstName = s.FirstName,
            LastName = s.LastName,
            Phone = s.Phone,
            Name = $"{s.FirstName} {s.LastName}".Trim(),
            Specialty = s.Specialty,
            Color = s.Color,
            IsActive = s.IsActive,
            SortOrder = s.SortOrder,
            CommissionRate = s.CommissionRate,
            WorkingDates = s.Dates.Select(d => d.ToString(DateFormat, CultureInfo.InvariantCulture)).ToList(),
            CreatedAt = s.CreatedAt
        }).ToList();
    }

    public async Task<SpecialistDetailDto> GetSpecialistByIdAsync(int id)
    {
        var row = await _db.Specialist.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Id,
                s.FirstName,
                s.LastName,
                s.Phone,
                s.Specialty,
                s.Color,
                s.IsActive,
                s.SortOrder,
                s.CommissionRate,
                s.CreatedAt,
                s.UpdatedAt,
                Dates = s.WorkingDates.OrderBy(d => d.Date).Select(d => d.Date).ToList()
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("სპეციალისტი", id);

        var specialist = new SpecialistDetailDto
        {
            Id = row.Id,
            FirstName = row.FirstName,
            LastName = row.LastName,
            Phone = row.Phone,
            Name = $"{row.FirstName} {row.LastName}".Trim(),
            Specialty = row.Specialty,
            Color = row.Color,
            IsActive = row.IsActive,
            SortOrder = row.SortOrder,
            CommissionRate = row.CommissionRate,
            WorkingDates = row.Dates.Select(d => d.ToString(DateFormat, CultureInfo.InvariantCulture)).ToList(),
            CreatedAt = row.CreatedAt,
            UpdatedAt = row.UpdatedAt
        };

        specialist.Services = await _db.SpecialistService.AsNoTracking()
            .Where(ss => ss.SpecialistId == id && ss.Service.IsActive)
            .Select(ss => ss.Service)
            .OrderBy(sv => sv.SortOrder).ThenBy(sv => sv.Name)
            .Select(sv => new ServiceDto
            {
                Id = sv.Id,
                Name = sv.Name,
                Duration = sv.Duration,
                Price = sv.Price,
                Description = sv.Description,
                IsActive = sv.IsActive,
                SortOrder = sv.SortOrder
            })
            .ToListAsync();

        return specialist;
    }

    public async Task<List<ServiceDto>> GetServicesBySpecialistAsync(int specialistId)
    {
        return await _db.SpecialistService.AsNoTracking()
            .Where(ss => ss.SpecialistId == specialistId && ss.Service.IsActive && !ss.Service.IsDeleted)
            .Select(ss => ss.Service)
            .OrderBy(sv => sv.SortOrder).ThenBy(sv => sv.Name)
            .Select(sv => new ServiceDto
            {
                Id = sv.Id,
                Name = sv.Name,
                Duration = sv.Duration,
                Price = sv.Price,
                Description = sv.Description,
                Gender = sv.Gender,
                IsActive = sv.IsActive,
                SortOrder = sv.SortOrder
            })
            .ToListAsync();
    }

    public async Task<SpecialistDto> CreateSpecialistAsync(CreateSpecialistRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName))
            throw new ValidationException("firstName", "სახელი სავალდებულოა");
        if (string.IsNullOrWhiteSpace(request.LastName))
            throw new ValidationException("lastName", "გვარი სავალდებულოა");
        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new ValidationException("phone", "ტელეფონი სავალდებულოა");
        if (request.CommissionRate < 0 || request.CommissionRate > 100)
            throw new ValidationException("commissionRate", "საკომისიო უნდა იყოს 0-დან 100-მდე");

        var serviceIds = await ValidateServiceIdsAsync(request.ServiceIds);
        var dates = ParseWorkingDates(request.WorkingDates);

        var specialist = new Specialist
        {
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Phone = request.Phone.Trim(),
            Specialty = request.Specialty,
            Color = string.IsNullOrWhiteSpace(request.Color) ? "#8b6f5c" : request.Color,
            SortOrder = request.SortOrder,
            CommissionRate = request.CommissionRate,
            CreatedAt = DateTime.UtcNow
        };

        _db.Specialist.Add(specialist);
        await _db.SaveChangesAsync();

        foreach (var sid in serviceIds)
        {
            _db.SpecialistService.Add(new SpecialistService
            {
                SpecialistId = specialist.Id,
                ServiceId = sid
            });
        }

        foreach (var date in dates)
        {
            _db.SpecialistWorkingDate.Add(new SpecialistWorkingDate
            {
                SpecialistId = specialist.Id,
                Date = date
            });
        }

        if (serviceIds.Count > 0 || dates.Count > 0)
            await _db.SaveChangesAsync();

        _logger.LogInformation("სპეციალისტი შეიქმნა: {SpecialistId}", specialist.Id);
        return await BuildDtoAsync(specialist.Id);
    }

    public async Task<SpecialistDto> UpdateSpecialistAsync(int id, UpdateSpecialistRequest request)
    {
        var specialist = await _db.Specialist.FindAsync(id)
            ?? throw new NotFoundException("სპეციალისტი", id);

        if (request.FirstName is not null)
        {
            if (string.IsNullOrWhiteSpace(request.FirstName))
                throw new ValidationException("firstName", "სახელი სავალდებულოა");
            specialist.FirstName = request.FirstName.Trim();
        }
        if (request.LastName is not null)
        {
            if (string.IsNullOrWhiteSpace(request.LastName))
                throw new ValidationException("lastName", "გვარი სავალდებულოა");
            specialist.LastName = request.LastName.Trim();
        }
        if (request.Phone is not null)
        {
            if (string.IsNullOrWhiteSpace(request.Phone))
                throw new ValidationException("phone", "ტელეფონი სავალდებულოა");
            specialist.Phone = request.Phone.Trim();
        }
        if (request.Specialty is not null) specialist.Specialty = request.Specialty;
        if (request.Color is not null) specialist.Color = request.Color;
        if (request.IsActive.HasValue) specialist.IsActive = request.IsActive.Value;
        if (request.SortOrder.HasValue) specialist.SortOrder = request.SortOrder.Value;
        if (request.CommissionRate.HasValue)
        {
            if (request.CommissionRate.Value < 0 || request.CommissionRate.Value > 100)
                throw new ValidationException("commissionRate", "საკომისიო უნდა იყოს 0-დან 100-მდე");
            specialist.CommissionRate = request.CommissionRate.Value;
        }

        if (request.WorkingDates is not null)
        {
            var dates = ParseWorkingDates(request.WorkingDates);
            var existing = await _db.SpecialistWorkingDate
                .Where(d => d.SpecialistId == id)
                .ToListAsync();
            _db.SpecialistWorkingDate.RemoveRange(existing);

            foreach (var date in dates)
            {
                _db.SpecialistWorkingDate.Add(new SpecialistWorkingDate
                {
                    SpecialistId = id,
                    Date = date
                });
            }
        }

        if (request.ServiceIds is not null)
        {
            var serviceIds = await ValidateServiceIdsAsync(request.ServiceIds);

            var existing = await _db.SpecialistService
                .Where(ss => ss.SpecialistId == id)
                .ToListAsync();
            _db.SpecialistService.RemoveRange(existing);

            foreach (var sid in serviceIds)
            {
                _db.SpecialistService.Add(new SpecialistService
                {
                    SpecialistId = id,
                    ServiceId = sid
                });
            }
        }

        specialist.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return await BuildDtoAsync(id);
    }

    public async Task DeleteSpecialistAsync(int id)
    {
        var specialist = await _db.Specialist.FindAsync(id)
            ?? throw new NotFoundException("სპეციალისტი", id);

        var hasAppointments = await _db.Appointment
            .AnyAsync(a => a.SpecialistId == id);
        if (hasAppointments)
            throw new ConflictException("სპეციალისტი ვერ წაიშლება — მას აქვს ჯავშნები. შეიძლება დეაქტივაცია");

        var links = await _db.SpecialistService
            .Where(ss => ss.SpecialistId == id)
            .ToListAsync();
        _db.SpecialistService.RemoveRange(links);

        var dates = await _db.SpecialistWorkingDate
            .Where(d => d.SpecialistId == id)
            .ToListAsync();
        _db.SpecialistWorkingDate.RemoveRange(dates);

        _db.Specialist.Remove(specialist);
        await _db.SaveChangesAsync();

        _logger.LogInformation("სპეციალისტი წაიშალა: {SpecialistId}", id);
    }

    private async Task<List<int>> ValidateServiceIdsAsync(List<int>? serviceIds)
    {
        if (serviceIds is null || serviceIds.Count == 0)
            return new List<int>();

        var distinct = serviceIds.Distinct().ToList();
        var existing = await _db.Service
            .Where(s => distinct.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var missing = distinct.Except(existing).ToList();
        if (missing.Count > 0)
            throw new NotFoundException("სერვისი", missing[0]);

        return distinct;
    }

    private static List<DateTime> ParseWorkingDates(List<string>? raw)
    {
        if (raw is null || raw.Count == 0) return new List<DateTime>();

        var result = new HashSet<DateTime>();
        foreach (var s in raw)
        {
            if (string.IsNullOrWhiteSpace(s)) continue;
            if (!DateTime.TryParseExact(
                    s.Trim(),
                    DateFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var parsed))
            {
                throw new ValidationException("workingDates", $"არასწორი თარიღი: {s} (მოსალოდნელია yyyy-MM-dd)");
            }
            result.Add(parsed.Date);
        }
        return result.OrderBy(d => d).ToList();
    }

    private async Task<SpecialistDto> BuildDtoAsync(int id)
    {
        var row = await _db.Specialist.AsNoTracking()
            .Where(s => s.Id == id)
            .Select(s => new
            {
                s.Id,
                s.FirstName,
                s.LastName,
                s.Phone,
                s.Specialty,
                s.Color,
                s.IsActive,
                s.SortOrder,
                s.CommissionRate,
                s.CreatedAt,
                Dates = s.WorkingDates.OrderBy(d => d.Date).Select(d => d.Date).ToList()
            })
            .FirstAsync();

        return new SpecialistDto
        {
            Id = row.Id,
            FirstName = row.FirstName,
            LastName = row.LastName,
            Phone = row.Phone,
            Name = $"{row.FirstName} {row.LastName}".Trim(),
            Specialty = row.Specialty,
            Color = row.Color,
            IsActive = row.IsActive,
            SortOrder = row.SortOrder,
            CommissionRate = row.CommissionRate,
            WorkingDates = row.Dates.Select(d => d.ToString(DateFormat, CultureInfo.InvariantCulture)).ToList(),
            CreatedAt = row.CreatedAt
        };
    }
}
