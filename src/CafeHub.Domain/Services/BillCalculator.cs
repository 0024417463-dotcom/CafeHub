using CafeHub.Domain.Common;
using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Services;

/// <summary>
/// Domain service thuần (không phụ thuộc hạ tầng): tính hóa đơn từ phiên bàn (spec mục 6).
/// Hóa đơn = tổng LineTotal các đơn không bị hủy.
/// </summary>
public class BillCalculator
{
    public long CalculateSubtotal(TableSession session) =>
        session.Orders
            .Where(o => o.State != OrderState.Cancelled)
            .Sum(o => o.Total);

    /// <summary>Tạo hóa đơn Pending cho phiên và khóa phiên (BR-41, BR-42).</summary>
    public Bill Calculate(TableSession session, Guid userId, DateTime now)
    {
        session.Lock();
        var bill = new Bill(session.Id, CalculateSubtotal(session), userId, now);
        session.Bills.Add(bill);
        return bill;
    }

    public static long ComputeTotal(long subtotal, long discount, long adjustment) =>
        Math.Max(0, subtotal - discount - adjustment);
}

/// <summary>Mẫu Strategy (spec 11.2): mỗi loại giảm giá một chiến lược.</summary>
public interface IDiscountStrategy
{
    long Calculate(long subtotal, Coupon coupon);
}

public sealed class PercentageDiscountStrategy : IDiscountStrategy
{
    public long Calculate(long subtotal, Coupon coupon)
    {
        // Làm tròn xuống đến đồng.
        var discount = subtotal * coupon.Value / 100;
        if (coupon.MaxDiscount.HasValue) discount = Math.Min(discount, coupon.MaxDiscount.Value);
        return Math.Min(discount, subtotal);
    }
}

public sealed class FixedAmountDiscountStrategy : IDiscountStrategy
{
    public long Calculate(long subtotal, Coupon coupon)
    {
        var discount = coupon.Value;
        if (coupon.MaxDiscount.HasValue) discount = Math.Min(discount, coupon.MaxDiscount.Value);
        return Math.Min(discount, subtotal);
    }
}

public static class DiscountStrategyFactory
{
    public static IDiscountStrategy For(DiscountType type) => type switch
    {
        DiscountType.Percentage => new PercentageDiscountStrategy(),
        DiscountType.FixedAmount => new FixedAmountDiscountStrategy(),
        _ => throw new ValidationException("Loại mã giảm giá không hỗ trợ.")
    };
}
