using CafeHub.Domain.Common;

namespace CafeHub.Domain.Entities;

public class ProductSize : Entity
{
    public Guid ProductId { get; private set; }
    public string Name { get; private set; } = string.Empty;

    /// <summary>Giá VND, &gt; 0 (BR-10).</summary>
    public long Price { get; private set; }

    public bool IsActive { get; private set; } = true;

    private ProductSize() { }

    internal ProductSize(Guid productId, string name, long price)
    {
        ProductId = productId;
        Update(name, price, true);
    }

    public void Update(string name, long price, bool isActive)
    {
        Name = Guard.Required(name, "Tên kích cỡ", 20);
        if (price <= 0) throw new ValidationException("Giá kích cỡ phải lớn hơn 0.");
        Price = price;
        IsActive = isActive;
    }
}
