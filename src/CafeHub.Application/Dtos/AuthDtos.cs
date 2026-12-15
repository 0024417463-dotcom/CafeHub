using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;

namespace CafeHub.Application.Dtos;

public record LoginRequest(string Username, string Password);

public record LoginResponse(
    string AccessToken,
    DateTime ExpiresAt,
    UserDto User,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);

public record RefreshTokenRequest(string RefreshToken);

public record LogoutRequest(string? RefreshToken = null);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record UserDto(
    Guid Id,
    string Username,
    string FullName,
    UserRole Role,
    bool IsActive,
    DateTime? LockoutUntil,
    DateTime CreatedAt)
{
    public static UserDto From(User u) =>
        new(u.Id, u.Username, u.FullName, u.Role, u.IsActive, u.LockoutUntil, u.CreatedAt);
}

public record CreateUserRequest(string Username, string FullName, string Password, UserRole Role);

public record UpdateUserRequest(string FullName, UserRole Role);

public record ResetPasswordRequest(string NewPassword);
