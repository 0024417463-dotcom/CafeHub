using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Application.Abstractions;

/// <summary>Người dùng đang gọi API (lấy từ JWT ở tầng Api).</summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }
    Guid UserId { get; }
    string Username { get; }
    UserRole Role { get; }
}

public static class CurrentUserExtensions
{
    public static bool IsAdmin(this ICurrentUser user) => user.Role == UserRole.Admin;

    public static void RequireAdmin(this ICurrentUser user)
    {
        if (!user.IsAdmin()) throw new ForbiddenException("Chức năng chỉ dành cho Quản trị.");
    }
}
