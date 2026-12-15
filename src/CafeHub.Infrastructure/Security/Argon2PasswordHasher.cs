using System.Security.Cryptography;
using System.Text;
using CafeHub.Application.Abstractions;
using Konscious.Security.Cryptography;

namespace CafeHub.Infrastructure.Security;

/// <summary>
/// Băm mật khẩu bằng Argon2id (khuyến nghị OWASP) với salt ngẫu nhiên 16 byte.
/// Hỗ trợ xác thực ngược mật khẩu cũ định dạng BCrypt ($2a$/$2b$/$2y$) nếu có trong CSDL.
/// </summary>
public sealed class Argon2PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 3;
    private const int MemorySizeKb = 32768; // 32 MB
    private const int DegreeOfParallelism = 2;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = ComputeHash(password, salt, Iterations, MemorySizeKb, DegreeOfParallelism);
        return $"$argon2id$v=19$m={MemorySizeKb},t={Iterations},p={DegreeOfParallelism}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public bool Verify(string password, string hash)
    {
        if (string.IsNullOrWhiteSpace(password) || string.IsNullOrWhiteSpace(hash))
            return false;

        // Tương thích ngược nếu dữ liệu cũ đang lưu BCrypt
        if (hash.StartsWith("$2a$", StringComparison.Ordinal)
            || hash.StartsWith("$2b$", StringComparison.Ordinal)
            || hash.StartsWith("$2y$", StringComparison.Ordinal))
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }

        if (!hash.StartsWith("$argon2id$", StringComparison.Ordinal))
            return false;

        var parts = hash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5)
            return false;

        var paramParts = parts[2].Split(',');
        if (paramParts.Length != 3)
            return false;

        if (!int.TryParse(paramParts[0].AsSpan(2), out var mem)
            || !int.TryParse(paramParts[1].AsSpan(2), out var iter)
            || !int.TryParse(paramParts[2].AsSpan(2), out var parallel))
            return false;

        byte[] salt;
        byte[] expected;
        try
        {
            salt = Convert.FromBase64String(parts[3]);
            expected = Convert.FromBase64String(parts[4]);
        }
        catch (FormatException)
        {
            return false;
        }

        var actual = ComputeHash(password, salt, iter, mem, parallel);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static byte[] ComputeHash(string password, byte[] salt, int iterations, int memorySizeKb, int parallelism)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            Iterations = iterations,
            MemorySize = memorySizeKb,
            DegreeOfParallelism = parallelism
        };
        return argon2.GetBytes(HashSize);
    }
}
