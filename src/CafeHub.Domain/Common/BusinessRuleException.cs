namespace CafeHub.Domain.Common;

/// <summary>Vi phạm quy tắc nghiệp vụ hoặc xung đột trạng thái → HTTP 409.</summary>
public class BusinessRuleException : Exception
{
    public string Code { get; }

    public BusinessRuleException(string code, string message) : base(message)
    {
        Code = code;
    }
}

/// <summary>Dữ liệu đầu vào không hợp lệ → HTTP 400.</summary>
public class ValidationException : Exception
{
    public string Code { get; }

    public ValidationException(string message, string code = ErrorCodes.ValidationFailed) : base(message)
    {
        Code = code;
    }
}

/// <summary>Đã đăng nhập nhưng không đủ quyền cho thao tác nghiệp vụ → HTTP 403.</summary>
public class ForbiddenException : Exception
{
    public string Code { get; }

    public ForbiddenException(string message, string code = ErrorCodes.Forbidden) : base(message)
    {
        Code = code;
    }
}

/// <summary>Tài khoản đang bị khóa tạm vì đăng nhập sai nhiều lần → HTTP 423.</summary>
public class AccountLockedException : Exception
{
    public DateTime LockedUntil { get; }

    public AccountLockedException(DateTime lockedUntil)
        : base("Tài khoản đang bị khóa tạm do đăng nhập sai nhiều lần. Vui lòng thử lại sau.")
    {
        LockedUntil = lockedUntil;
    }
}

/// <summary>Sai thông tin đăng nhập hoặc token không hợp lệ → HTTP 401.</summary>
public class InvalidCredentialsException : Exception
{
    public InvalidCredentialsException(string? message = null)
        : base(message ?? "Tên đăng nhập hoặc mật khẩu không đúng.") { }
}
