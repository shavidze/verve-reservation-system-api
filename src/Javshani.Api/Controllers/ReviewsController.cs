namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Api.Filters;
using Javshani.Application.DTOs.Reviews;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;
using Javshani.Common.Tenancy;

[RequiresModule(ModuleKeys.Reviews)]
[Route("api/reviews")]
[Authorize]
public class ReviewsController : BaseApiController
{
    private readonly IReviewService _reviewService;

    public ReviewsController(IReviewService reviewService)
    {
        _reviewService = reviewService;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponse<PagedResult<AdminReviewDto>>>> GetReviews(
        [FromQuery] ReviewFilterRequest filter)
        => OkResponse(await _reviewService.GetSubmittedAsync(filter));
}
