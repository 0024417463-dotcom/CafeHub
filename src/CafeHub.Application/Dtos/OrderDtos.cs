using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;

namespace CafeHub.Application.Dtos;

/// <summary>
/// Request tạo đơn. KHÔNG có trường giá — client có gửi "price" cũng bị bỏ qua, máy chủ tự tính (GP-1, BR-24).
/// </summary>
public record CreateOrderRequest(string? Note, IReadOnlyList<CreateOrderItemRequest> Items);

public record CreateOrderItemRequest(
    Guid ProductId,
    Guid ProductSizeId,
    int Quantity,
    IReadOnlyList<Guid>? ToppingIds,
    int SugarLevel = 100,
    IceLevel IceLevel = IceLevel.Normal);

public record OrderItemToppingDto(string Name, long Price);

public record OrderItemDto(
    Guid Id,
    Guid ProductId,
    string ProductName,
    string SizeName,
    long BasePrice,
    long UnitPrice,
    int Quantity,
    int SugarLevel,
    IceLevel IceLevel,
    IReadOnlyList<OrderItemToppingDto> Toppings,
    long LineTotal)
{
    public static OrderItemDto From(OrderItem i) => new(
        i.Id, i.ProductId, i.ProductNameSnapshot, i.SizeNameSnapshot, i.PriceSnapshot, i.UnitPrice(),
        i.Quantity, i.SugarLevel, i.IceLevel,
        i.Toppings.Select(t => new OrderItemToppingDto(t.ToppingNameSnapshot, t.PriceSnapshot)).ToList(),
        i.LineTotal());
}

public record OrderDto(
    Guid Id,
    Guid SessionId,
    string TableNumber,
    OrderState State,
    string? Note,
    DateTime CreatedAt,
    string CreatedBy,
    DateTime? UpdatedAt,
    string? CancelReason,
    IReadOnlyList<OrderItemDto> Items,
    long Total,
    Guid Version);

/// <summary>Version: lấy từ lần đọc trước để phát hiện người khác đã sửa (tùy chọn).</summary>
public record OrderActionRequest(Guid? Version);

public record CancelOrderRequest(string Reason, Guid? Version);
