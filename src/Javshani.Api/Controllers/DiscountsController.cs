namespace Javshani.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Api.Filters;
using Javshani.Application.DTOs.Discounts;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

[RequiresModule(ModuleKeys.Discounts)]
[Route("api/discounts")]
[Authorize]
public class DiscountsController : BaseApiController
{
    private readonly IDiscountService _discountService;

    public DiscountsController(IDiscountService discountService)
    {
        _discountService = discountService;
    }

    // All discount endpoints are now available to ADMIN + SUPERADMIN.
    // Audit log (AppointmentHistory) records who applied/removed every discount.

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<DiscountCodeDto>>>> GetAll()
        => OkResponse(await _discountService.GetAllAsync());

    [HttpPost]
    public async Task<ActionResult<ApiResponse<DiscountCodeDto>>> Create(CreateDiscountRequest request)
    {
        var userId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid) ? uid : 0;
        return CreatedResponse(await _discountService.CreateAsync(request, userId));
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<bool>>> Deactivate(int id)
    {
        await _discountService.DeactivateAsync(id);
        return OkResponse(true, "კოდი გამორთულია");
    }

    [HttpPost("validate")]
    public async Task<ActionResult<ApiResponse<ValidateDiscountResponse>>> Validate(ValidateDiscountRequest request)
        => OkResponse(await _discountService.ValidateAsync(request));

    [HttpGet("report")]
    public async Task<ActionResult<ApiResponse<DiscountReportDto>>> GetReport(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
        => OkResponse(await _discountService.GetReportAsync(startDate, endDate));
}
