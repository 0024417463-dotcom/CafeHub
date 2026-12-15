using System.Globalization;

namespace CafeHub.Domain.Common;

/// <summary>
/// Value Object biểu diễn số tiền VND (không âm, so sánh theo giá trị).
/// </summary>
public readonly record struct Money
{
    public long Amount { get; }

    public static Money Zero => new(0);

    public Money(long amount)
    {
        if (amount < 0)
            throw new ValidationException("Số tiền không được âm.");
        Amount = amount;
    }

    public static Money From(long amount) => new(amount);

    public static Money operator +(Money left, Money right) => new(left.Amount + right.Amount);

    public static Money operator -(Money left, Money right) =>
        new(Math.Max(0, left.Amount - right.Amount));

    public static Money operator *(Money money, int quantity)
    {
        if (quantity < 0)
            throw new ValidationException("Hệ số nhân tiền không được âm.");
        return new(money.Amount * quantity);
    }

    public string FormatVnd() =>
        string.Format(CultureInfo.GetCultureInfo("vi-VN"), "{0:N0} ₫", Amount);

    public override string ToString() => FormatVnd();
}
