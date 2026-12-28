namespace Javshani.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Api.Filters;
using Javshani.Application.DTOs.VisitRecords;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

[RequiresModule(ModuleKeys.MedicalRecord)]
[Route("api/visit-records")]
[Authorize(Roles = "ADMIN,SUPERADMIN")]
public class VisitRecordsController : BaseApiController
{
    private readonly IVisitRecordService _visitRecordService;

    public VisitRecordsController(IVisitRecordService visitRecordService)
    {
        _visitRecordService = visitRecordService;
    }

    private int UserId => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    private string UserName => User.FindFirstValue("displayName") ?? "";

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<VisitRecordListItemDto>>>> GetList(
        [FromQuery] VisitRecordFilterRequest filter)
        => OkResponse(await _visitRecordService.GetListAsync(filter));

    [HttpGet("summary")]
    public async Task<ActionResult<ApiResponse<VisitRecordSummaryDto>>> GetSummary()
        => OkResponse(await _visitRecordService.GetSummaryAsync());

    [HttpGet("access-log")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<PagedResult<VisitRecordAccessLogDto>>>> GetAccessLog(
        [FromQuery] VisitRecordAccessLogFilterRequest filter)
        => OkResponse(await _visitRecordService.GetAccessLogAsync(filter));

    [HttpGet("{appointmentId:int}")]
    public async Task<ActionResult<ApiResponse<VisitRecordDetailDto>>> GetByAppointment(int appointmentId)
        => OkResponse(await _visitRecordService.GetByAppointmentAsync(appointmentId, UserId, UserName));

    [HttpPut("{appointmentId:int}")]
    public async Task<ActionResult<ApiResponse<VisitRecordDetailDto>>> Save(
        int appointmentId, SaveVisitRecordRequest request)
        => OkResponse(await _visitRecordService.SaveAsync(appointmentId, request, UserId, UserName));

    [HttpPost("{appointmentId:int}/submitted")]
    public async Task<ActionResult<ApiResponse<VisitRecordDetailDto>>> MarkSubmitted(
        int appointmentId, MarkSubmittedRequest request)
        => OkResponse(await _visitRecordService.MarkSubmittedAsync(appointmentId, request, UserId, UserName));

    [HttpPost("{appointmentId:int}/exempt")]
    public async Task<ActionResult<ApiResponse<VisitRecordDetailDto>>> MarkExempt(
        int appointmentId, MarkExemptRequest request)
        => OkResponse(await _visitRecordService.MarkExemptAsync(appointmentId, request, UserId, UserName));

    [HttpPost("{appointmentId:int}/reopen")]
    public async Task<ActionResult<ApiResponse<VisitRecordDetailDto>>> Reopen(int appointmentId)
        => OkResponse(await _visitRecordService.ReopenAsync(appointmentId, UserId, UserName));

    [HttpGet("patients/{clientId:int}")]
    public async Task<ActionResult<ApiResponse<PatientIdentityDto>>> GetPatient(int clientId)
        => OkResponse(await _visitRecordService.GetPatientAsync(clientId, UserId, UserName));

    [HttpPut("patients/{clientId:int}")]
    public async Task<ActionResult<ApiResponse<PatientIdentityDto>>> SavePatient(
        int clientId, PatientIdentityDto request)
        => OkResponse(await _visitRecordService.SavePatientAsync(clientId, request, UserId, UserName));

    [HttpGet("doctors")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<List<DoctorIdentityDto>>>> GetDoctors()
        => OkResponse(await _visitRecordService.GetDoctorsAsync(UserId, UserName));

    [HttpPut("doctors/{specialistId:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<DoctorIdentityDto>>> SaveDoctor(
        int specialistId, SaveDoctorIdentityRequest request)
        => OkResponse(await _visitRecordService.SaveDoctorAsync(specialistId, request, UserId, UserName));

    [HttpGet("service-codes")]
    public async Task<ActionResult<ApiResponse<List<ServiceCodeDto>>>> GetServiceCodes()
        => OkResponse(await _visitRecordService.GetServiceCodesAsync());

    [HttpPut("service-codes/{serviceId:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<ServiceCodeDto>>> SaveServiceCode(
        int serviceId, SaveServiceCodeRequest request)
        => OkResponse(await _visitRecordService.SaveServiceCodeAsync(serviceId, request));
}
