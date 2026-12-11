using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Application.Services;

public class ReportService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly ICurrentUser _current;
    private readonly SettingsAndAuditService _audit;

    public ReportService(IAppDbContext db, IClock clock, ICurrentUser current, SettingsAndAuditService audit)
    {
        _db = db;
        _clock = clock;
        _current = current;
        _audit = audit;
    }

    public async Task<RevenueReportDto> GetRevenueAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var (startDate, endDate, startUtc, endUtc) = ResolveRange(from, to);

        var bills = await _db.Bills.AsNoTracking()
            .Include(b => b.Payment)
            .Where(b => b.Status == BillStatus.Paid && b.Payment != null
                        && b.Payment.PaidAt >= startUtc && b.Payment.PaidAt < endUtc)
            .ToListAsync(ct);

        var byMethod = Enum.GetValues<PaymentMethod>()
            .ToDictionary(m => m, m => bills.Where(b => b.Payment!.Method == m).Sum(b => b.Total));

        var days = bills
            .GroupBy(b => VietnamTime.LocalDate(b.Payment!.PaidAt))
            .OrderBy(g => g.Key)
            .Select(g => new RevenueDayDto(g.Key, g.Sum(b => b.Total), g.Count()))
            .ToList();

        return new RevenueReportDto(
            startDate, endDate,
            bills.Sum(b => b.Total), bills.Count,
            bills.Sum(b => b.Subtotal), bills.Sum(b => b.DiscountAmount), bills.Sum(b => b.AdjustmentAmount),
            byMethod, days);
    }

    public async Task<IReadOnlyList<TopProductDto>> GetTopProductsAsync(DateOnly? from, DateOnly? to,
        int top = 10, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        top = Math.Clamp(top, 1, 50);
        var (_, _, startUtc, endUtc) = ResolveRange(from, to);

        var orders = await _db.Orders.AsNoTracking()
            .Include(o => o.Items).ThenInclude(i => i.Toppings)
            .Where(o => o.State == OrderState.Completed && o.CreatedAt >= startUtc && o.CreatedAt < endUtc)
            .ToListAsync(ct);

        return orders.SelectMany(o => o.Items)
            .GroupBy(i => i.ProductId)
            .Select(g => new TopProductDto(
                g.Key,
                g.Last().ProductNameSnapshot,
                g.Sum(i => i.Quantity),
                g.Sum(i => i.LineTotal())))
            .OrderByDescending(x => x.Quantity).ThenByDescending(x => x.Revenue)
            .Take(top)
            .ToList();
    }

    public async Task<CancellationReportDto> GetCancellationsAsync(DateOnly? from, DateOnly? to, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var (_, _, startUtc, endUtc) = ResolveRange(from, to);

        var orders = await _db.Orders.AsNoTracking()
            .Where(o => o.CreatedAt >= startUtc && o.CreatedAt < endUtc)
            .ToListAsync(ct);

        var cancelled = orders.Where(o => o.State == OrderState.Cancelled).OrderByDescending(o => o.UpdatedAt).ToList();
        var sessionIds = cancelled.Select(o => o.TableSessionId).Distinct().ToList();
        var tableBySession = await _db.TableSessions.AsNoTracking()
            .Include(s => s.Table)
            .Where(s => sessionIds.Contains(s.Id))
            .ToDictionaryAsync(s => s.Id, s => s.Table?.Number ?? "", ct);

        var userIds = cancelled.Where(o => o.UpdatedByUserId.HasValue).Select(o => o.UpdatedByUserId!.Value).Distinct().ToList();
        var users = await _db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Username, ct);

        var reasons = cancelled.Select(o => new CancelReasonDto(
            o.Id,
            tableBySession.GetValueOrDefault(o.TableSessionId, ""),
            o.CancelReason ?? "",
            o.UpdatedAt ?? o.CreatedAt,
            o.UpdatedByUserId.HasValue ? users.GetValueOrDefault(o.UpdatedByUserId.Value) : null)).ToList();

        var rate = orders.Count == 0 ? 0 : Math.Round((double)cancelled.Count * 100 / orders.Count, 1);
        return new CancellationReportDto(orders.Count, cancelled.Count, rate, reasons);
    }

    public async Task<IReadOnlyList<LowStockDto>> GetLowStockAsync(CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var threshold = await _audit.GetIntAsync("Stock.LowThreshold", ct);
        return await _db.Products.AsNoTracking()
            .Where(p => p.TrackStock && p.Status != ProductStatus.Discontinued && (p.StockQuantity ?? 0) < threshold)
            .OrderBy(p => p.StockQuantity)
            .Select(p => new LowStockDto(p.Id, p.Name, p.StockQuantity ?? 0, threshold))
            .ToListAsync(ct);
    }

    private (DateOnly From, DateOnly To, DateTime StartUtc, DateTime EndUtc) ResolveRange(DateOnly? from, DateOnly? to)
    {
        var today = VietnamTime.LocalDate(_clock.UtcNow);
        var start = from ?? today;
        var end = to ?? today;
        return (start, end, VietnamTime.StartOfDayUtc(start), VietnamTime.StartOfDayUtc(end.AddDays(1)));
    }
}
