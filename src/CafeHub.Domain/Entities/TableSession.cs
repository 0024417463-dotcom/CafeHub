using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

/// <summary>Phiên bàn: gom các đơn của một lượt khách từ lúc ngồi đến lúc thanh toán.</summary>
public class TableSession : Entity
{
    public Guid TableId { get; private set; }
    public CafeTable? Table { get; private set; }
    public SessionStatus Status { get; private set; } = SessionStatus.Open;
    public DateTime OpenedAt { get; private set; }
    public DateTime? ClosedAt { get; private set; }
    public Guid OpenedByUserId { get; private set; }
    public Guid? ClosedByUserId { get; private set; }
    public Guid? MergedIntoSessionId { get; private set; }

    public List<Order> Orders { get; private set; } = new();
    public List<Bill> Bills { get; private set; } = new();

    private TableSession() { }

    internal TableSession(Guid tableId, Guid openedByUserId, DateTime openedAt)
    {
        TableId = tableId;
        OpenedByUserId = openedByUserId;
        OpenedAt = openedAt;
    }

    public IEnumerable<Order> ValidOrders => Orders.Where(o => o.State != OrderState.Cancelled);

    public bool HasRunningOrders => Orders.Any(o => o.State is OrderState.Preparing or OrderState.Ready);

    public int PreparingCount => Orders.Count(o => o.State == OrderState.Preparing);

    public void EnsureOpen()
    {
        if (Status == SessionStatus.Locked)
            throw new BusinessRuleException(ErrorCodes.SessionLocked, "Phiên đang thu tiền, không nhận thao tác này.");
        if (Status != SessionStatus.Open)
            throw new BusinessRuleException(ErrorCodes.SessionNotOpen, "Phiên đã đóng.");
    }

    /// <summary>Thêm đơn vào phiên: phiên phải Open, chưa vượt số đơn Preparing tối đa (BR-42, D1).</summary>
    public void AddOrder(Order order, int maxPreparing)
    {
        EnsureOpen();
        if (PreparingCount >= maxPreparing)
            throw new BusinessRuleException(ErrorCodes.TooManyPreparingOrders,
                $"Bàn đang có {PreparingCount} đơn chờ pha chế (tối đa {maxPreparing}). Hãy hoàn thành bớt trước khi gửi thêm.");
        Orders.Add(order);
    }

    /// <summary>Chuyển phiên sang bàn Trống khác (BR-23).</summary>
    public void TransferTo(CafeTable currentTable, CafeTable target)
    {
        EnsureOpen();
        if (currentTable.Id != TableId) throw new InvalidOperationException("Bàn hiện tại không khớp phiên.");
        if (target.Id == TableId)
            throw new BusinessRuleException(ErrorCodes.TableNotEmpty, "Bàn đích trùng bàn hiện tại.");
        target.Occupy();
        currentTable.Release();
        TableId = target.Id;
        Table = target;
    }

    /// <summary>Gộp phiên này vào phiên đích; đơn chuyển sang phiên đích, phiên này đóng (BR-23a).</summary>
    public void MergeInto(TableSession target, CafeTable thisTable, Guid userId, DateTime now)
    {
        if (target.Id == Id)
            throw new BusinessRuleException(ErrorCodes.SessionNotOpen, "Không thể gộp phiên với chính nó.");
        EnsureOpen();
        target.EnsureOpen();

        foreach (var order in Orders.ToList())
        {
            order.MoveToSession(target.Id);
            Orders.Remove(order);
            target.Orders.Add(order);
        }

        Status = SessionStatus.Closed;
        ClosedAt = now;
        ClosedByUserId = userId;
        MergedIntoSessionId = target.Id;
        thisTable.Release();
    }

    /// <summary>Bắt đầu thu tiền: khóa phiên, không nhận đơn mới (BR-42).</summary>
    public void Lock()
    {
        EnsureOpen();
        if (HasRunningOrders)
            throw new BusinessRuleException(ErrorCodes.OrdersStillRunning,
                "Còn đơn đang pha chế / chưa mang ra. Hoàn tất hoặc hủy trước khi thu tiền.");
        if (!Orders.Any(o => o.State == OrderState.Completed))
            throw new BusinessRuleException(ErrorCodes.NoCompletedOrders,
                "Phiên chưa có đơn hoàn tất nào để thu tiền. Dùng chức năng đóng phiên.");
        Status = SessionStatus.Locked;
    }

    public void Unlock()
    {
        if (Status != SessionStatus.Locked)
            throw new BusinessRuleException(ErrorCodes.SessionNotOpen, "Phiên không ở trạng thái đang thu tiền.");
        Status = SessionStatus.Open;
    }

    /// <summary>Đóng sau khi thanh toán xong: bàn về Trống.</summary>
    public void CloseAfterPayment(CafeTable table, Guid userId, DateTime now)
    {
        if (Status != SessionStatus.Locked)
            throw new BusinessRuleException(ErrorCodes.SessionNotOpen, "Phiên không ở trạng thái đang thu tiền.");
        Close(table, userId, now);
    }

    /// <summary>Đóng phiên không cần thanh toán: không có đơn hoặc mọi đơn đều đã hủy (BR-23b).</summary>
    public void CloseWithoutPayment(CafeTable table, Guid userId, DateTime now)
    {
        EnsureOpen();
        if (Orders.Any(o => o.State != OrderState.Cancelled))
            throw new BusinessRuleException(ErrorCodes.SessionHasOrders,
                "Phiên còn đơn chưa hủy, phải thu tiền trước khi đóng.");
        Close(table, userId, now);
    }

    private void Close(CafeTable table, Guid userId, DateTime now)
    {
        Status = SessionStatus.Closed;
        ClosedAt = now;
        ClosedByUserId = userId;
        table.Release();
    }
}
