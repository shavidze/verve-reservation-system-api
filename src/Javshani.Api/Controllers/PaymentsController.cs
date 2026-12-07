namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Payments;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/payments")]
[Authorize]
public class PaymentsController : BaseApiController
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet("unpaid")]
    public async Task<ActionResult<ApiResponse<List<UnpaidAppointmentDto>>>> GetUnpaidAppointments(
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null,
        [FromQuery] int? specialistId = null)
        => OkResponse(await _paymentService.GetUnpaidAppointmentsAsync(startDate, endDate, specialistId));

    [HttpPost("mark")]
    public async Task<ActionResult<ApiResponse<bool>>> MarkPayment(MarkPaymentRequest request)
    {
        await _paymentService.MarkPaymentAsync(request, User.IsInRole("SUPERADMIN"));
        return OkResponse(true, "გადახდა მონიშნულია");
    }

    [HttpPost("batch-mark")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> BatchMarkPayment(BatchMarkPaymentRequest request)
    {
        await _paymentService.BatchMarkPaymentAsync(request);
        return OkResponse(true, "ჯგუფური გადახდა მონიშნულია");
    }
}
