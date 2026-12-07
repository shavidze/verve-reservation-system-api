namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Analytics;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/analytics")]
[Authorize(Roles = "SUPERADMIN")]
public class AnalyticsController : BaseApiController
{
    private readonly IAnalyticsService _analyticsService;

    public AnalyticsController(IAnalyticsService analyticsService)
    {
        _analyticsService = analyticsService;
    }

    [HttpGet("top-clients")]
    public async Task<ActionResult<ApiResponse<TopClientsResult>>> GetTopClients(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] int top = 20)
        => OkResponse(await _analyticsService.GetTopClientsAsync(startDate, endDate, top));

    [HttpGet("passive-clients")]
    public async Task<ActionResult<ApiResponse<List<PassiveClientDto>>>> GetPassiveClients(
        [FromQuery] int inactiveDays = 30)
        => OkResponse(await _analyticsService.GetPassiveClientsAsync(inactiveDays));

    [HttpGet("specialist-performance")]
    public async Task<ActionResult<ApiResponse<List<SpecialistPerformanceDto>>>> GetSpecialistPerformance(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate)
        => OkResponse(await _analyticsService.GetSpecialistPerformanceAsync(startDate, endDate));

    [HttpGet("client-retention")]
    public async Task<ActionResult<ApiResponse<ClientRetentionResult>>> GetClientRetention(
        [FromQuery] DateTime startDate,
        [FromQuery] DateTime endDate,
        [FromQuery] int? specialistId,
        [FromQuery] List<int>? serviceIds)
        => OkResponse(await _analyticsService.GetClientRetentionAsync(startDate, endDate, specialistId, serviceIds));
}
