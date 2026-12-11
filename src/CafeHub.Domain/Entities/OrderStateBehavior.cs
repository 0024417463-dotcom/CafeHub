using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Domain.Entities;

/// <summary>
/// Mẫu State (spec 11.2): mỗi trạng thái đơn là một đối tượng tự quyết định chuyển tiếp nào hợp lệ.
/// Chuyển sai → BusinessRuleException(INVALID_STATE_TRANSITION).
/// </summary>
public abstract class OrderStateBehavior
{
    public abstract OrderState State { get; }

    public virtual OrderState MarkReady() => throw Invalid("Sẵn sàng");
    public virtual OrderState Complete() => throw Invalid("Hoàn tất");
    public virtual OrderState Cancel(UserRole actorRole) => throw Invalid("Đã hủy");

    public bool IsFinal => State is OrderState.Completed or OrderState.Cancelled;

    protected BusinessRuleException Invalid(string target) =>
        new(ErrorCodes.InvalidStateTransition,
            $"Không thể chuyển đơn từ '{OrderStateNames.Vi(State)}' sang '{target}'.");

    public static OrderStateBehavior For(OrderState state) => state switch
    {
        OrderState.Preparing => new PreparingState(),
        OrderState.Ready => new ReadyState(),
        OrderState.Completed => new CompletedState(),
        OrderState.Cancelled => new CancelledState(),
        _ => throw new ArgumentOutOfRangeException(nameof(state))
    };

    private sealed class PreparingState : OrderStateBehavior
    {
        public override OrderState State => OrderState.Preparing;
        public override OrderState MarkReady() => OrderState.Ready;
        public override OrderState Cancel(UserRole actorRole) => OrderState.Cancelled;
    }

    private sealed class ReadyState : OrderStateBehavior
    {
        public override OrderState State => OrderState.Ready;
        public override OrderState Complete() => OrderState.Completed;

        // Sẵn sàng → Đã hủy: chỉ Quản trị (lỗi phía quán).
        public override OrderState Cancel(UserRole actorRole) =>
            actorRole == UserRole.Admin
                ? OrderState.Cancelled
                : throw new ForbiddenException("Đơn đã Sẵn sàng chỉ Quản trị được hủy.");
    }

    private sealed class CompletedState : OrderStateBehavior
    {
        public override OrderState State => OrderState.Completed;
    }

    private sealed class CancelledState : OrderStateBehavior
    {
        public override OrderState State => OrderState.Cancelled;
    }
}

public static class OrderStateNames
{
    public static string Vi(OrderState s) => s switch
    {
        OrderState.Preparing => "Đang pha chế",
        OrderState.Ready => "Sẵn sàng",
        OrderState.Completed => "Hoàn tất",
        OrderState.Cancelled => "Đã hủy",
        _ => s.ToString()
    };
}
