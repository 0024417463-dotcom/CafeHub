using CafeHub.Application.Dtos;
using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Tests;

public class OrderServiceTests
{
    [Fact]
    public async Task T03_IdempotencyKey_PreventsDuplicateOrders()
    {
        using var t = new TestScope();
        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);
        var key = Guid.NewGuid().ToString();
        var req = new CreateOrderRequest("Ít ngọt", [
            new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 2, [t.Pearl.Id], 50, IceLevel.Less)
        ]);

        var (first, dup1) = await t.Orders.CreateOrderAsync(opened.SessionId, key, req);
        var (second, dup2) = await t.Orders.CreateOrderAsync(opened.SessionId, key, req);

        Assert.False(dup1);
        Assert.True(dup2);
        Assert.Equal(first.Id, second.Id);
        Assert.Equal(80000, first.Total);
        Assert.Single(t.Db.Orders);
    }

    [Fact]
    public async Task T10_StockDeductedOnOrder_AndRestoredOnCancel_NeverNegative()
    {
        using var t = new TestScope();
        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);

        // Đặt vượt tồn kho (hiện có 5, đặt 6) → từ chối
        var overReq = new CreateOrderRequest(null, [
            new CreateOrderItemRequest(t.PackagedBeans.Id, t.Beans250g.Id, 6, null)
        ]);
        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            t.Orders.CreateOrderAsync(opened.SessionId, "k-over", overReq));
        Assert.Equal(ErrorCodes.InsufficientStock, ex.Code);
        Assert.Equal(5, (await t.Menu.GetProductAsync(t.PackagedBeans.Id)).StockQuantity);

        // Đặt 3 → còn 2
        var okReq = new CreateOrderRequest(null, [
            new CreateOrderItemRequest(t.PackagedBeans.Id, t.Beans250g.Id, 3, null)
        ]);
        var (order, _) = await t.Orders.CreateOrderAsync(opened.SessionId, "k-ok", okReq);
        Assert.Equal(2, (await t.Menu.GetProductAsync(t.PackagedBeans.Id)).StockQuantity);

        // Hủy đơn → cộng lại thành 5
        await t.Orders.CancelAsync(order.Id, new CancelOrderRequest("Khách đổi ý", order.Version));
        Assert.Equal(5, (await t.Menu.GetProductAsync(t.PackagedBeans.Id)).StockQuantity);
    }

    [Fact]
    public async Task D1_MaxPreparingOrdersPerSession_Enforced()
    {
        using var t = new TestScope();
        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);
        var req = new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 1, null)]);

        for (var i = 0; i < 3; i++)
            await t.Orders.CreateOrderAsync(opened.SessionId, $"k-{i}", req);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            t.Orders.CreateOrderAsync(opened.SessionId, "k-4", req));
        Assert.Equal(ErrorCodes.TooManyPreparingOrders, ex.Code);
    }

    [Fact]
    public async Task T08_ConcurrencyConflict_WhenStaleVersionPassed()
    {
        using var t = new TestScope();
        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);
        var (order, _) = await t.Orders.CreateOrderAsync(opened.SessionId, "k1",
            new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 1, null)]));

        var oldVersion = order.Version;
        await t.Orders.MarkReadyAsync(order.Id, new OrderActionRequest(oldVersion));

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            t.Orders.CancelAsync(order.Id, new CancelOrderRequest("Thử hủy sau", oldVersion)));
        Assert.Equal(ErrorCodes.ConcurrencyConflict, ex.Code);
    }

    [Fact]
    public async Task T20_SnapshotPreserved_WhenProductPriceChanges()
    {
        using var t = new TestScope();
        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);
        var (order, _) = await t.Orders.CreateOrderAsync(opened.SessionId, "k1",
            new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 2, null)]));
        Assert.Equal(70000, order.Total);

        // Admin tăng giá Trà sữa size M từ 35k lên 50k
        t.CurrentUser.ActAs(t.Admin);
        await t.Menu.UpdateProductAsync(t.MilkTea.Id, new ProductRequest(
            t.MilkTea.CategoryId, "Trà sữa VIP", null, false, null,
            [new ProductSizeRequest(t.MilkTeaM.Id, "M", 50000, true)], [t.Pearl.Id]));

        // Đơn cũ vẫn giữ nguyên 70k và tên cũ
        var reloaded = await t.Orders.GetOrderAsync(order.Id);
        Assert.Equal(70000, reloaded.Total);
        Assert.Equal("Trà sữa", reloaded.Items[0].ProductName);
    }

    [Fact]
    public async Task T05_CannotOrder_WhenSessionLockedForCheckout()
    {
        using var t = new TestScope();
        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);
        var (order, _) = await t.Orders.CreateOrderAsync(opened.SessionId, "k1",
            new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 1, null)]));
        await t.Orders.MarkReadyAsync(order.Id, null);
        await t.Orders.CompleteAsync(order.Id, null);

        await t.Bills.StartCheckoutAsync(opened.SessionId);

        var ex = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            t.Orders.CreateOrderAsync(opened.SessionId, "k2",
                new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 1, null)])));
        Assert.Equal(ErrorCodes.SessionLocked, ex.Code);
    }
}
