using CafeHub.Domain.Enums;

namespace CafeHub.Application.Dtos;

public record TableRequest(string Number, string Area);

public record SessionSummaryDto(
    Guid Id,
    SessionStatus Status,
    DateTime OpenedAt,
    int OrderCount,
    int RunningOrderCount,
    long Subtotal,
    bool IsOverdue);

public record TableDto(
    Guid Id,
    string Number,
    string Area,
    TableStatus Status,
    SessionSummaryDto? Session,
    Guid Version);

public record SessionDto(
    Guid Id,
    Guid TableId,
    string TableNumber,
    string Area,
    SessionStatus Status,
    DateTime OpenedAt,
    DateTime? ClosedAt,
    string OpenedBy,
    Guid? MergedIntoSessionId,
    IReadOnlyList<OrderDto> Orders,
    long Subtotal,
    Guid? PendingBillId,
    Guid? PaidBillId,
    bool IsOverdue,
    Guid Version);

public record OpenSessionDto(
    Guid Id,
    Guid TableId,
    string TableNumber,
    string Area,
    SessionStatus Status,
    DateTime OpenedAt,
    bool IsOverdue);

public record TransferRequest(Guid TargetTableId);

public record MergeRequest(Guid TargetSessionId);

public record OpenSessionResponse(Guid SessionId);
