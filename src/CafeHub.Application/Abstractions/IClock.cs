namespace CafeHub.Application.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }
}

/// <summary>Giờ Việt Nam (UTC+7, không có giờ mùa hè) dùng cho báo cáo và hiển thị.</summary>
public static class VietnamTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    public static DateTime ToLocal(DateTime utc) => utc + Offset;

    public static DateOnly LocalDate(DateTime utc) => DateOnly.FromDateTime(utc + Offset);

    /// <summary>Đầu ngày (00:00 giờ VN) quy ra UTC.</summary>
    public static DateTime StartOfDayUtc(DateOnly date) =>
        DateTime.SpecifyKind(date.ToDateTime(TimeOnly.MinValue) - Offset, DateTimeKind.Utc);
}
