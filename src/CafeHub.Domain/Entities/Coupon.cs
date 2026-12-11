using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

/// <summary>Mã giảm giá (P2, tùy chọn — spec 4.8).</summary>
public class Coupon : Entity
{
    public string Code { get; private set; } = string.Empty;
    public DiscountType Type { get; private set; }
    public long Value { get; private set; }
    public long? MaxDiscount { get; private set; }
    public long MinOrderAmount { get; private set; }
    public DateTime? ValidFrom { get; private set; }
    public DateTime? ValidTo { get; private set; }
    public int TotalUses { get; private set; }
    public int RemainingUses { get; private set; }
    public bool IsActive { get; private set; } = true;

    private Coupon() { }

    public Coupon(string code, DiscountType type, long value, long? maxDiscount, long minOrderAmount,
        DateTime? validFrom, DateTime? validTo, int totalUses)
    {
        Code = NormalizeCode(code);
        SetValues(type, value, maxDiscount, minOrderAmount, validFrom, validTo, totalUses);
        RemainingUses = totalUses;
    }

    public static string NormalizeCode(string? code)
    {
        var c = Guard.Required(code, "Mã giảm giá", 30).ToUpperInvariant();
        if (!c.All(ch => char.IsLetterOrDigit(ch) || ch is '_' or '-'))
            throw new ValidationException("Mã chỉ gồm chữ, số, '_' và '-'.");
        return c;
    }

    /// <summary>Đã có người dùng thì không sửa giá trị (BR-54).</summary>
    public bool IsUsed => RemainingUses < TotalUses;

    public void Update(DiscountType type, long value, long? maxDiscount, long minOrderAmount,
        DateTime? validFrom, DateTime? validTo, int totalUses)
    {
        if (IsUsed)
            throw new BusinessRuleException(ErrorCodes.CouponInUse,
                "Mã đã có người dùng, không được sửa. Hãy tắt mã và tạo mã mới.");
        SetValues(type, value, maxDiscount, minOrderAmount, validFrom, validTo, totalUses);
        RemainingUses = totalUses;
    }

    private void SetValues(DiscountType type, long value, long? maxDiscount, long minOrderAmount,
        DateTime? validFrom, DateTime? validTo, int totalUses)
    {
        if (!Enum.IsDefined(type)) throw new ValidationException("Loại mã không hợp lệ.");
        if (type == DiscountType.Percentage && (value < 1 || value > 100))
            throw new ValidationException("Mã % phải từ 1 đến 100.");
        if (type == DiscountType.FixedAmount && value <= 0)
            throw new ValidationException("Số tiền giảm phải lớn hơn 0.");
        if (maxDiscount is <= 0) throw new ValidationException("Giảm tối đa phải lớn hơn 0.");
        if (minOrderAmount < 0) throw new ValidationException("Đơn tối thiểu không được âm.");
        if (validFrom.HasValue && validTo.HasValue && validFrom > validTo)
            throw new ValidationException("Ngày bắt đầu phải trước ngày kết thúc.");
        if (totalUses < 1) throw new ValidationException("Tổng lượt dùng phải ≥ 1.");

        Type = type;
        Value = value;
        MaxDiscount = maxDiscount;
        MinOrderAmount = minOrderAmount;
        ValidFrom = validFrom;
        ValidTo = validTo;
        TotalUses = totalUses;
    }

    public void Activate() => IsActive = true;
    public void Deactivate() => IsActive = false;

    /// <summary>Mã hợp lệ khi đang bật, trong hiệu lực, còn lượt, đủ đơn tối thiểu (BR-51).</summary>
    public void EnsureApplicable(long subtotal, DateTime now)
    {
        if (!IsActive) throw new BusinessRuleException(ErrorCodes.CouponInvalid, "Mã giảm giá đã bị tắt.");
        if (ValidFrom.HasValue && now < ValidFrom)
            throw new BusinessRuleException(ErrorCodes.CouponInvalid, "Mã giảm giá chưa đến thời gian hiệu lực.");
        if (ValidTo.HasValue && now > ValidTo)
            throw new BusinessRuleException(ErrorCodes.CouponInvalid, "Mã giảm giá đã hết hạn.");
        if (RemainingUses <= 0)
            throw new BusinessRuleException(ErrorCodes.CouponExhausted, "Mã giảm giá đã hết lượt.");
        if (subtotal < MinOrderAmount)
            throw new BusinessRuleException(ErrorCodes.CouponInvalid,
                $"Hóa đơn chưa đạt tối thiểu {MinOrderAmount:N0} ₫ để dùng mã.");
    }

    internal void Consume()
    {
        if (RemainingUses <= 0)
            throw new BusinessRuleException(ErrorCodes.CouponExhausted, "Mã giảm giá đã hết lượt.");
        RemainingUses--;
    }

    internal void Release()
    {
        if (RemainingUses < TotalUses) RemainingUses++;
    }
}
