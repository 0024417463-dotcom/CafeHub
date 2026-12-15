using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Common;
using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Application.Services;

public class MenuService : IMenuService
{
    private readonly IAppDbContext _db;
    private readonly ICurrentUser _current;
    private readonly SettingsAndAuditService _audit;

    public MenuService(IAppDbContext db, ICurrentUser current, SettingsAndAuditService audit)
    {
        _db = db;
        _current = current;
        _audit = audit;
    }

    // ── Thực đơn quầy ───────────────────────────────────────────────────────
    public async Task<IReadOnlyList<MenuCategoryDto>> GetMenuForCounterAsync(CancellationToken ct = default)
    {
        var categories = await _db.Categories.AsNoTracking()
            .Where(c => c.IsActive)
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .ToListAsync(ct);

        var products = await _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Sizes.Where(s => s.IsActive))
            .Include(p => p.AvailableToppings.Where(t => t.IsActive))
            .Where(p => p.Status != ProductStatus.Discontinued)
            .OrderBy(p => p.Name)
            .ToListAsync(ct);

        var grouped = products.GroupBy(p => p.CategoryId).ToDictionary(g => g.Key, g => g.Select(ProductDto.From).ToList());
        return categories
            .Select(c => new MenuCategoryDto(c.Id, c.Name, grouped.GetValueOrDefault(c.Id) ?? []))
            .Where(c => c.Products.Count > 0)
            .ToList();
    }

    // ── Danh mục ────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<CategoryDto>> GetCategoriesAsync(CancellationToken ct = default)
    {
        return await _db.Categories.AsNoTracking()
            .OrderBy(c => c.SortOrder).ThenBy(c => c.Name)
            .Select(c => new CategoryDto(c.Id, c.Name, c.SortOrder, c.IsActive, c.Products.Count))
            .ToListAsync(ct);
    }

    public async Task<CategoryDto> CreateCategoryAsync(CategoryRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var cat = new Category(req.Name, req.SortOrder);
        _db.Categories.Add(cat);
        await _db.SaveChangesAsync(ct);
        return new CategoryDto(cat.Id, cat.Name, cat.SortOrder, cat.IsActive, 0);
    }

    public async Task<CategoryDto> UpdateCategoryAsync(Guid id, CategoryRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var cat = await _db.Categories.Include(c => c.Products).FirstOrDefaultAsync(c => c.Id == id, ct)
                  ?? throw new NotFoundException("Danh mục", id);
        cat.Update(req.Name, req.SortOrder, req.IsActive);
        await _db.SaveChangesAsync(ct);
        return new CategoryDto(cat.Id, cat.Name, cat.SortOrder, cat.IsActive, cat.Products.Count);
    }

    public async Task DeleteCategoryAsync(Guid id, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var cat = await _db.Categories.FirstOrDefaultAsync(c => c.Id == id, ct)
                  ?? throw new NotFoundException("Danh mục", id);
        if (await _db.Products.AnyAsync(p => p.CategoryId == id, ct))
            throw new BusinessRuleException(ErrorCodes.InUse, "Danh mục còn sản phẩm, không thể xóa.");
        _db.Categories.Remove(cat);
        await _db.SaveChangesAsync(ct);
    }

    // ── Topping ─────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<ToppingDto>> GetToppingsAsync(CancellationToken ct = default)
    {
        return await _db.Toppings.AsNoTracking()
            .OrderBy(t => t.Name)
            .Select(t => ToppingDto.From(t))
            .ToListAsync(ct);
    }

    public async Task<ToppingDto> CreateToppingAsync(ToppingRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var t = new Topping(req.Name, req.Price);
        _db.Toppings.Add(t);
        await _db.SaveChangesAsync(ct);
        return ToppingDto.From(t);
    }

    public async Task<ToppingDto> UpdateToppingAsync(Guid id, ToppingRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var t = await _db.Toppings.FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException("Topping", id);
        var before = new { t.Name, t.Price, t.IsActive };
        t.Update(req.Name, req.Price, req.IsActive);
        _audit.Log("UpdateTopping", nameof(Topping), t.Id, before, new { t.Name, t.Price, t.IsActive });
        await _db.SaveChangesAsync(ct);
        return ToppingDto.From(t);
    }

    // ── Sản phẩm ────────────────────────────────────────────────────────────
    public async Task<IReadOnlyList<ProductDto>> GetProductsAsync(Guid? categoryId, ProductStatus? status,
        string? search, CancellationToken ct = default)
    {
        var q = _db.Products.AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Sizes)
            .Include(p => p.AvailableToppings)
            .AsQueryable();

        if (categoryId.HasValue) q = q.Where(p => p.CategoryId == categoryId);
        if (status.HasValue) q = q.Where(p => p.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            q = q.Where(p => p.Name.ToLower().Contains(term));
        }

        var list = await q.OrderBy(p => p.Category!.SortOrder).ThenBy(p => p.Name).ToListAsync(ct);
        return list.Select(ProductDto.From).ToList();
    }

    public async Task<ProductDto> GetProductAsync(Guid id, CancellationToken ct = default)
    {
        var p = await _db.Products.AsNoTracking()
                    .Include(x => x.Category).Include(x => x.Sizes).Include(x => x.AvailableToppings)
                    .FirstOrDefaultAsync(x => x.Id == id, ct)
                ?? throw new NotFoundException("Sản phẩm", id);
        return ProductDto.From(p);
    }

    public async Task<ProductDto> CreateProductAsync(ProductRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var category = await _db.Categories.FirstOrDefaultAsync(c => c.Id == req.CategoryId, ct)
                       ?? throw new NotFoundException("Danh mục", req.CategoryId);

        if (req.Sizes is null || req.Sizes.Count == 0)
            throw new ValidationException("Sản phẩm phải có ít nhất một kích cỡ.");

        var product = new Product(category.Id, req.Name, req.Description, req.TrackStock, req.InitialStock);
        foreach (var s in req.Sizes)
            product.AddSize(s.Name, s.Price);
        product.EnsureHasActiveSize();

        if (req.ToppingIds is { Count: > 0 })
        {
            var toppings = await _db.Toppings.Where(t => req.ToppingIds.Contains(t.Id)).ToListAsync(ct);
            product.SetToppings(toppings);
        }

        _db.Products.Add(product);
        _audit.Log("CreateProduct", nameof(Product), product.Id, null, new { product.Name, product.TrackStock, product.StockQuantity });
        await _db.SaveChangesAsync(ct);

        return await GetProductAsync(product.Id, ct);
    }

    public async Task<ProductDto> UpdateProductAsync(Guid id, ProductRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var product = await _db.Products
                          .Include(p => p.Sizes)
                          .Include(p => p.AvailableToppings)
                          .FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException("Sản phẩm", id);

        if (!await _db.Categories.AnyAsync(c => c.Id == req.CategoryId, ct))
            throw new NotFoundException("Danh mục", req.CategoryId);

        var before = new { product.Name, Sizes = product.Sizes.Select(s => new { s.Name, s.Price, s.IsActive }).ToList() };
        product.Update(req.CategoryId, req.Name, req.Description);

        // Cập nhật danh sách kích cỡ: giữ nguyên kích cỡ cũ trong CSDL (không xóa cứng) nếu bị bỏ khỏi form.
        var reqSizeIds = req.Sizes.Where(s => s.Id.HasValue).Select(s => s.Id!.Value).ToHashSet();
        foreach (var existing in product.Sizes.Where(s => !reqSizeIds.Contains(s.Id)))
            existing.Update(existing.Name, existing.Price, false);

        foreach (var s in req.Sizes)
        {
            if (s.Id.HasValue)
            {
                var existing = product.Sizes.FirstOrDefault(x => x.Id == s.Id.Value)
                               ?? throw new NotFoundException("Kích cỡ", s.Id.Value);
                existing.Update(s.Name, s.Price, s.IsActive);
            }
            else
            {
                var added = product.AddSize(s.Name, s.Price);
                _db.ProductSizes.Add(added);
            }
        }
        product.EnsureHasActiveSize();

        var toppingIds = req.ToppingIds ?? [];
        var toppings = toppingIds.Count > 0
            ? await _db.Toppings.Where(t => toppingIds.Contains(t.Id)).ToListAsync(ct)
            : [];
        product.SetToppings(toppings);

        _audit.Log("UpdateProduct", nameof(Product), product.Id, before,
            new { product.Name, Sizes = product.Sizes.Select(s => new { s.Name, s.Price, s.IsActive }).ToList() });
        await _db.SaveChangesAsync(ct);
        return await GetProductAsync(product.Id, ct);
    }

    public async Task<ProductDto> ChangeStatusAsync(Guid id, ChangeProductStatusRequest req, CancellationToken ct = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException("Sản phẩm", id);
        var before = product.Status;
        product.ChangeStatus(req.Status, _current.Role);
        _audit.Log("ChangeProductStatus", nameof(Product), product.Id, new { Status = before }, new { product.Status });
        await _db.SaveChangesAsync(ct);
        return await GetProductAsync(product.Id, ct);
    }

    public async Task<ProductDto> AdjustStockAsync(Guid id, StockAdjustmentRequest req, CancellationToken ct = default)
    {
        var reason = Guard.Reason(req.Reason);
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, ct)
                      ?? throw new NotFoundException("Sản phẩm", id);
        var before = product.StockQuantity;
        product.AdjustStock(req.Delta);
        _audit.Log("AdjustStock", nameof(Product), product.Id,
            new { StockQuantity = before }, new { product.StockQuantity, req.Delta }, reason);
        await _db.SaveChangesAsync(ct);
        return await GetProductAsync(product.Id, ct);
    }
}
