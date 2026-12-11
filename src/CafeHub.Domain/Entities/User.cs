using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

public class User : Entity
{
    public string Username { get; private set; } = string.Empty;
    public string FullName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public UserRole Role { get; private set; }

    /// <summary>false = bị Admin khóa / vô hiệu hóa (BR-06).</summary>
    public bool IsActive { get; private set; } = true;

    public int FailedLoginCount { get; private set; }

    /// <summary>Khóa tạm tự động khi đăng nhập sai nhiều lần (BR-02).</summary>
    public DateTime? LockoutUntil { get; private set; }

    /// <summary>Tăng mỗi khi đổi quyền/khóa/đổi mật khẩu → token cũ bị vô hiệu ngay (BR-03).</summary>
    public int TokenVersion { get; private set; }

    public DateTime CreatedAt { get; private set; }

    private User() { }

    public User(string username, string fullName, string passwordHash, UserRole role, DateTime createdAt)
    {
        Username = NormalizeUsername(username);
        FullName = Guard.Required(fullName, "Họ tên");
        PasswordHash = passwordHash;
        Role = role;
        CreatedAt = createdAt;
    }

    public static string NormalizeUsername(string? username)
    {
        var u = Guard.Required(username, "Tên đăng nhập", 50).ToLowerInvariant();
        if (u.Length < 3 || !u.All(c => char.IsLetterOrDigit(c) || c is '_' or '.' or '-'))
            throw new ValidationException("Tên đăng nhập 3–50 ký tự, chỉ gồm chữ, số, '_', '.', '-'.");
        return u;
    }

    public bool IsLockedOut(DateTime now) => LockoutUntil.HasValue && LockoutUntil.Value > now;

    /// <summary>Đăng nhập sai: tăng bộ đếm, đủ ngưỡng thì khóa tạm.</summary>
    public void RegisterFailedLogin(DateTime now, int maxAttempts, int lockoutMinutes)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxAttempts)
        {
            LockoutUntil = now.AddMinutes(lockoutMinutes);
            FailedLoginCount = 0;
        }
    }

    public void RegisterSuccessfulLogin()
    {
        FailedLoginCount = 0;
        LockoutUntil = null;
    }

    public void SetPassword(string passwordHash)
    {
        PasswordHash = passwordHash;
        TokenVersion++;
    }

    public void Update(string fullName, UserRole role)
    {
        FullName = Guard.Required(fullName, "Họ tên");
        if (Role != role)
        {
            Role = role;
            TokenVersion++;
        }
    }

    public void Disable()
    {
        IsActive = false;
        TokenVersion++;
    }

    public void Enable()
    {
        IsActive = true;
        FailedLoginCount = 0;
        LockoutUntil = null;
    }
}
