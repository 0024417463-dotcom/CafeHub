using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Common;
using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;
using CafeHub.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Application.Services;

public class BillService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly ICurrentUser _current;
    private readonly IOrderNotifier _notifier;
    private readonly SettingsAndAuditService _audit;
    private readonly BillCalculator _calculator;

    public BillService(IAppDbContext db, IClock clock, ICurrentUser current,
        IOrderNotifier notifier, SettingsAndAuditService audit, BillCalculator calculator)
    {
        _db = db;
        _clock = clock;
        _current = current;
        _notifier = notifier;
        _audit = audit;
        _calculator = calculator;
    }

    /// <summary>Bắt đầu thu tiền: tạo Bill Pending và khóa phiên (BR-41..43).</summary>
    public async Task<BillDto> StartCheckoutAsync(Guid sessionId, CancellationToken ct = default)
    {
        var session = await _db.TableSessions
                          .Include(s => s.Orders).ThenInclude(o => o.Items).ThenInclude(i => i.Toppings)
                          .Include(s => s.Bills)
                          .FirstOrDefaultAsync(s => s.Id == sessionId, ct)
                      ?? throw new NotFoundException("Phiên bàn", sessionId);

        if (session.Bills.Any(b => b.Status is BillStatus.Pending or BillStatus.Paid))
            throw new BusinessRuleException(ErrorCodes.SessionLocked, "Phiên này đã có hóa đơn đang thu hoặc đã thanh toán.");

        var bill = _calculator.Calculate(session, _current.UserId, _clock.UtcNow);
        _db.Bills.Add(bill);
        _audit.Log("StartCheckout", nameof(Bill), bill.Id, null, new { sessionId, bill.Subtotal });
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(session.TableId, ct);
        return await GetBillAsync(bill.Id, ct);
    }

    public async Task<BillDto> GetBillAsync(Guid billId, CancellationToken ct = default)
    {
        var bill = await _db.Bills.AsNoTracking()
                       .Include(b => b.Coupon)
                       .Include(b => b.Payment)
                       .FirstOrDefaultAsync(b => b.Id == billId, ct)
                   ?? throw new NotFoundException("Hóa đơn", billId);

        var session = await _db.TableSessions.AsNoTracking()
                          .Include(s => s.Table)
                          .Include(s => s.Orders).ThenInclude(o => o.Items).ThenInclude(i => i.Toppings)
                          .FirstOrDefaultAsync(s => s.Id == bill.TableSessionId, ct)
                      ?? throw new NotFoundException("Phiên bàn", bill.TableSessionId);

        var userIds = new List<Guid> { bill.CreatedByUserId };
        if (bill.Payment is not null) userIds.Add(bill.Payment.ReceivedByUserId);
        var users = await _db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Username, ct);

        var lines = session.ValidOrders
            .SelectMany(o => o.Items)
            .Select(i => new BillLineDto(
                i.ProductNameSnapshot,
                i.SizeNameSnapshot,
                string.Join(", ", i.Toppings.Select(t => t.ToppingNameSnapshot)),
                i.UnitPrice(),
                i.Quantity,
                i.LineTotal()))
            .ToList();

        PaymentDto? payment = bill.Payment is null
            ? null
            : new PaymentDto(bill.Payment.Method, bill.Payment.Amount, bill.Payment.PaidAt,
                users.GetValueOrDefault(bill.Payment.ReceivedByUserId, ""));

        return new BillDto(
            bill.Id, bill.TableSessionId, session.Table?.Number ?? "", bill.Status,
            lines, bill.Subtotal, bill.DiscountAmount, bill.Coupon?.Code,
            bill.AdjustmentAmount, bill.AdjustmentReason, bill.Total,
            bill.CreatedAt, users.GetValueOrDefault(bill.CreatedByUserId, ""),
            payment, bill.Version);
    }

    public async Task<BillDto> ApplyCouponAsync(Guid billId, ApplyCouponRequest req, CancellationToken ct = default)
    {
        var code = Coupon.NormalizeCode(req.Code);
        var bill = await _db.Bills.Include(b => b.Coupon).FirstOrDefaultAsync(b => b.Id == billId, ct)
                   ?? throw new NotFoundException("Hóa đơn", billId);
        var coupon = await _db.Coupons.FirstOrDefaultAsync(c => c.Code == code, ct)
                     ?? throw new BusinessRuleException(ErrorCodes.CouponInvalid, $"Không tìm thấy mã '{code}'.");

        bill.ApplyCoupon(coupon, _clock.UtcNow);
        _audit.Log("ApplyCoupon", nameof(Bill), bill.Id, null, new { coupon.Code, bill.DiscountAmount, bill.Total });
        await _db.SaveChangesAsync(ct);
        return await GetBillAsync(bill.Id, ct);
    }

    public async Task<BillDto> RemoveCouponAsync(Guid billId, CancellationToken ct = default)
    {
        var bill = await _db.Bills.Include(b => b.Coupon).FirstOrDefaultAsync(b => b.Id == billId, ct)
                   ?? throw new NotFoundException("Hóa đơn", billId);
        var code = bill.Coupon?.Code;
        bill.RemoveCoupon();
        _audit.Log("RemoveCoupon", nameof(Bill), bill.Id, new { Code = code }, new { bill.Total });
        await _db.SaveChangesAsync(ct);
        return await GetBillAsync(bill.Id, ct);
    }

    public async Task<BillDto> ApplyAdjustmentAsync(Guid billId, AdjustmentRequest req, CancellationToken ct = default)
    {
        var bill = await _db.Bills.FirstOrDefaultAsync(b => b.Id == billId, ct)
                   ?? throw new NotFoundException("Hóa đơn", billId);
        var before = new { bill.AdjustmentAmount, bill.Total };
        bill.ApplyAdjustment(req.Amount, req.Reason, _current.Role, _current.UserId);
        _audit.Log("AdjustBill", nameof(Bill), bill.Id, before,
            new { bill.AdjustmentAmount, bill.Total }, bill.AdjustmentReason);
        await _db.SaveChangesAsync(ct);
        return await GetBillAsync(bill.Id, ct);
    }

    public async Task<PayResponse> PayAsync(Guid billId, PayRequest req, CancellationToken ct = default)
    {
        var bill = await _db.Bills.Include(b => b.Payment).FirstOrDefaultAsync(b => b.Id == billId, ct)
                   ?? throw new NotFoundException("Hóa đơn", billId);
        bill.EnsureVersion(req.Version);

        long? change = null;
        if (req.Method == PaymentMethod.Cash && req.CashReceived.HasValue)
        {
            if (req.CashReceived.Value < bill.Total)
                throw new ValidationException($"Tiền khách đưa ({req.CashReceived.Value:N0} ₫) ít hơn tổng hóa đơn ({bill.Total:N0} ₫).");
            change = req.CashReceived.Value - bill.Total;
        }

        var session = await _db.TableSessions.FirstOrDefaultAsync(s => s.Id == bill.TableSessionId, ct)
                      ?? throw new NotFoundException("Phiên bàn", bill.TableSessionId);
        var table = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == session.TableId, ct)
                    ?? throw new NotFoundException("Bàn", session.TableId);

        var now = _clock.UtcNow;
        var payment = bill.Pay(req.Method, _current.UserId, now);
        _db.Payments.Add(payment);
        session.CloseAfterPayment(table, _current.UserId, now);

        _audit.Log("PayBill", nameof(Bill), bill.Id, null, new { req.Method, payment.Amount, table.Number });
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(table.Id, ct);
        return new PayResponse(await GetBillAsync(bill.Id, ct), change);
    }

    public async Task CancelCheckoutAsync(Guid billId, CancellationToken ct = default)
    {
        var bill = await _db.Bills.Include(b => b.Coupon).FirstOrDefaultAsync(b => b.Id == billId, ct)
                   ?? throw new NotFoundException("Hóa đơn", billId);
        var session = await _db.TableSessions.FirstOrDefaultAsync(s => s.Id == bill.TableSessionId, ct)
                      ?? throw new NotFoundException("Phiên bàn", bill.TableSessionId);

        bill.Cancel();
        session.Unlock();
        _audit.Log("CancelBill", nameof(Bill), bill.Id);
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(session.TableId, ct);
    }

    public async Task<IReadOnlyList<BillListItemDto>> GetBillsAsync(DateOnly? from, DateOnly? to,
        BillStatus? status, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var q = _db.Bills.AsNoTracking().Include(b => b.Payment).AsQueryable();
        if (status.HasValue) q = q.Where(b => b.Status == status);
        if (from.HasValue)
        {
            var start = VietnamTime.StartOfDayUtc(from.Value);
            q = q.Where(b => b.CreatedAt >= start);
        }
        if (to.HasValue)
        {
            var end = VietnamTime.StartOfDayUtc(to.Value.AddDays(1));
            q = q.Where(b => b.CreatedAt < end);
        }

        var bills = await q.OrderByDescending(b => b.CreatedAt).Take(200).ToListAsync(ct);
        var sessionIds = bills.Select(b => b.TableSessionId).Distinct().ToList();
        var tableBySession = await _db.TableSessions.AsNoTracking()
            .Include(s => s.Table)
            .Where(s => sessionIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Table?.Number ?? "", ct);

        return bills.Select(b => new BillListItemDto(
            b.Id, tableBySession.GetValueOrDefault(b.TableSessionId, ""),
            b.Status, b.Subtotal, b.DiscountAmount, b.AdjustmentAmount, b.Total,
            b.CreatedAt, b.Payment?.Method, b.Payment?.PaidAt)).ToList();
    }

    // ── Mã giảm giá (P2) ────────────────────────────────────────────────────
    public async Task<IReadOnlyList<CouponDto>> GetCouponsAsync(CancellationToken ct = default)
    {
        _current.RequireAdmin();
        return await _db.Coupons.AsNoTracking()
            .OrderByDescending(c => c.IsActive).ThenBy(c => c.Code)
            .Select(c => CouponDto.From(c))
            .ToListAsync(ct);
    }

    public async Task<CouponDto> CreateCouponAsync(CouponRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var code = Coupon.NormalizeCode(req.Code);
        if (await _db.Coupons.AnyAsync(c => c.Code == code, ct))
            throw new BusinessRuleException(ErrorCodes.DuplicateCouponCode, $"Mã '{code}' đã tồn tại.");

        var coupon = new Coupon(code, req.Type, req.Value, req.MaxDiscount, req.MinOrderAmount,
            req.ValidFrom, req.ValidTo, req.TotalUses);
        _db.Coupons.Add(coupon);
        _audit.Log("CreateCoupon", nameof(Coupon), coupon.Id, null, new { coupon.Code, coupon.Type, coupon.Value });
        await _db.SaveChangesAsync(ct);
        return CouponDto.From(coupon);
    }

    public async Task<CouponDto> UpdateCouponAsync(Guid id, CouponRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var coupon = await _db.Coupons.FirstOrDefaultAsync(c => c.Id == id, ct)
                     ?? throw new NotFoundException("Mã giảm giá", id);
        coupon.Update(req.Type, req.Value, req.MaxDiscount, req.MinOrderAmount, req.ValidFrom, req.ValidTo, req.TotalUses);
        _audit.Log("UpdateCoupon", nameof(Coupon), coupon.Id);
        await _db.SaveChangesAsync(ct);
        return CouponDto.From(coupon);
    }

    public async Task SetCouponActiveAsync(Guid id, bool active, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var coupon = await _db.Coupons.FirstOrDefaultAsync(c => c.Id == id, ct)
                     ?? throw new NotFoundException("Mã giảm giá", id);
        if (active) coupon.Activate(); else coupon.Deactivate();
        _audit.Log(active ? "ActivateCoupon" : "DeactivateCoupon", nameof(Coupon), coupon.Id);
        await _db.SaveChangesAsync(ct);
    }
}
