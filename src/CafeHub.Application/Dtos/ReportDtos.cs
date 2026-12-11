using CafeHub.Domain.Enums;

namespace CafeHub.Application.Dtos;

public record RevenueDayDto(DateOnly Date, long Revenue, int BillCount);

public record RevenueReportDto(
    DateOnly From,
    DateOnly To,
    long TotalRevenue,
    int BillCount,
    long TotalSubtotal,
    long TotalDiscount,
    long TotalAdjustment,
    IReadOnlyDictionary<PaymentMethod, long> ByMethod,
    IReadOnlyList<RevenueDayDto> Days);

public record TopProductDto(Guid ProductId, string ProductName, int Quantity, long Revenue);

public record CancelReasonDto(Guid OrderId, string TableNumber, string Reason, DateTime CancelledAt, string? CancelledBy);

public record CancellationReportDto(
    int TotalOrders,
    int CancelledOrders,
    double CancellationRate,
    IReadOnlyList<CancelReasonDto> Reasons);

public record LowStockDto(Guid ProductId, string ProductName, int StockQuantity, int Threshold);

public record SettingDto(string Key, string Value, string Description, DateTime? UpdatedAt);

public record UpdateSettingRequest(string Value);

public record AuditLogDto(
    Guid Id,
    Guid? UserId,
    string? Username,
    string Action,
    string EntityName,
    Guid? EntityId,
    string? BeforeValue,
    string? AfterValue,
    string? Reason,
    DateTime CreatedAt);

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
