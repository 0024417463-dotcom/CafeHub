using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

public class Product : Entity
{
    public Guid CategoryId { get; private set; }
    public Category? Category { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public ProductStatus Status { get; private set; } = ProductStatus.Active;

    /// <summary>true = hàng đóng gói, quản lý tồn theo số lượng.</summary>
    public bool TrackStock { get; private set; }

    /// <summary>null nếu không quản lý theo số lượng. Không bao giờ âm (BR-16).</summary>
    public int? StockQuantity { get; private set; }

    public List<ProductSize> Sizes { get; private set; } = new();
    public List<Topping> AvailableToppings { get; private set; } = new();

    private Product() { }

    public Product(Guid categoryId, string name, string? description, bool trackStock, int? initialStock)
    {
        Update(categoryId, name, description);
        TrackStock = trackStock;
        if (trackStock)
        {
            if (initialStock is < 0) throw new ValidationException("Tồn kho ban đầu không được âm.");
            StockQuantity = initialStock ?? 0;
        }
    }

    public void Update(Guid categoryId, string name, string? description)
    {
        CategoryId = categoryId;
        Name = Guard.Required(name, "Tên món");
        Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (Description?.Length > 500) throw new ValidationException("Mô tả tối đa 500 ký tự.");
    }

    public ProductSize AddSize(string name, long price)
    {
        var size = new ProductSize(Id, name, price);
        Sizes.Add(size);
        return size;
    }

    public void SetToppings(IEnumerable<Topping> toppings)
    {
        AvailableToppings.Clear();
        AvailableToppings.AddRange(toppings.DistinctBy(t => t.Id));
    }

    /// <summary>Mỗi sản phẩm phải có ít nhất một kích cỡ đang bán (BR-10).</summary>
    public void EnsureHasActiveSize()
    {
        if (!Sizes.Any(s => s.IsActive))
            throw new ValidationException("Sản phẩm phải có ít nhất một kích cỡ với giá > 0.");
    }

    /// <summary>Staff chỉ chuyển Active ↔ OutOfStock; chỉ Admin đặt / bỏ Discontinued (FR-MENU-06).</summary>
    public void ChangeStatus(ProductStatus newStatus, UserRole actorRole)
    {
        if (actorRole != UserRole.Admin &&
            (newStatus == ProductStatus.Discontinued || Status == ProductStatus.Discontinued))
            throw new ForbiddenException("Chỉ Quản trị được đặt hoặc bỏ trạng thái Ngừng bán.");
        Status = newStatus;
    }

    public void EnsureAvailable()
    {
        if (Status != ProductStatus.Active)
            throw new BusinessRuleException(ErrorCodes.ProductNotAvailable,
                $"Món '{Name}' hiện {(Status == ProductStatus.OutOfStock ? "đang tạm hết" : "đã ngừng bán")}.");
    }

    /// <summary>Trừ kho khi tạo đơn (BR-17). Không đủ → từ chối, kho không âm (BR-16).</summary>
    public void DeductStock(int quantity)
    {
        if (!TrackStock) return;
        if ((StockQuantity ?? 0) < quantity)
            throw new BusinessRuleException(ErrorCodes.InsufficientStock,
                $"Món '{Name}' chỉ còn {StockQuantity ?? 0}, không đủ {quantity}.");
        StockQuantity -= quantity;
    }

    /// <summary>Cộng lại kho khi hủy đơn (BR-18).</summary>
    public void RestoreStock(int quantity)
    {
        if (!TrackStock) return;
        StockQuantity = (StockQuantity ?? 0) + quantity;
    }

    /// <summary>Nhập / chỉnh kho tay (FR-STOCK-03). Lý do kiểm tra ở tầng service.</summary>
    public void AdjustStock(int delta)
    {
        if (!TrackStock)
            throw new BusinessRuleException(ErrorCodes.ValidationFailed,
                "Món này không quản lý tồn theo số lượng; hãy dùng trạng thái Đang bán / Tạm hết.");
        if (delta == 0) throw new ValidationException("Số lượng thay đổi phải khác 0.");
        var next = (StockQuantity ?? 0) + delta;
        if (next < 0)
            throw new BusinessRuleException(ErrorCodes.InsufficientStock,
                $"Tồn kho không được âm (hiện có {StockQuantity ?? 0}).");
        StockQuantity = next;
    }
}
