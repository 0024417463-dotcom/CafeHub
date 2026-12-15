using System.Diagnostics;
using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace CafeHub.Infrastructure.Decorators;

/// <summary>
/// Mẫu Decorator (Structural): bọc IMenuService để ghi log có cấu trúc và đo thời gian thực thi
/// mà không sửa đổi logic nghiệp vụ bên trong MenuService (tuân thủ Open/Closed Principle).
/// </summary>
public sealed class LoggingMenuServiceDecorator : IMenuService
{
    private readonly IMenuService _inner;
    private readonly ILogger<LoggingMenuServiceDecorator> _logger;

    public LoggingMenuServiceDecorator(IMenuService inner, ILogger<LoggingMenuServiceDecorator> logger)
    {
        _inner = inner;
        _logger = logger;
    }

    public Task<IReadOnlyList<MenuCategoryDto>> GetMenuForCounterAsync(CancellationToken ct = default) =>
        TrackAsync(nameof(GetMenuForCounterAsync), () => _inner.GetMenuForCounterAsync(ct));

    public Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default) =>
        TrackAsync(nameof(GetCategoriesAsync), () => _inner.GetCategoriesAsync(ct));

    public Task<CategoryDto> CreateCategoryAsync(CategoryRequest req, CancellationToken ct = default) =>
        TrackAsync(nameof(CreateCategoryAsync), () => _inner.CreateCategoryAsync(req, ct));

    public Task<CategoryDto> UpdateCategoryAsync(Guid id, CategoryRequest req, CancellationToken ct = default) =>
        TrackAsync(nameof(UpdateCategoryAsync), () => _inner.UpdateCategoryAsync(id, req, ct));

    public async Task DeleteCategoryAsync(Guid id, CancellationToken ct = default)
    {
        var sw = Stopwatch.StartNew();
        await _inner.DeleteCategoryAsync(id, ct);
        _logger.LogInformation("MenuService.{Operation} completed in {ElapsedMs}ms (CategoryId={CategoryId})",
            nameof(DeleteCategoryAsync), sw.ElapsedMilliseconds, id);
    }

    public Task<IReadOnlyList<ToppingDto>> GetToppingsAsync(CancellationToken ct = default) =>
        TrackAsync(nameof(GetToppingsAsync), () => _inner.GetToppingsAsync(ct));

    public Task<ToppingDto> CreateToppingAsync(ToppingRequest req, CancellationToken ct = default) =>
        TrackAsync(nameof(CreateToppingAsync), () => _inner.CreateToppingAsync(req, ct));

    public Task<ToppingDto> UpdateToppingAsync(Guid id, ToppingRequest req, CancellationToken ct = default) =>
        TrackAsync(nameof(UpdateToppingAsync), () => _inner.UpdateToppingAsync(id, req, ct));

    public Task<IReadOnlyList<ProductDto>> GetProductsAsync(Guid? categoryId, ProductStatus? status, string? search, CancellationToken ct = default) =>
        TrackAsync(nameof(GetProductsAsync), () => _inner.GetProductsAsync(categoryId, status, search, ct));

    public Task<ProductDto> GetProductAsync(Guid id, CancellationToken ct = default) =>
        TrackAsync(nameof(GetProductAsync), () => _inner.GetProductAsync(id, ct));

    public Task<ProductDto> CreateProductAsync(ProductRequest req, CancellationToken ct = default) =>
        TrackAsync(nameof(CreateProductAsync), () => _inner.CreateProductAsync(req, ct));

    public Task<ProductDto> UpdateProductAsync(Guid id, ProductRequest req, CancellationToken ct = default) =>
        TrackAsync(nameof(UpdateProductAsync), () => _inner.UpdateProductAsync(id, req, ct));

    public Task<ProductDto> ChangeStatusAsync(Guid id, ChangeProductStatusRequest req, CancellationToken ct = default) =>
        TrackAsync(nameof(ChangeStatusAsync), () => _inner.ChangeStatusAsync(id, req, ct));

    public Task<ProductDto> AdjustStockAsync(Guid id, StockAdjustmentRequest req, CancellationToken ct = default) =>
        TrackAsync(nameof(AdjustStockAsync), () => _inner.AdjustStockAsync(id, req, ct));

    private async Task<T> TrackAsync<T>(string operation, Func<Task<T>> action)
    {
        var sw = Stopwatch.StartNew();
        var result = await action();
        _logger.LogInformation("MenuService.{Operation} completed in {ElapsedMs}ms", operation, sw.ElapsedMilliseconds);
        return result;
    }
}
