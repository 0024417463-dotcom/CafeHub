using CafeHub.Domain.Entities;

namespace CafeHub.Application.Abstractions;

public interface ITokenService
{
    /// <summary>Tạo JWT chứa userId, role, tokenVersion (BR-03).</summary>
    (string Token, DateTime ExpiresAt) CreateToken(User user);

    /// <summary>Sinh refresh token ngẫu nhiên (opaque) và thời điểm hết hạn.</summary>
    (string RawToken, string TokenHash, DateTime ExpiresAt) CreateRefreshToken();

    /// <summary>Băm refresh token bằng SHA-256 để tra cứu trong CSDL.</summary>
    string HashRefreshToken(string rawToken);
}
