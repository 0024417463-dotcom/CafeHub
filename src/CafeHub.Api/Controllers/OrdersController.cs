using CafeHub.Application.Dtos;
using CafeHub.Application.Services;
using CafeHub.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeHub.Api.Controllers;

[ApiController]
[Authorize]
public class OrdersController : ControllerBase
{
    private readonly OrderService _orders;

    public OrdersController(OrderService orders) => _orders = orders;

    [HttpPost("api/sessions/{sessionId:guid}/orders")]
    public async Task<ActionResult<OrderDto>> Create(
        Guid sessionId,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        [FromBody] CreateOrderRequest req,
        CancellationToken ct)
    {
        var (order, isDuplicate) = await _orders.CreateOrderAsync(sessionId, idempotencyKey ?? string.Empty, req, ct);
        return isDuplicate ? Ok(order) : Created($"/api/orders/{order.Id}", order);
    }

    [HttpGet("api/orders")]
    public Task<IReadOnlyList<OrderDto>> Queue([FromQuery] string? state, CancellationToken ct)
    {
        List<OrderState>? states = null;
        if (!string.IsNullOrWhiteSpace(state))
        {
            states = state.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Enum.TryParse<OrderState>(s, true, out var parsed) ? parsed : (OrderState?)null)
                .Where(s => s.HasValue)
                .Select(s => s!.Value)
                .ToList();
        }
        return _orders.GetQueueAsync(states, ct);
    }

    [HttpGet("api/orders/{id:guid}")]
    public Task<OrderDto> Get(Guid id, CancellationToken ct) => _orders.GetOrderAsync(id, ct);

    [HttpPost("api/orders/{id:guid}/ready")]
    public Task<OrderDto> MarkReady(Guid id, [FromBody] OrderActionRequest? req, CancellationToken ct) =>
        _orders.MarkReadyAsync(id, req, ct);

    [HttpPost("api/orders/{id:guid}/complete")]
    public Task<OrderDto> Complete(Guid id, [FromBody] OrderActionRequest? req, CancellationToken ct) =>
        _orders.CompleteAsync(id, req, ct);

    [HttpPost("api/orders/{id:guid}/cancel")]
    public Task<OrderDto> Cancel(Guid id, [FromBody] CancelOrderRequest req, CancellationToken ct) =>
        _orders.CancelAsync(id, req, ct);
}
