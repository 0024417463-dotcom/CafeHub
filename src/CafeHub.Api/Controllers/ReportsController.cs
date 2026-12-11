using CafeHub.Application.Dtos;
using CafeHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeHub.Api.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
public class ReportsController : ControllerBase
{
    private readonly ReportService _reports;
    private readonly SettingsAndAuditService _settingsAudit;

    public ReportsController(ReportService reports, SettingsAndAuditService settingsAudit)
    {
        _reports = reports;
        _settingsAudit = settingsAudit;
    }

    [HttpGet("api/reports/revenue")]
    public Task<RevenueReportDto> Revenue([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct) =>
        _reports.GetRevenueAsync(from, to, ct);

    [HttpGet("api/reports/top-products")]
    public Task<IReadOnlyList<TopProductDto>> TopProducts([FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] int top = 10, CancellationToken ct = default) =>
        _reports.GetTopProductsAsync(from, to, top, ct);

    [HttpGet("api/reports/cancellations")]
    public Task<CancellationReportDto> Cancellations([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, CancellationToken ct) =>
        _reports.GetCancellationsAsync(from, to, ct);

    [HttpGet("api/reports/low-stock")]
    public Task<IReadOnlyList<LowStockDto>> LowStock(CancellationToken ct) =>
        _reports.GetLowStockAsync(ct);

    [HttpGet("api/settings")]
    public Task<IReadOnlyList<SettingDto>> Settings(CancellationToken ct) =>
        _settingsAudit.GetAllSettingsAsync(ct);

    [HttpPut("api/settings/{key}")]
    public Task<SettingDto> UpdateSetting(string key, [FromBody] UpdateSettingRequest req, CancellationToken ct) =>
        _settingsAudit.UpdateSettingAsync(key, req.Value, ct);

    [HttpGet("api/audit-logs")]
    public Task<PagedResult<AuditLogDto>> AuditLogs([FromQuery] Guid? userId, [FromQuery] string? entity,
        [FromQuery] string? action, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        _settingsAudit.GetAuditLogsAsync(userId, entity, action, from, to, page, pageSize, ct);
}
