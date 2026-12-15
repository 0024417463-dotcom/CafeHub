using CafeHub.Application.Abstractions;
using CafeHub.Application.Dtos;
using CafeHub.Application.Services;
using CafeHub.Domain.Common;
using CafeHub.Infrastructure.Decorators;
using CafeHub.Infrastructure.Notifications;
using CafeHub.Infrastructure.Security;
using Microsoft.Extensions.Logging;
using Moq;

namespace CafeHub.Tests;

public class AuthAndPatternTests
{
    // ── Value Object: Money ─────────────────────────────────────────────────
    [Fact]
    public void Money_ValueEqualityAndArithmetic_Works()
    {
        var a = Money.From(35000);
        var b = new Money(35000);
        var topping = Money.From(5000);

        Assert.Equal(a, b);
        Assert.Equal(Money.From(40000), a + topping);
        Assert.Equal(Money.From(80000), (a + topping) * 2);
        Assert.Equal(Money.Zero, Money.From(10000) - Money.From(25000));
        Assert.Throws<ValidationException>(() => Money.From(-1));
    }

    // ── Argon2id Password Hasher ────────────────────────────────────────────
    [Fact]
    public void Argon2PasswordHasher_HashesAndVerifies_AndSupportsBcryptFallback()
    {
        var argon2 = new Argon2PasswordHasher();
        var hash = argon2.Hash("Admin@123");

        Assert.StartsWith("$argon2id$", hash);
        Assert.True(argon2.Verify("Admin@123", hash));
        Assert.False(argon2.Verify("WrongPass", hash));

        // Tương thích ngược với BCrypt
        var bcryptHash = new BcryptPasswordHasher().Hash("Staff@123");
        Assert.True(argon2.Verify("Staff@123", bcryptHash));
        Assert.False(argon2.Verify("WrongPass", bcryptHash));
    }

    // ── JWT Refresh Token Rotation & Revocation ─────────────────────────────
    [Fact]
    public async Task RefreshToken_RotatesAndDetectsReuse()
    {
        using var t = new TestScope();

        var login = await t.Auth.LoginAsync(new LoginRequest("nv01", "Staff@123"));
        Assert.False(string.IsNullOrWhiteSpace(login.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(login.RefreshToken));

        // Xoay vòng refresh token hợp lệ → nhận cặp token mới
        var refreshed = await t.Auth.RefreshTokenAsync(new RefreshTokenRequest(login.RefreshToken));
        Assert.NotEqual(login.RefreshToken, refreshed.RefreshToken);

        // Tái sử dụng token cũ đã bị revoke → từ chối và thu hồi luôn token mới
        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            t.Auth.RefreshTokenAsync(new RefreshTokenRequest(login.RefreshToken)));

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            t.Auth.RefreshTokenAsync(new RefreshTokenRequest(refreshed.RefreshToken)));
    }

    [Fact]
    public async Task Logout_RevokesRefreshToken()
    {
        using var t = new TestScope();

        var login = await t.Auth.LoginAsync(new LoginRequest("nv01", "Staff@123"));
        t.CurrentUser.ActAs(t.Staff);

        await t.Auth.LogoutAsync(new LogoutRequest(login.RefreshToken));

        await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
            t.Auth.RefreshTokenAsync(new RefreshTokenRequest(login.RefreshToken)));
    }

    // ── Moq: Observer Pattern (IOrderNotifier & CompositeOrderNotifier) ─────
    [Fact]
    public async Task OrderService_NotifiesObserver_WhenOrderCreatedAndReady()
    {
        using var t = new TestScope();
        var mockNotifier = new Mock<IOrderNotifier>();
        var orderService = new OrderService(t.Db, t.Clock, t.CurrentUser, mockNotifier.Object, t.Audit);

        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);
        var (order, _) = await orderService.CreateOrderAsync(opened.SessionId, "moq-key-1",
            new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 1, null)]));

        await orderService.MarkReadyAsync(order.Id, null);

        mockNotifier.Verify(
            n => n.OrderChangedAsync(order.Id, opened.SessionId, NotifierEvents.OrderCreated, It.IsAny<CancellationToken>()),
            Times.Once);
        mockNotifier.Verify(
            n => n.OrderChangedAsync(order.Id, opened.SessionId, NotifierEvents.OrderStateChanged, It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CompositeOrderNotifier_BroadcastsToAllObservers()
    {
        var obs1 = new Mock<IOrderNotifier>();
        var obs2 = new Mock<IOrderNotifier>();
        var composite = new CompositeOrderNotifier([obs1.Object, obs2.Object]);

        var orderId = Guid.NewGuid();
        var sessionId = Guid.NewGuid();
        await composite.OrderChangedAsync(orderId, sessionId, NotifierEvents.OrderCreated);

        obs1.Verify(o => o.OrderChangedAsync(orderId, sessionId, NotifierEvents.OrderCreated, default), Times.Once);
        obs2.Verify(o => o.OrderChangedAsync(orderId, sessionId, NotifierEvents.OrderCreated, default), Times.Once);
    }

    // ── Moq: Decorator Pattern (LoggingMenuServiceDecorator) ────────────────
    [Fact]
    public async Task LoggingMenuServiceDecorator_DelegatesToInnerService()
    {
        var inner = new Mock<IMenuService>();
        var logger = new Mock<ILogger<LoggingMenuServiceDecorator>>();
        var expected = new List<CategoryDto> { new(Guid.NewGuid(), "Cà phê", 1, true, 3) };
        inner.Setup(m => m.GetCategoriesAsync(It.IsAny<CancellationToken>())).ReturnsAsync(expected);

        var decorator = new LoggingMenuServiceDecorator(inner.Object, logger.Object);
        var result = await decorator.GetCategoriesAsync();

        Assert.Single(result);
        Assert.Equal("Cà phê", result[0].Name);
        inner.Verify(m => m.GetCategoriesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }
}
