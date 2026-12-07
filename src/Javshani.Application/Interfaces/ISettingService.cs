namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Settings;

public interface ISettingService
{
    Task<List<SettingDto>> GetAllSettingsAsync();
    Task<SettingDto> GetSettingAsync(string key);
    Task<SettingDto> UpsertSettingAsync(string key, string value);
}
