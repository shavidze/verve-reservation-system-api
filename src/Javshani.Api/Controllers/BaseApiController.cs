namespace Javshani.Api.Controllers;

using Microsoft.AspNetCore.Mvc;
using Javshani.Common.Models;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    protected ActionResult<ApiResponse<T>> OkResponse<T>(T data, string? message = null)
        => Ok(ApiResponse<T>.Ok(data, message));

    protected ActionResult<ApiResponse<T>> CreatedResponse<T>(T data, string? message = null)
        => StatusCode(201, ApiResponse<T>.Ok(data, message));
}
