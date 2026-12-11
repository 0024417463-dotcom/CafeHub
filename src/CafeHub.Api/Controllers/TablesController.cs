using CafeHub.Application.Dtos;
using CafeHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeHub.Api.Controllers;

[ApiController]
[Authorize]
public class TablesController : ControllerBase
{
    private readonly TableSessionService _tables;

    public TablesController(TableSessionService tables) => _tables = tables;

    [HttpGet("api/tables")]
    public Task<IReadOnlyList<TableDto>> GetTables(CancellationToken ct) => _tables.GetTablesAsync(ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/tables")]
    public async Task<ActionResult<TableDto>> CreateTable([FromBody] TableRequest req, CancellationToken ct)
    {
        var dto = await _tables.CreateTableAsync(req, ct);
        return Created($"/api/tables/{dto.Id}", dto);
    }

    [Authorize(Roles = "Admin")]
    [HttpPut("api/tables/{id:guid}")]
    public Task<TableDto> UpdateTable(Guid id, [FromBody] TableRequest req, CancellationToken ct) =>
        _tables.UpdateTableAsync(id, req, ct);

    [Authorize(Roles = "Admin")]
    [HttpPost("api/tables/{id:guid}/lock")]
    public async Task<IActionResult> LockTable(Guid id, CancellationToken ct)
    {
        await _tables.LockTableAsync(id, ct);
        return NoContent();
    }

    [Authorize(Roles = "Admin")]
    [HttpPost("api/tables/{id:guid}/unlock")]
    public async Task<IActionResult> UnlockTable(Guid id, CancellationToken ct)
    {
        await _tables.UnlockTableAsync(id, ct);
        return NoContent();
    }

    [HttpPost("api/tables/{id:guid}/sessions")]
    public async Task<ActionResult<OpenSessionResponse>> OpenSession(Guid id, CancellationToken ct)
    {
        var res = await _tables.OpenSessionAsync(id, ct);
        return Created($"/api/sessions/{res.SessionId}", res);
    }

    [HttpGet("api/sessions/open")]
    public Task<IReadOnlyList<OpenSessionDto>> GetOpenSessions(CancellationToken ct) =>
        _tables.GetOpenSessionsAsync(ct);

    [HttpGet("api/sessions/{id:guid}")]
    public Task<SessionDto> GetSession(Guid id, CancellationToken ct) => _tables.GetSessionAsync(id, ct);

    [HttpPost("api/sessions/{id:guid}/transfer")]
    public async Task<IActionResult> Transfer(Guid id, [FromBody] TransferRequest req, CancellationToken ct)
    {
        await _tables.TransferAsync(id, req, ct);
        return NoContent();
    }

    [HttpPost("api/sessions/{id:guid}/merge")]
    public async Task<IActionResult> Merge(Guid id, [FromBody] MergeRequest req, CancellationToken ct)
    {
        await _tables.MergeAsync(id, req, ct);
        return NoContent();
    }

    [HttpPost("api/sessions/{id:guid}/close")]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        await _tables.CloseWithoutPaymentAsync(id, ct);
        return NoContent();
    }
}
