using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeHub.Api.Controllers;

[ApiController]
[Authorize]
public class MenuController : ControllerBase
{
    private readonly IMenuService _menu;

    public MenuController(IMenuService menu) => _menu = menu;

    [HttpGet("api/menu")]
    public Task<IReadOnlyList<MenuCategoryDto>> GetCounterMenu(CancellationToken ct) =>
        _menu.GetMenuForCounterAsync(ct);

    [HttpGet("api/categories")]
    public Task<IReadOnlyList<CategoryDto>> GetCategories(CancellationToken ct) =>
        _menu.GetCategoriesAsync(ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/categories")]
    public async Task<ActionResult<CategoryDto>> CreateCategory([FromBody] CategoryRequest req, CancellationToken ct)
    {
        var dto = await _menu.CreateCategoryAsync(req, ct);
        return Created($"/api/categories/{dto.Id}", dto);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("api/categories/{id:guid}")]
    public Task<CategoryDto> UpdateCategory(Guid id, [FromBody] CategoryRequest req, CancellationToken ct) =>
        _menu.UpdateCategoryAsync(id, req, ct);

    [Authorize(Roles = "Admin")]
    [HttpDelete("api/categories/{id:guid}")]
    public async Task<IActionResult> DeleteCategory(Guid id, CancellationToken ct)
    {
        await _menu.DeleteCategoryAsync(id, ct);
        return NoContent();
    }

    [HttpGet("api/products")]
    public Task<IReadOnlyList<ProductDto>> GetProducts([FromQuery] Guid? categoryId,
        [FromQuery] ProductStatus? status, [FromQuery] string? search, CancellationToken ct) =>
        _menu.GetProductsAsync(categoryId, status, search, ct);

    [HttpGet("api/products/{id:guid}")]
    public Task<ProductDto> GetProduct(Guid id, CancellationToken ct) => _menu.GetProductAsync(id, ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/products")]
    public async Task<ActionResult<ProductDto>> CreateProduct([FromBody] ProductRequest req, CancellationToken ct)
    {
        var dto = await _menu.CreateProductAsync(req, ct);
        return Created($"/api/products/{dto.Id}", dto);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("api/products/{id:guid}")]
    public Task<ProductDto> UpdateProduct(Guid id, [FromBody] ProductRequest req, CancellationToken ct) =>
        _menu.UpdateProductAsync(id, req, ct);

    [HttpPatch("api/products/{id:guid}/status")]
    public Task<ProductDto> ChangeStatus(Guid id, [FromBody] ChangeProductStatusRequest req, CancellationToken ct) =>
        _menu.ChangeStatusAsync(id, req, ct);

    [HttpPost("api/products/{id:guid}/stock-adjustments")]
    public Task<ProductDto> AdjustStock(Guid id, [FromBody] StockAdjustmentRequest req, CancellationToken ct) =>
        _menu.AdjustStockAsync(id, req, ct);

    [HttpGet("api/toppings")]
    public Task<IReadOnlyList<ToppingDto>> GetToppings(CancellationToken ct) => _menu.GetToppingsAsync(ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/toppings")]
    public async Task<ActionResult<ToppingDto>> CreateTopping([FromBody] ToppingRequest req, CancellationToken ct)
    {
        var dto = await _menu.CreateToppingAsync(req, ct);
        return Created($"/api/toppings/{dto.Id}", dto);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("api/toppings/{id:guid}")]
    public Task<ToppingDto> UpdateTopping(Guid id, [FromBody] ToppingRequest req, CancellationToken ct) =>
        _menu.UpdateToppingAsync(id, req, ct);
}
