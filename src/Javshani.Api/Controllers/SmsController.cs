namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Sms;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Domain.Enums;

[Route("api/sms")]
[Authorize]
public class SmsController : BaseApiController
{
    private readonly ISmsService _smsService;
    private readonly ISmsQueueService _smsQueueService;
    private readonly ISmsReminderEnqueuer _smsReminderEnqueuer;

    public SmsController(
        ISmsService smsService,
        ISmsQueueService smsQueueService,
        ISmsReminderEnqueuer smsReminderEnqueuer)
    {
        _smsService = smsService;
        _smsQueueService = smsQueueService;
        _smsReminderEnqueuer = smsReminderEnqueuer;
    }

    [HttpGet("status")]
    public async Task<ActionResult<ApiResponse<SmsQueueStatusDto>>> GetQueueStatus()
        => OkResponse(await _smsQueueService.GetQueueStatusAsync());

    [HttpPost("test")]
    public async Task<ActionResult<ApiResponse<bool>>> SendTest([FromBody] SendTestSmsDto dto)
    {
        await _smsService.SendSmsAsync(dto.Phone, dto.Message);
        return OkResponse(true, "SMS გაიგზავნა");
    }

    [HttpPut("enabled")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> SetEnabled([FromBody] SetSmsEnabledRequest request)
    {
        await _smsQueueService.SetSmsEnabledAsync(request.Enabled);
        var message = request.Enabled ? "SMS გაგზავნა ჩართულია" : "SMS გაგზავნა გათიშულია";
        return OkResponse(request.Enabled, message);
    }

    [HttpGet("template/{type}")]
    public async Task<ActionResult<ApiResponse<SmsTemplateDto>>> GetTemplate(ReminderType type)
        => OkResponse(await _smsReminderEnqueuer.GetTemplateAsync(type));

    [HttpPost("reminders/send-now")]
    public async Task<ActionResult<ApiResponse<SendRemindersResultDto>>> SendReminders(
        [FromBody] SendRemindersRequest request)
    {
        var result = await _smsReminderEnqueuer.SendManualRemindersAsync(
            request.AppointmentIds, request.Type);
        var msg = $"გაგზავნილია: {result.Sent}, ჩაიშალა: {result.Failed}";
        return OkResponse(result, msg);
    }
}
