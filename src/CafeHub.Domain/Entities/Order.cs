using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

public class Order : Entity
{
    public const int MaxItems = 50;

    public Guid TableSessionId { get; private set; }
    public OrderState State { get; private set; } = OrderState.Preparing;
    public string IdempotencyKey { get; private set; } = string.Empty;
    public string? Note { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public Guid CreatedByUserId { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public Guid? UpdatedByUserId { get; private set; }
    public string? CancelReason { get; private set; }

    public List<OrderItem> Items { get; private set; } = new();

    private Order() { }

    /// <summary>Tạo đơn: khởi tạo thẳng ở Preparing vì chính Nhân viên là người nhập.</summary>
    public static Order Create(Guid tableSessionId, string idempotencyKey, string? note,
        Guid createdByUserId, DateTime now, IReadOnlyCollection<OrderItem> items)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey) || idempotencyKey.Length > 64)
            throw new ValidationException("Thiếu hoặc sai Idempotency-Key.");
        if (items.Count == 0) throw new ValidationException("Đơn phải có ít nhất một món.");
        if (items.Count > MaxItems) throw new ValidationException($"Đơn tối đa {MaxItems} dòng.");
        var trimmedNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        if (trimmedNote?.Length > 200) throw new ValidationException("Ghi chú tối đa 200 ký tự.");

        var order = new Order
        {
            TableSessionId = tableSessionId,
            IdempotencyKey = idempotencyKey,
            Note = trimmedNote,
            CreatedByUserId = createdByUserId,
            CreatedAt = now,
            State = OrderState.Preparing
        };
        foreach (var item in items) item.AttachTo(order.Id);
        order.Items.AddRange(items);
        return order;
    }

    public long Total => Items.Sum(i => i.LineTotal());

    public bool IsFinal => OrderStateBehavior.For(State).IsFinal;

    public void MarkReady(Guid userId, DateTime now) =>
        Transition(OrderStateBehavior.For(State).MarkReady(), userId, now);

    public void Complete(Guid userId, DateTime now) =>
        Transition(OrderStateBehavior.For(State).Complete(), userId, now);

    /// <summary>Hủy: bắt buộc lý do (BR-32). Cộng lại kho do tầng service thực hiện qua <see cref="Product.RestoreStock"/>.</summary>
    public void Cancel(string? reason, UserRole actorRole, Guid userId, DateTime now)
    {
        var next = OrderStateBehavior.For(State).Cancel(actorRole);
        CancelReason = Guard.Reason(reason);
        Transition(next, userId, now);
    }

    internal void MoveToSession(Guid sessionId) => TableSessionId = sessionId;

    private void Transition(OrderState next, Guid userId, DateTime now)
    {
        State = next;
        UpdatedAt = now;
        UpdatedByUserId = userId;
    }
}
