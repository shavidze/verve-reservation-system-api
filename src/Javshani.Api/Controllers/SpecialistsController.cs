namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Services;
using Javshani.Application.DTOs.Specialists;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/specialists")]
[Authorize]
public class SpecialistsController : BaseApiController
{
    private readonly ISpecialistService _specialistService;

    public SpecialistsController(ISpecialistService specialistService)
    {
        _specialistService = specialistService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<SpecialistDto>>>> GetSpecialists([FromQuery] bool activeOnly = false)
        => OkResponse(await _specialistService.GetSpecialistsAsync(activeOnly));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<SpecialistDetailDto>>> GetSpecialist(int id)
        => OkResponse(await _specialistService.GetSpecialistByIdAsync(id));

    [HttpGet("{id:int}/services")]
    public async Task<ActionResult<ApiResponse<List<ServiceDto>>>> GetSpecialistServices(int id)
        => OkResponse(await _specialistService.GetServicesBySpecialistAsync(id));

    [HttpPost]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<SpecialistDto>>> CreateSpecialist(CreateSpecialistRequest request)
        => CreatedResponse(await _specialistService.CreateSpecialistAsync(request));

    [HttpPut("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<SpecialistDto>>> UpdateSpecialist(int id, UpdateSpecialistRequest request)
        => OkResponse(await _specialistService.UpdateSpecialistAsync(id, request));

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "SUPERADMIN")]
    public async Task<ActionResult<ApiResponse<bool>>> DeleteSpecialist(int id)
    {
        await _specialistService.DeleteSpecialistAsync(id);
        return OkResponse(true, "სპეციალისტი წაიშალა");
    }
}
