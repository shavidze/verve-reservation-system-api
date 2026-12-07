namespace Javshani.Application.Services;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Javshani.Application.Configuration;
using Javshani.Application.DTOs.Auth;
using Javshani.Application.Interfaces;
using Javshani.Common.Exceptions;
using Javshani.Common.Tenancy;
using Javshani.Domain.Entities;
using Javshani.Persistence;

public class AuthService : IAuthService
{
    private readonly TenantDbContext _db;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthService> _logger;
    private readonly ITenantContext _tenant;

    public AuthService(
        TenantDbContext db,
        IOptions<JwtSettings> jwtSettings,
        ILogger<AuthService> logger,
        ITenantContext tenant)
    {
        _db = db;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
        _tenant = tenant;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request)
    {
        var user = await _db.User
            .FirstOrDefaultAsync(u => u.Username == request.Username && u.IsActive);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("არასწორი მომხმარებელი ან პაროლი");

        var token = GenerateJwtToken(user);
        _logger.LogInformation("მომხმარებელი შევიდა: {Username}", user.Username);

        return new LoginResponse(token, MapToDto(user));
    }

    public async Task<UserDto?> GetUserByIdAsync(int userId)
    {
        var user = await _db.User.FindAsync(userId);
        return user is null ? null : MapToDto(user);
    }

    private string GenerateJwtToken(User user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Role, user.Role.ToString().ToUpperInvariant()),
            new Claim("displayName", user.DisplayName),
            new Claim(TenantClaims.Tenant, _tenant.Required.Slug)
        };

        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(4).AddDays(_jwtSettings.ExpirationDays),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static UserDto MapToDto(User user) => new(
        user.Id,
        user.Username,
        user.Role.ToString().ToUpperInvariant(),
        user.DisplayName
    );
}
