namespace Javshani.Application.Interfaces;

using Javshani.Application.DTOs.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request);
    Task<UserDto?> GetUserByIdAsync(int userId);
}
