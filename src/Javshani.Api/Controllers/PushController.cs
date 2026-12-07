namespace Javshani.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Push;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/push")]
[Authorize(Roles = "ADMIN,SUPERADMIN")]
public class PushController : BaseApiController
{
    private readonly IPushNotificationService _pushService;

    public PushController(IPushNotificationService pushService)
    {
        _pushService = pushService;
    }

    [HttpGet("public-key")]
    public ActionResult<ApiResponse<string>> GetPublicKey()
        => OkResponse(_pushService.GetPublicKey());

    [HttpPost("subscribe")]
    public async Task<ActionResult<ApiResponse<bool>>> Subscribe([FromBody] PushSubscribeRequest request)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        await _pushService.SubscribeAsync(userId, request);
        return OkResponse(true);
    }

    [HttpPost("unsubscribe")]
    public async Task<ActionResult<ApiResponse<bool>>> Unsubscribe([FromBody] PushUnsubscribeRequest request)
    {
        await _pushService.UnsubscribeAsync(request.Endpoint);
        return OkResponse(true);
    }
}
