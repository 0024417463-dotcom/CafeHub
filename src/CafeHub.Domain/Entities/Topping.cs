using CafeHub.Domain.Common;

namespace CafeHub.Domain.Entities;

public class Topping : Entity
{
    public string Name { get; private set; } = string.Empty;

    /// <summary>Giá VND, ≥ 0 (BR-10).</summary>
    public long Price { get; private set; }

    public bool IsActive { get; private set; } = true;

    public List<Product> Products { get; private set; } = new();

    private Topping() { }

    public Topping(string name, long price)
    {
        Update(name, price, true);
    }

    public void Update(string name, long price, bool isActive)
    {
        Name = Guard.Required(name, "Tên topping");
        if (price < 0) throw new ValidationException("Giá topping không được âm.");
        Price = price;
        IsActive = isActive;
    }
}
