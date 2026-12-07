namespace Javshani.Api.Controllers;

using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Javshani.Application.DTOs.Auth;
using Javshani.Application.Interfaces;
using Javshani.Common.Models;

[Route("api/auth")]
public class AuthController : BaseApiController
{
    private readonly IAuthService _authService;
    private readonly IWebHostEnvironment _env;

    public AuthController(IAuthService authService, IWebHostEnvironment env)
    {
        _authService = authService;
        _env = env;
    }

    private CookieOptions GetAuthCookieOptions() => new()
    {
        HttpOnly = true,
        Secure = !_env.IsDevelopment(),
        SameSite = _env.IsDevelopment() ? SameSiteMode.Lax : SameSiteMode.None,
        Expires = DateTimeOffset.UtcNow.AddDays(7),
        Path = "/"
    };

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<LoginResponse>>> Login(LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);

        Response.Cookies.Append("auth-token", result.Token, GetAuthCookieOptions());

        return OkResponse(result);
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public ActionResult<ApiResponse<string>> Logout()
    {
        Response.Cookies.Delete("auth-token", new CookieOptions { Path = "/" });
        return OkResponse("გასვლა წარმატებით");
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<ApiResponse<UserDto>>> GetCurrentUser()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userIdClaim is null || !int.TryParse(userIdClaim, out var userId))
            return Unauthorized();

        var user = await _authService.GetUserByIdAsync(userId);
        if (user is null)
            return Unauthorized();

        return OkResponse(user);
    }
}
