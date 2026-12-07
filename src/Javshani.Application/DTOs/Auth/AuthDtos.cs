namespace Javshani.Application.DTOs.Auth;

public record LoginRequest(
    string Username,
    string Password
);

public record LoginResponse(
    string Token,
    UserDto User
);

public record UserDto(
    int Id,
    string Username,
    string Role,
    string DisplayName
);
