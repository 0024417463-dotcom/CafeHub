using CafeHub.Domain.Common;

namespace CafeHub.Domain.Entities;

public class Category : Entity
{
    public string Name { get; private set; } = string.Empty;
    public int SortOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    public List<Product> Products { get; private set; } = new();

    private Category() { }

    public Category(string name, int sortOrder)
    {
        Update(name, sortOrder, true);
    }

    public void Update(string name, int sortOrder, bool isActive)
    {
        Name = Guard.Required(name, "Tên danh mục");
        SortOrder = sortOrder;
        IsActive = isActive;
    }
}
