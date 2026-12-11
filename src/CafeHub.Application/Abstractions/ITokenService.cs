using CafeHub.Domain.Entities;

namespace CafeHub.Application.Abstractions;

public interface ITokenService
{
    /// <summary>Tạo JWT chứa userId, role, tokenVersion (BR-03).</summary>
    (string Token, DateTime ExpiresAt) CreateToken(User user);
}
