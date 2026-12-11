using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

/// <summary>Dòng đơn. Lưu snapshot tên/giá tại thời điểm đặt (BR-24) — sửa sản phẩm sau đó không ảnh hưởng.</summary>
public class OrderItem : Entity
{
    public const int MinQuantity = 1;
    public const int MaxQuantity = 99;
    public const int MaxToppings = 5;
    public static readonly int[] AllowedSugarLevels = { 0, 30, 50, 70, 100 };

    public Guid OrderId { get; private set; }
    public Guid ProductId { get; private set; }
    public string ProductNameSnapshot { get; private set; } = string.Empty;
    public Guid ProductSizeId { get; private set; }
    public string SizeNameSnapshot { get; private set; } = string.Empty;

    /// <summary>Đơn giá kích cỡ tại thời điểm đặt.</summary>
    public long PriceSnapshot { get; private set; }

    public int Quantity { get; private set; }
    public int SugarLevel { get; private set; } = 100;
    public IceLevel IceLevel { get; private set; } = IceLevel.Normal;

    public List<OrderItemTopping> Toppings { get; private set; } = new();

    private OrderItem() { }

    /// <summary>
    /// Tạo dòng đơn từ dữ liệu sản phẩm trên máy chủ (GP-1). Kiểm tra món đang bán, kích cỡ thuộc món,
    /// topping được phép, số lượng 1–99 (BR-11, BR-13, BR-25).
    /// </summary>
    public static OrderItem Create(Product product, Guid sizeId, IReadOnlyCollection<Guid> toppingIds,
        int quantity, int sugarLevel, IceLevel iceLevel)
    {
        if (quantity < MinQuantity || quantity > MaxQuantity)
            throw new ValidationException($"Số lượng phải từ {MinQuantity} đến {MaxQuantity}.");
        if (!AllowedSugarLevels.Contains(sugarLevel))
            throw new ValidationException("Mức đường chỉ nhận 0, 30, 50, 70, 100.");
        if (!Enum.IsDefined(iceLevel))
            throw new ValidationException("Mức đá không hợp lệ.");
        if (toppingIds.Count > MaxToppings)
            throw new ValidationException($"Mỗi món tối đa {MaxToppings} topping.");
        if (toppingIds.Distinct().Count() != toppingIds.Count)
            throw new ValidationException("Topping bị trùng.");

        product.EnsureAvailable();

        var size = product.Sizes.FirstOrDefault(s => s.Id == sizeId && s.IsActive)
                   ?? throw new ValidationException($"Kích cỡ không thuộc món '{product.Name}'.");

        var item = new OrderItem
        {
            ProductId = product.Id,
            ProductNameSnapshot = product.Name,
            ProductSizeId = size.Id,
            SizeNameSnapshot = size.Name,
            PriceSnapshot = size.Price,
            Quantity = quantity,
            SugarLevel = sugarLevel,
            IceLevel = iceLevel
        };

        foreach (var toppingId in toppingIds)
        {
            var topping = product.AvailableToppings.FirstOrDefault(t => t.Id == toppingId && t.IsActive)
                          ?? throw new BusinessRuleException(ErrorCodes.ToppingNotAllowed,
                              $"Topping không được phép chọn cho món '{product.Name}'.");
            item.Toppings.Add(new OrderItemTopping(item.Id, topping.Id, topping.Name, topping.Price));
        }

        return item;
    }

    internal void AttachTo(Guid orderId) => OrderId = orderId;

    public long UnitPrice() => PriceSnapshot + Toppings.Sum(t => t.PriceSnapshot);

    public long LineTotal() => UnitPrice() * Quantity;
}

public class OrderItemTopping
{
    public Guid OrderItemId { get; private set; }
    public Guid ToppingId { get; private set; }
    public string ToppingNameSnapshot { get; private set; } = string.Empty;
    public long PriceSnapshot { get; private set; }

    private OrderItemTopping() { }

    public OrderItemTopping(Guid orderItemId, Guid toppingId, string name, long price)
    {
        OrderItemId = orderItemId;
        ToppingId = toppingId;
        ToppingNameSnapshot = name;
        PriceSnapshot = price;
    }
}
