namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Clients;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Common.Models;
using Javshani.Domain.Entities;
using Javshani.Domain.Enums;
using Javshani.Persistence;

public class ClientService : IClientService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<ClientService> _logger;

    public ClientService(TenantDbContext db, ILogger<ClientService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<PagedResult<ClientDto>> GetClientsAsync(ClientFilterRequest filter)
    {
        var query = _db.Client.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var s = filter.Search;
            query = query.Where(c =>
                EF.Functions.Like(c.FirstName, $"%{s}%") ||
                EF.Functions.Like(c.LastName, $"%{s}%") ||
                EF.Functions.Like(c.Phone, $"%{s}%"));
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(c => c.CreatedAt)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(c => new ClientDto
            {
                Id = c.Id,
                FirstName = c.FirstName,
                LastName = c.LastName,
                Phone = c.Phone,
                Notes = c.Notes,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();

        return new PagedResult<ClientDto>
        {
            Items = items,
            TotalCount = totalCount,
            Page = filter.Page,
            PageSize = filter.PageSize
        };
    }

    public async Task<ClientDetailDto> GetClientByIdAsync(int id)
    {
        var client = await _db.Client.AsNoTracking()
            .Where(c => c.Id == id)
            .Select(c => new ClientDetailDto
            {
                Id = c.Id,
                FirstName = c.FirstName,
                LastName = c.LastName,
                Phone = c.Phone,
                Notes = c.Notes,
                CreatedAt = c.CreatedAt,
                UpdatedAt = c.UpdatedAt,
                AppointmentCount = c.Appointments.Count
            })
            .FirstOrDefaultAsync()
            ?? throw new NotFoundException("კლიენტი", id);

        return client;
    }

    public async Task<ClientDto> CreateClientAsync(CreateClientRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.FirstName))
            throw new ValidationException("firstName", "სახელი სავალდებულოა");

        if (string.IsNullOrWhiteSpace(request.Phone))
            throw new ValidationException("phone", "ტელეფონი სავალდებულოა");

        var existingClient = await _db.Client.FirstOrDefaultAsync(c => c.Phone == request.Phone);
        if (existingClient is not null)
            throw new ConflictException("ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს");

        var client = new Client
        {
            FirstName = request.FirstName,
            LastName = request.LastName,
            Phone = request.Phone,
            Notes = request.Notes,
            CreatedAt = DateTime.UtcNow
        };

        _db.Client.Add(client);
        await _db.SaveChangesAsync();

        _logger.LogInformation("კლიენტი შეიქმნა: {ClientId}", client.Id);

        return new ClientDto
        {
            Id = client.Id, FirstName = client.FirstName, LastName = client.LastName,
            Phone = client.Phone, Notes = client.Notes, CreatedAt = client.CreatedAt
        };
    }

    public async Task<ClientDto> UpdateClientAsync(int id, UpdateClientRequest request)
    {
        var client = await _db.Client.FindAsync(id)
            ?? throw new NotFoundException("კლიენტი", id);

        if (request.FirstName is not null) client.FirstName = request.FirstName;
        if (request.LastName is not null) client.LastName = request.LastName;
        if (request.Notes is not null) client.Notes = request.Notes;

        if (request.Phone is not null && request.Phone != client.Phone)
        {
            var exists = await _db.Client.AnyAsync(c => c.Phone == request.Phone && c.Id != id);
            if (exists)
                throw new ConflictException("ამ ტელეფონის ნომრით კლიენტი უკვე არსებობს");
            client.Phone = request.Phone;
        }

        client.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();

        return new ClientDto
        {
            Id = client.Id, FirstName = client.FirstName, LastName = client.LastName,
            Phone = client.Phone, Notes = client.Notes, CreatedAt = client.CreatedAt
        };
    }

    public async Task DeleteClientAsync(int id, int userId, string userName)
    {
        var client = await _db.Client.FindAsync(id)
            ?? throw new NotFoundException("კლიენტი", id);

        var hasHistory = await _db.Appointment.AnyAsync(a => a.ClientId == id)
            || await _db.EpilationReminderCall.AnyAsync(c => c.ClientId == id);
        if (hasHistory)
            throw new ConflictException("კლიენტს ჯავშნები აქვს, ამიტომ ვერ წაიშლება");

        if (client.PersonalNumber is not null || client.BirthDate is not null)
        {
            _db.VisitRecordAccessLog.Add(new VisitRecordAccessLog
            {
                Action = VisitRecordAction.PatientDeleted,
                UserId = userId == 0 ? null : userId,
                UserName = userName,
                ClientId = id,
                CreatedAt = DateTime.UtcNow
            });
        }

        _db.Client.Remove(client);
        await _db.SaveChangesAsync();
    }

    public async Task<List<ClientDto>> SearchByPhoneAsync(string phone)
    {
        return await _db.Client.AsNoTracking()
            .Where(c => EF.Functions.Like(c.Phone, $"%{phone}%"))
            .OrderByDescending(c => c.CreatedAt)
            .Select(c => new ClientDto
            {
                Id = c.Id,
                FirstName = c.FirstName,
                LastName = c.LastName,
                Phone = c.Phone,
                Notes = c.Notes,
                CreatedAt = c.CreatedAt
            })
            .ToListAsync();
    }
}
