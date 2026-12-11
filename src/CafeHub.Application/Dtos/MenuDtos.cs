using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;

namespace CafeHub.Application.Dtos;

public record CategoryDto(Guid Id, string Name, int SortOrder, bool IsActive, int ProductCount);

public record CategoryRequest(string Name, int SortOrder, bool IsActive = true);

public record ToppingDto(Guid Id, string Name, long Price, bool IsActive)
{
    public static ToppingDto From(Topping t) => new(t.Id, t.Name, t.Price, t.IsActive);
}

public record ToppingRequest(string Name, long Price, bool IsActive = true);

public record ProductSizeDto(Guid Id, string Name, long Price, bool IsActive);

public record ProductDto(
    Guid Id,
    Guid CategoryId,
    string CategoryName,
    string Name,
    string? Description,
    ProductStatus Status,
    bool TrackStock,
    int? StockQuantity,
    IReadOnlyList<ProductSizeDto> Sizes,
    IReadOnlyList<ToppingDto> Toppings,
    Guid Version)
{
    public static ProductDto From(Product p) => new(
        p.Id,
        p.CategoryId,
        p.Category?.Name ?? string.Empty,
        p.Name,
        p.Description,
        p.Status,
        p.TrackStock,
        p.StockQuantity,
        p.Sizes.OrderBy(s => s.Price).Select(s => new ProductSizeDto(s.Id, s.Name, s.Price, s.IsActive)).ToList(),
        p.AvailableToppings.OrderBy(t => t.Name).Select(ToppingDto.From).ToList(),
        p.Version);
}

/// <summary>Id = null → thêm kích cỡ mới. Kích cỡ cũ không có trong danh sách sẽ bị ẩn (không xóa cứng).</summary>
public record ProductSizeRequest(Guid? Id, string Name, long Price, bool IsActive = true);

/// <summary>TrackStock và InitialStock chỉ dùng khi tạo mới.</summary>
public record ProductRequest(
    Guid CategoryId,
    string Name,
    string? Description,
    bool TrackStock,
    int? InitialStock,
    IReadOnlyList<ProductSizeRequest> Sizes,
    IReadOnlyList<Guid>? ToppingIds);

public record ChangeProductStatusRequest(ProductStatus Status);

public record StockAdjustmentRequest(int Delta, string Reason);

/// <summary>Thực đơn cho màn hình quầy: danh mục kèm món (trừ món Ngừng bán).</summary>
public record MenuCategoryDto(Guid Id, string Name, IReadOnlyList<ProductDto> Products);
