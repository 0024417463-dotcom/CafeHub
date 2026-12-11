using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;
using CafeHub.Domain.Services;

namespace CafeHub.Domain.Entities;

public class Bill : Entity
{
    public Guid TableSessionId { get; private set; }
    public BillStatus Status { get; private set; } = BillStatus.Pending;
    public long Subtotal { get; private set; }
    public long DiscountAmount { get; private set; }
    public long AdjustmentAmount { get; private set; }
    public string? AdjustmentReason { get; private set; }
    public Guid? AdjustedByUserId { get; private set; }
    public long Total { get; private set; }
    public Guid? CouponId { get; private set; }
    public Coupon? Coupon { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public Payment? Payment { get; private set; }

    private Bill() { }

    internal Bill(Guid tableSessionId, long subtotal, Guid createdByUserId, DateTime now)
    {
        TableSessionId = tableSessionId;
        Subtotal = subtotal;
        CreatedByUserId = createdByUserId;
        CreatedAt = now;
        Recalculate();
    }

    public void EnsurePending()
    {
        if (Status != BillStatus.Pending)
            throw new BusinessRuleException(ErrorCodes.BillNotPending,
                Status == BillStatus.Paid ? "Hóa đơn đã thanh toán." : "Hóa đơn đã bị hủy.");
    }

    /// <summary>Áp mã giảm giá (BR-51..53). Mã cũ (nếu có) được trả lượt trước.</summary>
    public void ApplyCoupon(Coupon coupon, DateTime now)
    {
        EnsurePending();
        if (CouponId == coupon.Id) return;
        coupon.EnsureApplicable(Subtotal, now);
        RemoveCoupon();

        var discount = DiscountStrategyFactory.For(coupon.Type).Calculate(Subtotal, coupon);
        if (discount + AdjustmentAmount > Subtotal)
            throw new BusinessRuleException(ErrorCodes.AdjustmentExceedsSubtotal,
                "Tổng giảm giá và giảm trừ vượt quá tiền hàng.");

        coupon.Consume();
        Coupon = coupon;
        CouponId = coupon.Id;
        DiscountAmount = discount;
        Recalculate();
    }

    /// <summary>Gỡ mã, trả lại lượt (BR-53).</summary>
    public void RemoveCoupon()
    {
        EnsurePending();
        if (CouponId is null) return;
        Coupon?.Release();
        Coupon = null;
        CouponId = null;
        DiscountAmount = 0;
        Recalculate();
    }

    /// <summary>Giảm trừ do món lỗi — chỉ Quản trị, bắt buộc lý do (BR-47). Gọi lại sẽ thay giá trị cũ.</summary>
    public void ApplyAdjustment(long amount, string? reason, UserRole actorRole, Guid userId)
    {
        if (actorRole != UserRole.Admin) throw new ForbiddenException("Chỉ Quản trị được giảm trừ hóa đơn.");
        EnsurePending();
        if (amount < 0) throw new ValidationException("Số tiền giảm trừ không được âm.");
        if (amount + DiscountAmount > Subtotal)
            throw new BusinessRuleException(ErrorCodes.AdjustmentExceedsSubtotal,
                "Giảm trừ vượt quá phần còn lại của hóa đơn.");

        if (amount == 0)
        {
            AdjustmentAmount = 0;
            AdjustmentReason = null;
            AdjustedByUserId = null;
        }
        else
        {
            AdjustmentReason = Guard.Reason(reason);
            AdjustmentAmount = amount;
            AdjustedByUserId = userId;
        }
        Recalculate();
    }

    /// <summary>Xác nhận đã thu đủ một lần (BR-44). Doanh thu được ghi nhận từ đây (BR-46).</summary>
    public Payment Pay(PaymentMethod method, Guid userId, DateTime now)
    {
        EnsurePending();
        if (!Enum.IsDefined(method)) throw new ValidationException("Hình thức thanh toán không hợp lệ.");
        Status = BillStatus.Paid;
        Payment = new Payment(Id, method, Total, userId, now);
        return Payment;
    }

    /// <summary>Hủy thu tiền: trả lượt mã, hóa đơn giữ lại làm lịch sử.</summary>
    public void Cancel()
    {
        EnsurePending();
        RemoveCoupon();
        Status = BillStatus.Cancelled;
    }

    private void Recalculate()
    {
        Total = BillCalculator.ComputeTotal(Subtotal, DiscountAmount, AdjustmentAmount);
    }
}
