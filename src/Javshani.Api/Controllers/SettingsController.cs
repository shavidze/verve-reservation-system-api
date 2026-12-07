namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Settings;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/settings")]
[Authorize]
public class SettingsController : BaseApiController
{
    private readonly ISettingService _settingService;

    public SettingsController(ISettingService settingService)
    {
        _settingService = settingService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<SettingDto>>>> GetSettings()
        => OkResponse(await _settingService.GetAllSettingsAsync());

    [HttpGet("{key}")]
    public async Task<ActionResult<ApiResponse<SettingDto>>> GetSetting(string key)
        => OkResponse(await _settingService.GetSettingAsync(key));

    [HttpPut("{key}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<SettingDto>>> UpsertSetting(string key, UpsertSettingRequest request)
        => OkResponse(await _settingService.UpsertSettingAsync(key, request.Value));
}
