using CafeHub.Application.Abstractions;

namespace CafeHub.Infrastructure.Security;

public class BcryptPasswordHasher : IPasswordHasher
{
    private const int WorkFactor = 11;

    public string Hash(string password) => BCrypt.Net.BCrypt.HashPassword(password, WorkFactor);

    public bool Verify(string password, string hash) => BCrypt.Net.BCrypt.Verify(password, hash);
}

public class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
