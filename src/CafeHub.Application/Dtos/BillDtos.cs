using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;

namespace CafeHub.Application.Dtos;

public record BillLineDto(
    string ProductName,
    string SizeName,
    string Toppings,
    long UnitPrice,
    int Quantity,
    long LineTotal);

public record PaymentDto(PaymentMethod Method, long Amount, DateTime PaidAt, string ReceivedBy);

public record BillDto(
    Guid Id,
    Guid SessionId,
    string TableNumber,
    BillStatus Status,
    IReadOnlyList<BillLineDto> Lines,
    long Subtotal,
    long DiscountAmount,
    string? CouponCode,
    long AdjustmentAmount,
    string? AdjustmentReason,
    long Total,
    DateTime CreatedAt,
    string CreatedBy,
    PaymentDto? Payment,
    Guid Version);

public record BillListItemDto(
    Guid Id,
    string TableNumber,
    BillStatus Status,
    long Subtotal,
    long DiscountAmount,
    long AdjustmentAmount,
    long Total,
    DateTime CreatedAt,
    PaymentMethod? Method,
    DateTime? PaidAt);

public record ApplyCouponRequest(string Code);

public record AdjustmentRequest(long Amount, string Reason);

public record PayRequest(PaymentMethod Method, long? CashReceived, Guid? Version);

public record PayResponse(BillDto Bill, long? Change);

public record CouponDto(
    Guid Id,
    string Code,
    DiscountType Type,
    long Value,
    long? MaxDiscount,
    long MinOrderAmount,
    DateTime? ValidFrom,
    DateTime? ValidTo,
    int TotalUses,
    int RemainingUses,
    bool IsActive,
    bool IsUsed)
{
    public static CouponDto From(Coupon c) => new(c.Id, c.Code, c.Type, c.Value, c.MaxDiscount, c.MinOrderAmount,
        c.ValidFrom, c.ValidTo, c.TotalUses, c.RemainingUses, c.IsActive, c.IsUsed);
}

public record CouponRequest(
    string Code,
    DiscountType Type,
    long Value,
    long? MaxDiscount,
    long MinOrderAmount,
    DateTime? ValidFrom,
    DateTime? ValidTo,
    int TotalUses);
