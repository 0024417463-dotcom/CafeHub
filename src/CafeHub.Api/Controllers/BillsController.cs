using CafeHub.Application.Dtos;
using CafeHub.Application.Services;
using CafeHub.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeHub.Api.Controllers;

[ApiController]
[Authorize]
public class BillsController : ControllerBase
{
    private readonly BillService _bills;

    public BillsController(BillService bills) => _bills = bills;

    [HttpPost("api/sessions/{sessionId:guid}/bill")]
    public async Task<ActionResult<BillDto>> StartCheckout(Guid sessionId, CancellationToken ct)
    {
        var dto = await _bills.StartCheckoutAsync(sessionId, ct);
        return Created($"/api/bills/{dto.Id}", dto);
    }

    [HttpGet("api/bills/{id:guid}")]
    public Task<BillDto> Get(Guid id, CancellationToken ct) => _bills.GetBillAsync(id, ct);

    [HttpPost("api/bills/{id:guid}/coupon")]
    public Task<BillDto> ApplyCoupon(Guid id, [FromBody] ApplyCouponRequest req, CancellationToken ct) =>
        _bills.ApplyCouponAsync(id, req, ct);

    [HttpDelete("api/bills/{id:guid}/coupon")]
    public Task<BillDto> RemoveCoupon(Guid id, CancellationToken ct) => _bills.RemoveCouponAsync(id, ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/bills/{id:guid}/adjustment")]
    public Task<BillDto> ApplyAdjustment(Guid id, [FromBody] AdjustmentRequest req, CancellationToken ct) =>
        _bills.ApplyAdjustmentAsync(id, req, ct);

    [HttpPost("api/bills/{id:guid}/pay")]
    public Task<PayResponse> Pay(Guid id, [FromBody] PayRequest req, CancellationToken ct) =>
        _bills.PayAsync(id, req, ct);

    [HttpPost("api/bills/{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await _bills.CancelCheckoutAsync(id, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpGet("api/bills")]
    public Task<IReadOnlyList<BillListItemDto>> List([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] BillStatus? status, CancellationToken ct) =>
        _bills.GetBillsAsync(from, to, status, ct);

    // ── Coupons (P2) ────────────────────────────────────────────────────────
    [Authorize(Roles = "Admin")]
    [HttpGet("api/coupons")]
    public Task<IReadOnlyList<CouponDto>> GetCoupons(CancellationToken ct) => _bills.GetCouponsAsync(ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/coupons")]
    public async Task<ActionResult<CouponDto>> CreateCoupon([FromBody] CouponRequest req, CancellationToken ct)
    {
        var dto = await _bills.CreateCouponAsync(req, ct);
        return Created($"/api/coupons/{dto.Id}", dto);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("api/coupons/{id:guid}")]
    public Task<CouponDto> UpdateCoupon(Guid id, [FromBody] CouponRequest req, CancellationToken ct) =>
        _bills.UpdateCouponAsync(id, req, ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/coupons/{id:guid}/activate")]
    public async Task<IActionResult> ActivateCoupon(Guid id, CancellationToken ct)
    {
        await _bills.SetCouponActiveAsync(id, true, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("api/coupons/{id:guid}/deactivate")]
    public async Task<IActionResult> DeactivateCoupon(Guid id, CancellationToken ct)
    {
        await _bills.SetCouponActiveAsync(id, false, ct);
        return NoContent();
    }
}
