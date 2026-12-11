using System.Diagnostics;
using System.Text.Json;
using CafeHub.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Api.Middleware;

/// <summary>Bắt mọi ngoại lệ, trả RFC 7807 Problem Details + traceId; không lộ stack trace ở Production (NFR-10).</summary>
public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _env;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception ex)
    {
        var (status, title, code, detail) = ex switch
        {
            ValidationException ve => (400, "Dữ liệu không hợp lệ", ve.Code, ve.Message),
            InvalidCredentialsException ice => (401, "Đăng nhập thất bại", ErrorCodes.InvalidCredentials, ice.Message),
            ForbiddenException fe => (403, "Không đủ quyền", fe.Code, fe.Message),
            NotFoundException nfe => (404, "Không tìm thấy", "NOT_FOUND", nfe.Message),
            BusinessRuleException bre => (409, "Vi phạm quy tắc nghiệp vụ", bre.Code, bre.Message),
            DbUpdateConcurrencyException => (409, "Xung đột dữ liệu", ErrorCodes.ConcurrencyConflict,
                "Dữ liệu đã được người khác cập nhật. Vui lòng tải lại và thử lại."),
            DbUpdateException => (409, "Xung đột dữ liệu", ErrorCodes.ConcurrencyConflict,
                "Không thể lưu do trùng lặp hoặc ràng buộc dữ liệu."),
            AccountLockedException ale => (423, "Tài khoản đang bị khóa tạm", ErrorCodes.AccountLocked, ale.Message),
            _ => (500, "Lỗi hệ thống", "INTERNAL_ERROR",
                _env.IsDevelopment() ? ex.Message : "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.")
        };

        if (status >= 500)
            _logger.LogError(ex, "Unhandled exception (TraceId: {TraceId})", Activity.Current?.Id ?? context.TraceIdentifier);
        else
            _logger.LogWarning("Request failed {Status} {Code}: {Detail}", status, code, detail);

        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json; charset=utf-8";

        var body = new
        {
            type = $"https://cafehub/errors/{code.ToLowerInvariant().Replace('_', '-')}",
            title,
            status,
            code,
            detail,
            traceId = Activity.Current?.Id ?? context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(body));
    }
}
