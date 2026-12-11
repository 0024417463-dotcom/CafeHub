namespace CafeHub.Domain.Common;

/// <summary>
/// Lớp cơ sở cho mọi thực thể. <see cref="Version"/> là concurrency token (optimistic concurrency, NFR-05):
/// mỗi lần lưu thay đổi, hạ tầng tự sinh Version mới; ai lưu sau với Version cũ sẽ nhận lỗi xung đột.
/// </summary>
public abstract class Entity
{
    public Guid Id { get; protected set; } = Guid.NewGuid();

    public Guid Version { get; set; } = Guid.NewGuid();

    /// <summary>
    /// So sánh Version client gửi lên (nếu có) với Version hiện tại. Lệch nghĩa là người khác đã sửa trước → 409.
    /// </summary>
    public void EnsureVersion(Guid? expected)
    {
        if (expected.HasValue && expected.Value != Version)
            throw new BusinessRuleException(ErrorCodes.ConcurrencyConflict,
                "Dữ liệu đã được người khác cập nhật. Vui lòng tải lại và thử lại.");
    }
}

public static class Guard
{
    public static string Reason(string? reason)
    {
        var r = reason?.Trim() ?? string.Empty;
        if (r.Length < 3 || r.Length > 200)
            throw new BusinessRuleException(ErrorCodes.ReasonRequired, "Bắt buộc nhập lý do (3–200 ký tự).");
        return r;
    }

    public static string Required(string? value, string field, int maxLength = 100)
    {
        var v = value?.Trim() ?? string.Empty;
        if (v.Length == 0) throw new ValidationException($"{field} không được để trống.");
        if (v.Length > maxLength) throw new ValidationException($"{field} tối đa {maxLength} ký tự.");
        return v;
    }
}
