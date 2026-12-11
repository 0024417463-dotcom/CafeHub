namespace CafeHub.Application.Abstractions;

/// <summary>
/// Mẫu Observer (spec 11.2): service phát sự kiện, không cần biết kênh thông báo (SignalR, log, không làm gì...).
/// </summary>
public interface IOrderNotifier
{
    Task OrderChangedAsync(Guid orderId, Guid sessionId, string eventName, CancellationToken ct = default);
    Task TableChangedAsync(Guid? tableId, CancellationToken ct = default);
}

public sealed class NullOrderNotifier : IOrderNotifier
{
    public Task OrderChangedAsync(Guid orderId, Guid sessionId, string eventName, CancellationToken ct = default) =>
        Task.CompletedTask;

    public Task TableChangedAsync(Guid? tableId, CancellationToken ct = default) => Task.CompletedTask;
}

public static class NotifierEvents
{
    public const string OrderCreated = "OrderCreated";
    public const string OrderStateChanged = "OrderStateChanged";
    public const string TableStatusChanged = "TableStatusChanged";
    public const string BillPaid = "BillPaid";
}
