namespace Javshani.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Appointments;
using Javshani.Application.DTOs.Discounts;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/appointments")]
[Authorize]
public class AppointmentsController : BaseApiController
{
    private readonly IAppointmentService _appointmentService;

    private readonly IDiscountService _discountService;

    public AppointmentsController(IAppointmentService appointmentService, IDiscountService discountService)
    {
        _appointmentService = appointmentService;
        _discountService = discountService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<AppointmentDto>>>> GetAppointments([FromQuery] AppointmentFilterRequest filter)
        => OkResponse(await _appointmentService.GetAppointmentsAsync(filter));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<AppointmentDetailDto>>> GetAppointment(int id)
        => OkResponse(await _appointmentService.GetAppointmentByIdAsync(id));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> CreateAppointment(CreateAppointmentRequest request)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        var userName = User.FindFirstValue("displayName") ?? "";
        // Both ADMIN and SUPERADMIN can apply manual discounts at payment time.
        // Only DiscountCode creation (POST /api/discounts) is SUPERADMIN-only.
        return CreatedResponse(await _appointmentService.CreateAppointmentAsync(request, userId, userName));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<AppointmentDto>>> UpdateAppointment(int id, UpdateAppointmentRequest request)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        var userName = User.FindFirstValue("displayName") ?? "";
        var isSuperAdmin = User.IsInRole("SUPERADMIN");
        return OkResponse(await _appointmentService.UpdateAppointmentAsync(id, request, userId, userName, isSuperAdmin));
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteAppointment(int id)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        var userName = User.FindFirstValue("displayName") ?? "";
        await _appointmentService.DeleteAppointmentAsync(id, userId, userName);
        return OkResponse(true, "ჯავშანი წაიშალა");
    }

    // Apply a manual (ad-hoc) discount directly to an appointment — ADMIN + SUPERADMIN.
    // Code-based discount distribution is gated at DiscountCode CREATE (SUPERADMIN-only),
    // but applying a % at payment time is an operational decision available to all admins.
    [HttpPost("{id:int}/discount")]
    public async Task<ActionResult<ApiResponse<bool>>> ApplyManualDiscount(int id, ApplyManualDiscountRequest request)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        var userName = User.FindFirstValue("displayName") ?? "";

        var detail = await _appointmentService.GetAppointmentByIdAsync(id);
        var totalPrice = detail.Services.Sum(s => s.Price);
        await _discountService.ApplyManualAsync(
            id,
            new ManualDiscountDto(request.Type, request.Value, request.Reason),
            totalPrice,
            userId,
            userName);
        return OkResponse(true, "ფასდაკლება გამოყენდა");
    }

    // Remove any discount (code-based or manual) from an appointment — ADMIN + SUPERADMIN
    [HttpDelete("{id:int}/discount")]
    public async Task<ActionResult<ApiResponse<bool>>> RemoveDiscount(int id)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        var userName = User.FindFirstValue("displayName") ?? "";
        await _discountService.RemoveAsync(id, userId, userName);
        return OkResponse(true, "ფასდაკლება მოიხსნა");
    }

    [HttpGet("calendar")]
    public async Task<ActionResult<ApiResponse<List<AppointmentDto>>>> GetCalendar(
        [FromQuery] DateTime startDate, [FromQuery] DateTime endDate,
        [FromQuery] int? specialistId = null, [FromQuery] string? status = null)
        => OkResponse(await _appointmentService.GetByDateRangeAsync(startDate, endDate, specialistId, status));

    [HttpGet("{id:int}/history")]
    public async Task<ActionResult<ApiResponse<List<AppointmentHistoryDto>>>> GetHistory(int id)
        => OkResponse(await _appointmentService.GetAppointmentHistoryAsync(id));
}
