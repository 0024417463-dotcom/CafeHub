using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Common;
using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;
using CafeHub.Domain.Services;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Application.Services;

public class TableSessionService
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly ICurrentUser _current;
    private readonly IOrderNotifier _notifier;
    private readonly SettingsAndAuditService _audit;
    private readonly BillCalculator _calculator;

    public TableSessionService(IAppDbContext db, IClock clock, ICurrentUser current,
        IOrderNotifier notifier, SettingsAndAuditService audit, BillCalculator calculator)
    {
        _db = db;
        _clock = clock;
        _current = current;
        _notifier = notifier;
        _audit = audit;
        _calculator = calculator;
    }

    public async Task<IReadOnlyList<TableDto>> GetTablesAsync(CancellationToken ct = default)
    {
        var tables = await _db.CafeTables.AsNoTracking()
            .OrderBy(t => t.Area).ThenBy(t => t.Number)
            .ToListAsync(ct);

        var openSessions = await _db.TableSessions.AsNoTracking()
            .Include(s => s.Orders).ThenInclude(o => o.Items).ThenInclude(i => i.Toppings)
            .Where(s => s.Status != SessionStatus.Closed)
            .ToListAsync(ct);

        var warnHours = await _audit.GetIntAsync("Session.WarnOpenHours", ct);
        var now = _clock.UtcNow;
        var sessionByTable = openSessions.ToDictionary(s => s.TableId);

        return tables.Select(t =>
        {
            SessionSummaryDto? summary = null;
            if (sessionByTable.TryGetValue(t.Id, out var s))
            {
                summary = new SessionSummaryDto(
                    s.Id, s.Status, s.OpenedAt,
                    s.Orders.Count(o => o.State != OrderState.Cancelled),
                    s.Orders.Count(o => o.State is OrderState.Preparing or OrderState.Ready),
                    _calculator.CalculateSubtotal(s),
                    IsSessionOverdue(s.OpenedAt, now, warnHours));
            }
            return new TableDto(t.Id, t.Number, t.Area, t.Status, summary, t.Version);
        }).ToList();
    }

    public async Task<TableDto> CreateTableAsync(TableRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var number = Guard.Required(req.Number, "Số bàn", 20);
        if (await _db.CafeTables.AnyAsync(t => t.Number == number, ct))
            throw new BusinessRuleException(ErrorCodes.DuplicateTableNumber, $"Bàn '{number}' đã tồn tại.");

        var table = new CafeTable(number, req.Area);
        _db.CafeTables.Add(table);
        await _db.SaveChangesAsync(ct);
        return new TableDto(table.Id, table.Number, table.Area, table.Status, null, table.Version);
    }

    public async Task<TableDto> UpdateTableAsync(Guid id, TableRequest req, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var table = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == id, ct)
                    ?? throw new NotFoundException("Bàn", id);
        var number = Guard.Required(req.Number, "Số bàn", 20);
        if (await _db.CafeTables.AnyAsync(t => t.Id != id && t.Number == number, ct))
            throw new BusinessRuleException(ErrorCodes.DuplicateTableNumber, $"Bàn '{number}' đã tồn tại.");

        table.Update(number, req.Area);
        await _db.SaveChangesAsync(ct);
        return new TableDto(table.Id, table.Number, table.Area, table.Status, null, table.Version);
    }

    public async Task LockTableAsync(Guid id, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var table = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == id, ct)
                    ?? throw new NotFoundException("Bàn", id);
        table.Lock();
        _audit.Log("LockTable", nameof(CafeTable), table.Id);
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(table.Id, ct);
    }

    public async Task UnlockTableAsync(Guid id, CancellationToken ct = default)
    {
        _current.RequireAdmin();
        var table = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == id, ct)
                    ?? throw new NotFoundException("Bàn", id);
        table.Unlock();
        _audit.Log("UnlockTable", nameof(CafeTable), table.Id);
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(table.Id, ct);
    }

    /// <summary>Mở phiên cho bàn Trống (BR-20, BR-21).</summary>
    public async Task<OpenSessionResponse> OpenSessionAsync(Guid tableId, CancellationToken ct = default)
    {
        var table = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == tableId, ct)
                    ?? throw new NotFoundException("Bàn", tableId);

        if (await _db.TableSessions.AnyAsync(s => s.TableId == tableId && s.Status != SessionStatus.Closed, ct))
            throw new BusinessRuleException(ErrorCodes.TableNotEmpty, $"Bàn {table.Number} đã có phiên đang mở.");

        var session = table.OpenSession(_current.UserId, _clock.UtcNow);
        _db.TableSessions.Add(session);
        _audit.Log("OpenSession", nameof(TableSession), session.Id, null, new { table.Number });
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(table.Id, ct);
        return new OpenSessionResponse(session.Id);
    }

    public async Task<IReadOnlyList<OpenSessionDto>> GetOpenSessionsAsync(CancellationToken ct = default)
    {
        var warnHours = await _audit.GetIntAsync("Session.WarnOpenHours", ct);
        var now = _clock.UtcNow;
        var list = await _db.TableSessions.AsNoTracking()
            .Include(s => s.Table)
            .Where(s => s.Status != SessionStatus.Closed)
            .OrderBy(s => s.OpenedAt)
            .ToListAsync(ct);

        return list.Select(s => new OpenSessionDto(
            s.Id, s.TableId, s.Table?.Number ?? "", s.Table?.Area ?? "", s.Status, s.OpenedAt,
            IsSessionOverdue(s.OpenedAt, now, warnHours))).ToList();
    }

    public async Task<SessionDto> GetSessionAsync(Guid sessionId, CancellationToken ct = default)
    {
        var s = await _db.TableSessions.AsNoTracking()
                    .Include(x => x.Table)
                    .Include(x => x.Orders).ThenInclude(o => o.Items).ThenInclude(i => i.Toppings)
                    .Include(x => x.Bills)
                    .FirstOrDefaultAsync(x => x.Id == sessionId, ct)
                ?? throw new NotFoundException("Phiên bàn", sessionId);

        var userIds = s.Orders.Select(o => o.CreatedByUserId).Append(s.OpenedByUserId).Distinct().ToList();
        var users = await _db.Users.AsNoTracking()
            .Where(u => userIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Username, ct);

        var warnHours = await _audit.GetIntAsync("Session.WarnOpenHours", ct);
        var orders = s.Orders.OrderBy(o => o.CreatedAt).Select(o => new OrderDto(
            o.Id, o.TableSessionId, s.Table?.Number ?? "", o.State, o.Note, o.CreatedAt,
            users.GetValueOrDefault(o.CreatedByUserId, ""), o.UpdatedAt, o.CancelReason,
            o.Items.Select(OrderItemDto.From).ToList(), o.Total, o.Version)).ToList();

        var pendingBill = s.Bills.FirstOrDefault(b => b.Status == BillStatus.Pending);
        var paidBill = s.Bills.FirstOrDefault(b => b.Status == BillStatus.Paid);

        return new SessionDto(
            s.Id, s.TableId, s.Table?.Number ?? "", s.Table?.Area ?? "", s.Status,
            s.OpenedAt, s.ClosedAt, users.GetValueOrDefault(s.OpenedByUserId, ""),
            s.MergedIntoSessionId, orders, _calculator.CalculateSubtotal(s),
            pendingBill?.Id, paidBill?.Id,
            s.Status != SessionStatus.Closed && IsSessionOverdue(s.OpenedAt, _clock.UtcNow, warnHours),
            s.Version);
    }

    /// <summary>Chuyển bàn (BR-23).</summary>
    public async Task TransferAsync(Guid sessionId, TransferRequest req, CancellationToken ct = default)
    {
        var session = await _db.TableSessions.FirstOrDefaultAsync(s => s.Id == sessionId, ct)
                      ?? throw new NotFoundException("Phiên bàn", sessionId);
        var currentTable = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == session.TableId, ct)
                           ?? throw new NotFoundException("Bàn", session.TableId);
        var targetTable = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == req.TargetTableId, ct)
                          ?? throw new NotFoundException("Bàn đích", req.TargetTableId);

        var fromNumber = currentTable.Number;
        session.TransferTo(currentTable, targetTable);
        _audit.Log("TransferTable", nameof(TableSession), session.Id,
            new { Table = fromNumber }, new { Table = targetTable.Number });
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(null, ct);
    }

    /// <summary>Gộp phiên {sessionId} vào phiên đích (BR-23a).</summary>
    public async Task MergeAsync(Guid sessionId, MergeRequest req, CancellationToken ct = default)
    {
        var source = await _db.TableSessions.Include(s => s.Orders).FirstOrDefaultAsync(s => s.Id == sessionId, ct)
                     ?? throw new NotFoundException("Phiên nguồn", sessionId);
        var target = await _db.TableSessions.Include(s => s.Orders).FirstOrDefaultAsync(s => s.Id == req.TargetSessionId, ct)
                     ?? throw new NotFoundException("Phiên đích", req.TargetSessionId);
        var sourceTable = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == source.TableId, ct)
                          ?? throw new NotFoundException("Bàn nguồn", source.TableId);

        var orderCount = source.Orders.Count;
        source.MergeInto(target, sourceTable, _current.UserId, _clock.UtcNow);
        _audit.Log("MergeSession", nameof(TableSession), source.Id,
            new { SourceTable = sourceTable.Number, OrderCount = orderCount },
            new { MergedIntoSessionId = target.Id });
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(null, ct);
    }

    /// <summary>Đóng phiên không thanh toán (chỉ khi không có đơn hoặc mọi đơn đã hủy — BR-23b).</summary>
    public async Task CloseWithoutPaymentAsync(Guid sessionId, CancellationToken ct = default)
    {
        var session = await _db.TableSessions.Include(s => s.Orders).FirstOrDefaultAsync(s => s.Id == sessionId, ct)
                      ?? throw new NotFoundException("Phiên bàn", sessionId);
        var table = await _db.CafeTables.FirstOrDefaultAsync(t => t.Id == session.TableId, ct)
                    ?? throw new NotFoundException("Bàn", session.TableId);

        session.CloseWithoutPayment(table, _current.UserId, _clock.UtcNow);
        _audit.Log("CloseSessionWithoutPayment", nameof(TableSession), session.Id, null, new { table.Number });
        await _db.SaveChangesAsync(ct);
        await _notifier.TableChangedAsync(table.Id, ct);
    }

    private static bool IsSessionOverdue(DateTime openedAtUtc, DateTime nowUtc, int warnHours)
    {
        if ((nowUtc - openedAtUtc).TotalHours >= warnHours) return true;
        return VietnamTime.LocalDate(openedAtUtc) < VietnamTime.LocalDate(nowUtc);
    }
}
