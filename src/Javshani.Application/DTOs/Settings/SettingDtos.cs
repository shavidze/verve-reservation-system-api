namespace Javshani.Application.DTOs.Settings;

public record SettingDto(
    string Key,
    string Value,
    DateTime? UpdatedAt
);

public record UpsertSettingRequest(
    string Value
);
