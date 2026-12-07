namespace Javshani.Application.Services;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Javshani.Application.DTOs.Settings;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Domain.Entities;
using Javshani.Persistence;

public class SettingService : ISettingService
{
    private readonly TenantDbContext _db;
    private readonly ILogger<SettingService> _logger;

    public SettingService(TenantDbContext db, ILogger<SettingService> logger)
    {
        _db = db;
        _logger = logger;
    }

    public async Task<List<SettingDto>> GetAllSettingsAsync()
    {
        var settings = await _db.Setting.AsNoTracking().ToListAsync();
        return settings.Select(s => new SettingDto(s.Key, s.Value, s.UpdatedAt)).ToList();
    }

    public async Task<SettingDto> GetSettingAsync(string key)
    {
        var setting = await _db.Setting.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key)
            ?? throw new NotFoundException($"პარამეტრი '{key}' ვერ მოიძებნა");

        return new SettingDto(setting.Key, setting.Value, setting.UpdatedAt);
    }

    public async Task<SettingDto> UpsertSettingAsync(string key, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ValidationException("value", "პარამეტრის მნიშვნელობა არ შეიძლება იყოს ცარიელი");

        var setting = await _db.Setting.FirstOrDefaultAsync(s => s.Key == key);

        if (setting is null)
        {
            setting = new Setting { Key = key, Value = value, UpdatedAt = DateTime.UtcNow };
            _db.Setting.Add(setting);
        }
        else
        {
            setting.Value = value;
            setting.UpdatedAt = DateTime.UtcNow;
        }

        await _db.SaveChangesAsync();
        _logger.LogInformation("პარამეტრი განახლდა: {Key}", key);

        return new SettingDto(setting.Key, setting.Value, setting.UpdatedAt);
    }
}
