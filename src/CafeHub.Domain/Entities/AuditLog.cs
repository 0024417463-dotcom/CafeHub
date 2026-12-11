namespace CafeHub.Domain.Entities;

/// <summary>Nhật ký hệ thống — chỉ thêm, không sửa/xóa (BR-61).</summary>
public class AuditLog
{
    public Guid Id { get; private set; } = Guid.NewGuid();
    public Guid? UserId { get; private set; }
    public string? Username { get; private set; }
    public string Action { get; private set; } = string.Empty;
    public string EntityName { get; private set; } = string.Empty;
    public Guid? EntityId { get; private set; }
    public string? BeforeValue { get; private set; }
    public string? AfterValue { get; private set; }
    public string? Reason { get; private set; }
    public DateTime CreatedAt { get; private set; }

    private AuditLog() { }

    public AuditLog(Guid? userId, string? username, string action, string entityName, Guid? entityId,
        string? beforeValue, string? afterValue, string? reason, DateTime createdAt)
    {
        UserId = userId;
        Username = username;
        Action = action;
        EntityName = entityName;
        EntityId = entityId;
        BeforeValue = beforeValue;
        AfterValue = afterValue;
        Reason = reason;
        CreatedAt = createdAt;
    }
}

/// <summary>Cấu hình hệ thống dạng key–value (spec 4.10).</summary>
public class SystemSetting
{
    public string Key { get; private set; } = string.Empty;
    public string Value { get; private set; } = string.Empty;
    public DateTime UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }

    private SystemSetting() { }

    public SystemSetting(string key, string value, DateTime updatedAt, Guid? updatedByUserId = null)
    {
        Key = key;
        Value = value;
        UpdatedAt = updatedAt;
        UpdatedByUserId = updatedByUserId;
    }

    public void Set(string value, DateTime now, Guid userId)
    {
        Value = value;
        UpdatedAt = now;
        UpdatedByUserId = userId;
    }
}
