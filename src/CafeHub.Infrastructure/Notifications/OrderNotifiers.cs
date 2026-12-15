using CafeHub.Application.Abstractions;
using Microsoft.Extensions.Logging;

namespace CafeHub.Infrastructure.Notifications;

/// <summary>
/// Observer cụ thể: ghi nhận sự kiện đơn hàng / trạng thái bàn vào structured log.
/// </summary>
public sealed class LoggingOrderNotifier : IOrderNotifier
{
    private readonly ILogger<LoggingOrderNotifier> _logger;

    public LoggingOrderNotifier(ILogger<LoggingOrderNotifier> logger) => _logger = logger;

    public Task OrderChangedAsync(Guid orderId, Guid sessionId, string eventName, CancellationToken ct = default)
    {
        _logger.LogInformation("DomainEvent {EventName}: OrderId={OrderId}, SessionId={SessionId}",
            eventName, orderId, sessionId);
        return Task.CompletedTask;
    }

    public Task TableChangedAsync(Guid? tableId, CancellationToken ct = default)
    {
        _logger.LogInformation("DomainEvent {EventName}: TableId={TableId}",
            NotifierEvents.TableStatusChanged, tableId);
        return Task.CompletedTask;
    }
}

/// <summary>
/// Mẫu Observer (Subject/Publisher): phân phát sự kiện tới nhiều observer đăng ký qua DI (log, SignalR, webhook...).
/// </summary>
public sealed class CompositeOrderNotifier : IOrderNotifier
{
    private readonly IReadOnlyList<IOrderNotifier> _observers;

    public CompositeOrderNotifier(IEnumerable<IOrderNotifier> observers)
    {
        _observers = observers.ToList();
    }

    public async Task OrderChangedAsync(Guid orderId, Guid sessionId, string eventName, CancellationToken ct = default)
    {
        foreach (var observer in _observers)
            await observer.OrderChangedAsync(orderId, sessionId, eventName, ct);
    }

    public async Task TableChangedAsync(Guid? tableId, CancellationToken ct = default)
    {
        foreach (var observer in _observers)
            await observer.TableChangedAsync(tableId, ct);
    }
}
