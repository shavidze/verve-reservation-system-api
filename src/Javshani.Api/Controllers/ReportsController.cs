namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Reports;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/reports")]
[Authorize(Roles = "SUPERADMIN")]
public class ReportsController : BaseApiController
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<FullReportDto>>> GetFullReport([FromQuery] ReportFilterRequest filter)
        => OkResponse(await _reportService.GetFullReportAsync(filter));

    [HttpGet("revenue")]
    public async Task<ActionResult<ApiResponse<RevenueReportDto>>> GetRevenueReport([FromQuery] ReportFilterRequest filter)
        => OkResponse(await _reportService.GetRevenueReportAsync(filter));

    [HttpGet("procedures")]
    public async Task<ActionResult<ApiResponse<List<ProcedureReportItemDto>>>> GetProcedureReport([FromQuery] ReportFilterRequest filter)
        => OkResponse(await _reportService.GetProcedureReportAsync(filter));

    [HttpGet("products")]
    public async Task<ActionResult<ApiResponse<List<ProductUsageReportItemDto>>>> GetProductUsageReport([FromQuery] ReportFilterRequest filter)
        => OkResponse(await _reportService.GetProductUsageReportAsync(filter));
}
