namespace Javshani.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Api.Filters;
using Javshani.Application.DTOs.EpilationReminders;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

[RequiresModule(ModuleKeys.Recall)]
[Route("api/epilation-reminders")]
[Authorize(Roles = "ADMIN,SUPERADMIN")]
public class EpilationRemindersController : BaseApiController
{
    private readonly IEpilationReminderService _epilationReminderService;

    public EpilationRemindersController(IEpilationReminderService epilationReminderService)
    {
        _epilationReminderService = epilationReminderService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<EpilationReminderDto>>>> GetDue()
        => OkResponse(await _epilationReminderService.GetDueAsync());

    [HttpPost("{appointmentId:int}/called")]
    public async Task<ActionResult<ApiResponse<bool>>> MarkCalled(int appointmentId)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        var userName = User.FindFirstValue("displayName") ?? "";
        await _epilationReminderService.MarkCalledAsync(appointmentId, userId, userName);
        return OkResponse(true, "მონიშნულია დარეკილად");
    }
}
