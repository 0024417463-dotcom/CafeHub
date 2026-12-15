using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Common;
using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Application.Services;

public class AuthService
{
    private readonly IAppDbContext _db;
    private readonly IPasswordHasher _hasher;
    private readonly ITokenService _tokens;
    private readonly IClock _clock;
    private readonly ICurrentUser _current;
    private readonly SettingsAndAuditService _audit;

    public AuthService(IAppDbContext db, IPasswordHasher hasher, ITokenService tokens,
        IClock clock, ICurrentUser current, SettingsAndAuditService audit)
    {
        _db = db;
        _hasher = hasher;
        _tokens = tokens;
        _clock = clock;
        _current = current;
        _audit = audit;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest req, CancellationToken ct = default)
    {
        var username = req.Username?.Trim().ToLowerInvariant() ?? string.Empty;
        if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(req.Password))
            throw new InvalidCredentialsException();

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == username, ct);
        if (user is null)
            throw new InvalidCredentialsException();

        if (!user.IsActive)
            throw new BusinessRuleException(ErrorCodes.AccountDisabled, "Tài khoản đã bị vô hiệu hóa.");

        var now = _clock.UtcNow;
        if (user.IsLockedOut(now))
            throw new AccountLockedException(user.LockoutUntil!.Value);

        if (!_hasher.Verify(req.Password, user.PasswordHash))
        {
            var maxAttempts = await _audit.GetIntAsync("Auth.MaxFailedAttempts", ct);
            var lockoutMinutes = await _audit.GetIntAsync("Auth.LockoutMinutes", ct);
            user.RegisterFailedLogin(now, maxAttempts, lockoutMinutes);

            _audit.Log(user.IsLockedOut(now) ? "AccountLockedOut" : "LoginFailed",
                nameof(User), user.Id, null, new { user.FailedLoginCount, user.LockoutUntil },
                null, user.Id, user.Username);
            await _db.SaveChangesAsync(ct);

            if (user.IsLockedOut(now))
                throw new AccountLockedException(user.LockoutUntil!.Value);
            throw new InvalidCredentialsException();
        }

        user.RegisterSuccessfulLogin();

        var (token, expiresAt) = _tokens.CreateToken(user);
        var (rawRefresh, refreshHash, refreshExpiresAt) = _tokens.CreateRefreshToken();
        _db.RefreshTokens.Add(new RefreshToken(user.Id, refreshHash, now, refreshExpiresAt));
        await _db.SaveChangesAsync(ct);

        return new LoginResponse(token, expiresAt, UserDto.From(user), rawRefresh, refreshExpiresAt);
    }

    /// <summary>Cấp lại Access Token + xoay vòng (rotate) Refresh Token; phát hiện tái sử dụng token cũ sẽ thu hồi toàn bộ phiên.</summary>
    public async Task<LoginResponse> RefreshTokenAsync(RefreshTokenRequest req, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(req.RefreshToken))
            throw new InvalidCredentialsException("Refresh token không hợp lệ.");

        var now = _clock.UtcNow;
        var hash = _tokens.HashRefreshToken(req.RefreshToken.Trim());
        var existing = await _db.RefreshTokens
            .Include(rt => rt.User)
            .FirstOrDefaultAsync(rt => rt.TokenHash == hash, ct);

        if (existing is null)
            throw new InvalidCredentialsException("Refresh token không tồn tại.");

        if (existing.IsRevoked)
        {
            // Phát hiện tái sử dụng refresh token đã bị thu hồi → thu hồi toàn bộ token đang hoạt động của user
            var activeTokens = await _db.RefreshTokens
                .Where(rt => rt.UserId == existing.UserId && rt.RevokedAt == null)
                .ToListAsync(ct);
            foreach (var rt in activeTokens)
                rt.Revoke(now);
            await _db.SaveChangesAsync(ct);
            throw new InvalidCredentialsException("Refresh token đã bị thu hồi. Vui lòng đăng nhập lại.");
        }

        if (existing.IsExpired(now))
            throw new InvalidCredentialsException("Refresh token đã hết hạn. Vui lòng đăng nhập lại.");

        if (!existing.User.IsActive)
            throw new BusinessRuleException(ErrorCodes.AccountDisabled, "Tài khoản đã bị vô hiệu hóa.");

        var (newRaw, newHash, newRefreshExpiresAt) = _tokens.CreateRefreshToken();
        existing.Revoke(now, newHash);
        _db.RefreshTokens.Add(new RefreshToken(existing.UserId, newHash, now, newRefreshExpiresAt));

        var (accessToken, accessExpiresAt) = _tokens.CreateToken(existing.User);
        await _db.SaveChangesAsync(ct);

        return new LoginResponse(accessToken, accessExpiresAt, UserDto.From(existing.User), newRaw, newRefreshExpiresAt);
    }

    /// <summary>Đăng xuất: thu hồi refresh token được gửi lên (hoặc toàn bộ refresh token đang hoạt động của user hiện tại).</summary>
    public async Task LogoutAsync(LogoutRequest? req, CancellationToken ct = default)
    {
        var now = _clock.UtcNow;
        if (!string.IsNullOrWhiteSpace(req?.RefreshToken))
        {
            var hash = _tokens.HashRefreshToken(req.RefreshToken.Trim());
            var token = await _db.RefreshTokens
                .FirstOrDefaultAsync(rt => rt.TokenHash == hash && rt.UserId == _current.UserId, ct);
            if (token is not null && !token.IsRevoked)
            {
                token.Revoke(now);
                await _db.SaveChangesAsync(ct);
            }
            return;
        }

        var active = await _db.RefreshTokens
            .Where(rt => rt.UserId == _current.UserId && rt.RevokedAt == null)
            .ToListAsync(ct);
        foreach (var rt in active)
            rt.Revoke(now);

        if (active.Count > 0)
            await _db.SaveChangesAsync(ct);
    }

    public async Task<UserDto> GetMeAsync(CancellationToken ct = default)
    {
        var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == _current.UserId, ct)
                   ?? throw new NotFoundException("Tài khoản", _current.UserId);
        return UserDto.From(user);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest req, CancellationToken ct = default)
    {
        ValidatePassword(req.NewPassword);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == _current.UserId, ct)
                   ?? throw new NotFoundException("Tài khoản", _current.UserId);

        if (!_hasher.Verify(req.CurrentPassword, user.PasswordHash))
            throw new ValidationException("Mật khẩu hiện tại không đúng.");

        user.SetPassword(_hasher.Hash(req.NewPassword));
        _audit.Log("ChangePassword", nameof(User), user.Id);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<UserDto>> GetUsersAsync(CancellationToken ct = default)
    {
        _current.RequireAdmin();
        return await _db.Users.AsNoTracking()
            .OrderBy(u => u.Username)
            .Select(u => UserDto.From(u))
            .ToListAsync(ct);
    }

    public async Task<UserDto> CreateUserAsync(CreateUserRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        ValidatePassword(req.Password);
        var normalized = User.NormalizeUsername(req.Username);

        if (await _db.Users.AnyAsync(u => u.Username == normalized, ct))
            throw new BusinessRuleException(ErrorCodes.DuplicateUsername, $"Tên đăng nhập '{normalized}' đã tồn tại.");

        var user = new User(normalized, req.FullName, _hasher.Hash(req.Password), req.Role, _clock.UtcNow);
        _db.Users.Add(user);
        _audit.Log("CreateUser", nameof(User), user.Id, null, new { user.Username, user.Role });
        await _db.SaveChangesAsync(ct);
        return UserDto.From(user);
    }

    public async Task<UserDto> UpdateUserAsync(Guid id, UpdateUserRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw new NotFoundException("Tài khoản", id);

        if (user.Id == _current.UserId && req.Role != user.Role)
            throw new BusinessRuleException(ErrorCodes.CannotModifySelf, "Không thể tự thay đổi quyền của chính mình.");

        if (user.Role == UserRole.Admin && req.Role != UserRole.Admin)
            await EnsureNotLastAdminAsync(user.Id, ct);

        var before = new { user.FullName, user.Role };
        user.Update(req.FullName, req.Role);
        _audit.Log("UpdateUser", nameof(User), user.Id, before, new { user.FullName, user.Role });
        await _db.SaveChangesAsync(ct);
        return UserDto.From(user);
    }

    public async Task DisableUserAsync(Guid id, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        if (id == _current.UserId)
            throw new BusinessRuleException(ErrorCodes.CannotModifySelf, "Quản trị không thể tự khóa chính mình.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw new NotFoundException("Tài khoản", id);

        if (user.Role == UserRole.Admin && user.IsActive)
            await EnsureNotLastAdminAsync(user.Id, ct);

        user.Disable();
        _audit.Log("DisableUser", nameof(User), user.Id, new { IsActive = true }, new { IsActive = false });
        await _db.SaveChangesAsync(ct);
    }

    public async Task EnableUserAsync(Guid id, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw new NotFoundException("Tài khoản", id);

        user.Enable();
        _audit.Log("EnableUser", nameof(User), user.Id, new { IsActive = false }, new { IsActive = true });
        await _db.SaveChangesAsync(ct);
    }

    public async Task ResetPasswordAsync(Guid id, ResetPasswordRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        ValidatePassword(req.NewPassword);
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw new NotFoundException("Tài khoản", id);

        user.SetPassword(_hasher.Hash(req.NewPassword));
        _audit.Log("ResetPassword", nameof(User), user.Id);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteUserAsync(Guid id, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        if (id == _current.UserId)
            throw new BusinessRuleException(ErrorCodes.CannotModifySelf, "Không thể tự xóa chính mình.");

        var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id, ct)
                   ?? throw new NotFoundException("Tài khoản", id);

        if (user.Role == UserRole.Admin && user.IsActive)
            await EnsureNotLastAdminAsync(user.Id, ct);

        var hasActivity = await _db.TableSessions.AnyAsync(s => s.OpenedByUserId == id || s.ClosedByUserId == id, ct)
                          || await _db.Orders.AnyAsync(o => o.CreatedByUserId == id || o.UpdatedByUserId == id, ct)
                          || await _db.Bills.AnyAsync(b => b.CreatedByUserId == id || b.AdjustedByUserId == id, ct)
                          || await _db.Payments.AnyAsync(p => p.ReceivedByUserId == id, ct);

        if (hasActivity)
            throw new BusinessRuleException(ErrorCodes.UserHasActivity,
                "Tài khoản đã từng thao tác trên đơn/hóa đơn, chỉ được vô hiệu hóa (không xóa cứng).");

        _db.Users.Remove(user);
        _audit.Log("DeleteUser", nameof(User), user.Id, new { user.Username, user.Role });
        await _db.SaveChangesAsync(ct);
    }

    private async Task EnsureNotLastAdminAsync(Guid excludingUserId, CancellationToken ct)
    {
        var otherAdmins = await _db.Users.CountAsync(
            u => u.Id != excludingUserId && u.Role == UserRole.Admin && u.IsActive, ct);
        if (otherAdmins == 0)
            throw new BusinessRuleException(ErrorCodes.LastAdmin, "Hệ thống phải luôn còn ít nhất một Quản trị đang hoạt động.");
    }

    private static void ValidatePassword(string? password)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
            throw new ValidationException("Mật khẩu phải có ít nhất 8 ký tự.");
    }
}
