namespace Javshani.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Api.Filters;
using Javshani.Application.DTOs.EhrConnection;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

[RequiresModule(ModuleKeys.MedicalRecord)]
[Route("api/ehr-connection")]
[Authorize(Roles = "SUPERADMIN")]
public class EhrConnectionController : BaseApiController
{
    private readonly IEhrConnectionService _ehrConnectionService;

    public EhrConnectionController(IEhrConnectionService ehrConnectionService)
    {
        _ehrConnectionService = ehrConnectionService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<EhrConnectionDto>>> Get()
        => OkResponse(await _ehrConnectionService.GetAsync());

    [HttpPut]
    public async Task<ActionResult<ApiResponse<EhrConnectionDto>>> Save(SaveEhrConnectionRequest request)
        => OkResponse(await _ehrConnectionService.SaveAsync(request, User.FindFirstValue("displayName") ?? ""));

    [HttpGet("classifications")]
    public async Task<ActionResult<ApiResponse<List<Dictionary<string, string>>>>> GetClassificationList()
        => OkResponse(await _ehrConnectionService.GetClassificationListAsync());

    [HttpGet("classifications/{classId:int}")]
    public async Task<ActionResult<ApiResponse<List<Dictionary<string, string>>>>> GetClassification(int classId)
        => OkResponse(await _ehrConnectionService.GetClassificationAsync(classId));
}
