using System.Text.Json;
using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Common;
using CafeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Application.Services;

/// <summary>Cấu hình hệ thống (spec 4.10) và ghi nhật ký (BR-61, BR-62).</summary>
public class SettingsAndAuditService
{
    public static readonly IReadOnlyDictionary<string, (string Default, string Description)> Defaults =
        new Dictionary<string, (string, string)>
        {
            ["Auth.MaxFailedAttempts"] = ("5", "Số lần đăng nhập sai trước khi khóa tạm"),
            ["Auth.LockoutMinutes"] = ("15", "Thời gian khóa tạm (phút)"),
            ["Order.MaxPreparingPerSession"] = ("3", "Số đơn Đang pha chế tối đa cùng lúc mỗi phiên"),
            ["Order.AcceptingOrders"] = ("true", "Bật/tắt nhận đơn mới toàn hệ thống"),
            ["Stock.LowThreshold"] = ("10", "Ngưỡng cảnh báo tồn kho thấp"),
            ["Session.WarnOpenHours"] = ("12", "Số giờ mở phiên trước khi cảnh báo cuối ngày")
        };

    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly ICurrentUser _current;

    public SettingsAndAuditService(IAppDbContext db, IClock clock, ICurrentUser current)
    {
        _db = db;
        _clock = clock;
        _current = current;
    }

    public async Task<int> GetIntAsync(string key, CancellationToken ct = default)
    {
        var raw = await GetRawAsync(key, ct);
        return int.TryParse(raw, out var val) ? val : int.Parse(Defaults[key].Default);
    }

    public async Task<bool> GetBoolAsync(string key, CancellationToken ct = default)
    {
        var raw = await GetRawAsync(key, ct);
        return bool.TryParse(raw, out var val) ? val : bool.Parse(Defaults[key].Default);
    }

    private async Task<string> GetRawAsync(string key, CancellationToken ct)
    {
        var setting = await _db.SystemSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == key, ct);
        return setting?.Value ?? (Defaults.TryGetValue(key, out var def) ? def.Default : string.Empty);
    }

    public async Task<IReadOnlyList<SettingDto>> GetAllSettingsAsync(CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var stored = await _db.SystemSettings.AsNoTracking().ToDictionaryAsync(s => s.Key, ct);
        return Defaults.Select(kv =>
        {
            stored.TryGetValue(kv.Key, out var s);
            return new SettingDto(kv.Key, s?.Value ?? kv.Value.Default, kv.Value.Description, s?.UpdatedAt);
        }).ToList();
    }

    public async Task<SettingDto> UpdateSettingAsync(string key, string value, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        if (!Defaults.TryGetValue(key, out var meta))
            throw new NotFoundException("Cấu hình", key);

        ValidateSettingValue(key, value);

        var setting = await _db.SystemSettings.FirstOrDefaultAsync(s => s.Key == key, ct);
        var before = setting?.Value ?? meta.Default;
        var now = _clock.UtcNow;

        if (setting is null)
        {
            setting = new SystemSetting(key, value.Trim(), now, _current.UserId);
            _db.SystemSettings.Add(setting);
        }
        else
        {
            setting.Set(value.Trim(), now, _current.UserId);
        }

        Log("UpdateSetting", nameof(SystemSetting), null, new { key, value = before }, new { key, value = setting.Value });
        await _db.SaveChangesAsync(ct);

        return new SettingDto(key, setting.Value, meta.Description, setting.UpdatedAt);
    }

    private static void ValidateSettingValue(string key, string value)
    {
        var v = value?.Trim() ?? string.Empty;
        if (key == "Order.AcceptingOrders")
        {
            if (!bool.TryParse(v, out _))
                throw new ValidationException("Giá trị phải là true hoặc false.");
            return;
        }
        if (!int.TryParse(v, out var num) || num < 1 || num > 1000)
            throw new ValidationException("Giá trị phải là số nguyên dương (1–1000).");
    }

    public void Log(string action, string entityName, Guid? entityId, object? before = null,
        object? after = null, string? reason = null, Guid? actorUserId = null, string? actorUsername = null)
    {
        var uid = actorUserId ?? (_current.IsAuthenticated ? _current.UserId : null);
        var uname = actorUsername ?? (_current.IsAuthenticated ? _current.Username : null);
        var beforeJson = before is null ? null : JsonSerializer.Serialize(before);
        var afterJson = after is null ? null : JsonSerializer.Serialize(after);

        _db.AuditLogs.Add(new AuditLog(uid, uname, action, entityName, entityId,
            beforeJson, afterJson, reason, _clock.UtcNow));
    }

    public async Task<PagedResult<AuditLogDto>> GetAuditLogsAsync(Guid? userId, string? entity, string? action,
        DateOnly? from, DateOnly? to, int page = 1, int pageSize = 20, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var q = _db.AuditLogs.AsNoTracking().AsQueryable();
        if (userId.HasValue) q = q.Where(x => x.UserId == userId);
        if (!string.IsNullOrWhiteSpace(entity)) q = q.Where(x => x.EntityName == entity);
        if (!string.IsNullOrWhiteSpace(action)) q = q.Where(x => x.Action == action);
        if (from.HasValue)
        {
            var start = VietnamTime.StartOfDayUtc(from.Value);
            q = q.Where(x => x.CreatedAt >= start);
        }
        if (to.HasValue)
        {
            var end = VietnamTime.StartOfDayUtc(to.Value.AddDays(1));
            q = q.Where(x => x.CreatedAt < end);
        }

        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(x => x.CreatedAt)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new AuditLogDto(x.Id, x.UserId, x.Username, x.Action, x.EntityName,
                x.EntityId, x.BeforeValue, x.AfterValue, x.Reason, x.CreatedAt))
            .ToListAsync(ct);

        return new PagedResult<AuditLogDto>(items, page, pageSize, total);
    }
}
