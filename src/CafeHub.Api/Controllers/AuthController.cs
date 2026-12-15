using CafeHub.Application.Dtos;
using CafeHub.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CafeHub.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly AuthService _auth;

    public AuthController(AuthService auth) => _auth = auth;

    [AllowAnonymous]
    [HttpPost("login")]
    public Task<LoginResponse> Login([FromBody] LoginRequest req, CancellationToken ct) =>
        _auth.LoginAsync(req, ct);

    [AllowAnonymous]
    [HttpPost("refresh")]
    public Task<LoginResponse> Refresh([FromBody] RefreshTokenRequest req, CancellationToken ct) =>
        _auth.RefreshTokenAsync(req, ct);

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout([FromBody] LogoutRequest? req, CancellationToken ct)
    {
        await _auth.LogoutAsync(req, ct);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public Task<UserDto> Me(CancellationToken ct) => _auth.GetMeAsync(ct);

    [Authorize]
    [HttpPost("change-password")]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest req, CancellationToken ct)
    {
        await _auth.ChangePasswordAsync(req, ct);
        return NoContent();
    }
}

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]
public class UsersController : ControllerBase
{
    private readonly AuthService _auth;

    public UsersController(AuthService auth) => _auth = auth;

    [HttpGet]
    public Task<IReadOnlyList<UserDto>> List(CancellationToken ct) => _auth.GetUsersAsync(ct);

    [HttpPost]
    public async Task<ActionResult<UserDto>> Create([FromBody] CreateUserRequest req, CancellationToken ct)
    {
        var user = await _auth.CreateUserAsync(req, ct);
        return Created($"/api/users/{user.Id}", user);
    }

    [HttpPut("{id:guid}")]
    public Task<UserDto> Update(Guid id, [FromBody] UpdateUserRequest req, CancellationToken ct) =>
        _auth.UpdateUserAsync(id, req, ct);

    [HttpPost("{id:guid}/disable")]
    public async Task<IActionResult> Disable(Guid id, CancellationToken ct)
    {
        await _auth.DisableUserAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/enable")]
    public async Task<IActionResult> Enable(Guid id, CancellationToken ct)
    {
        await _auth.EnableUserAsync(id, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid id, [FromBody] ResetPasswordRequest req, CancellationToken ct)
    {
        await _auth.ResetPasswordAsync(id, req, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await _auth.DeleteUserAsync(id, ct);
        return NoContent();
    }
}
