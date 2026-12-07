namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Api.Filters;
using Javshani.Application.DTOs.Reviews;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

[RequiresModule(ModuleKeys.Reviews)]
[Route("api/public/reviews")]
public class PublicReviewsController : BaseApiController
{
    private readonly IReviewService _reviewService;

    public PublicReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet("{token}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<PublicReviewDto>>> GetByToken(string token)
        => OkResponse(await _reviewService.GetByTokenAsync(token));

    [HttpPost("{token}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<bool>>> Submit(string token, [FromBody] SubmitReviewRequest request)
        => OkResponse(await _reviewService.SubmitAsync(token, request), "შეფასება მიღებულია");
}
