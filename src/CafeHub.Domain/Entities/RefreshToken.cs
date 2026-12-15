using CafeHub.Domain.Common;

namespace CafeHub.Domain.Entities;

/// <summary>
/// Refresh token lưu dưới dạng SHA-256 hash trong CSDL, hỗ trợ rotation và thu hồi khi logout/đổi mật khẩu.
/// </summary>
public class RefreshToken : Entity
{
    public Guid UserId { get; private set; }
    public string TokenHash { get; private set; } = string.Empty;
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public DateTime? RevokedAt { get; private set; }
    public string? ReplacedByTokenHash { get; private set; }

    public User User { get; private set; } = null!;

    private RefreshToken() { }

    public RefreshToken(Guid userId, string tokenHash, DateTime createdAt, DateTime expiresAt)
    {
        if (string.IsNullOrWhiteSpace(tokenHash))
            throw new ValidationException("Token hash không được rỗng.");
        if (expiresAt <= createdAt)
            throw new ValidationException("Thời điểm hết hạn phải sau thời điểm tạo.");

        UserId = userId;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public bool IsRevoked => RevokedAt.HasValue;
    public bool IsExpired(DateTime now) => now >= ExpiresAt;
    public bool IsActive(DateTime now) => !IsRevoked && !IsExpired(now);

    public void Revoke(DateTime now, string? replacedByTokenHash = null)
    {
        if (RevokedAt.HasValue) return;
        RevokedAt = now;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
