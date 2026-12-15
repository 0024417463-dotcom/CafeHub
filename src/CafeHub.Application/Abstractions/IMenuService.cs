using CafeHub.Application.Dtos;
using CafeHub.Domain.Enums;

namespace CafeHub.Application.Abstractions;

/// <summary>
/// Interface cho dịch vụ Thực đơn, hỗ trợ Dependency Inversion và Decorator pattern (logging/caching).
/// </summary>
public interface IMenuService
{
    Task<IReadOnlyList<MenuCategoryDto>> GetMenuForCounterAsync(CancellationToken ct = default);
    Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default);
    Task<CategoryDto> CreateCategoryAsync(CategoryRequest req, CancellationToken ct = default);
    Task<CategoryDto> UpdateCategoryAsync(Guid id, CategoryRequest req, CancellationToken ct = default);
    Task DeleteCategoryAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<ToppingDto>> GetToppingsAsync(CancellationToken ct = default);
    Task<ToppingDto> CreateToppingAsync(ToppingRequest req, CancellationToken ct = default);
    Task<ToppingDto> UpdateToppingAsync(Guid id, ToppingRequest req, CancellationToken ct = default);
    Task<IReadOnlyList<ProductDto>> GetProductsAsync(Guid? categoryId, ProductStatus? status, string? search, CancellationToken ct = default);
    Task<ProductDto> GetProductAsync(Guid id, CancellationToken ct = default);
    Task<ProductDto> CreateProductAsync(ProductRequest req, CancellationToken ct = default);
    Task<ProductDto> UpdateProductAsync(Guid id, ProductRequest req, CancellationToken ct = default);
    Task<ProductDto> ChangeStatusAsync(Guid id, ChangeProductStatusRequest req, CancellationToken ct = default);
    Task<ProductDto> AdjustStockAsync(Guid id, StockAdjustmentRequest req, CancellationToken ct = default);
}
