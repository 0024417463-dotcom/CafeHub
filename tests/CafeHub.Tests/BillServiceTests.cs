using CafeHub.Application.Dtos;
using CafeHub.Domain.Common;
using CafeHub.Domain.Enums;

namespace CafeHub.Tests;

public class BillServiceTests
{
    [Fact]
    public async Task FullCheckoutFlow_Coupon_Adjustment_Pay_AndReport()
    {
        using var t = new TestScope();
        t.CurrentUser.ActAs(t.Admin);
        await t.Bills.CreateCouponAsync(new CouponRequest(
            "GIAM10", DiscountType.Percentage, 10, 20000, 50000,
            t.Clock.UtcNow.AddDays(-1), t.Clock.UtcNow.AddDays(10), 2));

        t.CurrentUser.ActAs(t.Staff);
        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);
        var (o1, _) = await t.Orders.CreateOrderAsync(opened.SessionId, "k1",
            new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 2, [t.Pearl.Id])]));
        var (o2, _) = await t.Orders.CreateOrderAsync(opened.SessionId, "k2",
            new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 1, null)]));

        // T15: Còn đơn chưa hoàn tất → không được thu tiền
        var runEx = await Assert.ThrowsAsync<BusinessRuleException>(() => t.Bills.StartCheckoutAsync(opened.SessionId));
        Assert.Equal(ErrorCodes.OrdersStillRunning, runEx.Code);

        await t.Orders.MarkReadyAsync(o1.Id, null);
        await t.Orders.CompleteAsync(o1.Id, null);
        await t.Orders.CancelAsync(o2.Id, new CancelOrderRequest("Khách hủy", null));

        // Bắt đầu thu tiền → 80.000 ₫
        var bill = await t.Bills.StartCheckoutAsync(opened.SessionId);
        Assert.Equal(80000, bill.Subtotal);

        // Áp mã GIAM10 → giảm 8.000 ₫
        bill = await t.Bills.ApplyCouponAsync(bill.Id, new ApplyCouponRequest("giam10"));
        Assert.Equal(8000, bill.DiscountAmount);
        Assert.Equal(72000, bill.Total);

        // T11: Staff không được giảm trừ
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            t.Bills.ApplyAdjustmentAsync(bill.Id, new AdjustmentRequest(5000, "Món lỗi")));

        // Admin giảm trừ 12.000 ₫ → còn 60.000 ₫
        t.CurrentUser.ActAs(t.Admin);
        bill = await t.Bills.ApplyAdjustmentAsync(bill.Id, new AdjustmentRequest(12000, "Đồ uống pha nhạt"));
        Assert.Equal(60000, bill.Total);

        // T18: Giảm trừ vượt phần còn lại → 409
        var adjEx = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            t.Bills.ApplyAdjustmentAsync(bill.Id, new AdjustmentRequest(75000, "Quá mức")));
        Assert.Equal(ErrorCodes.AdjustmentExceedsSubtotal, adjEx.Code);

        // Thu tiền mặt 100k → thối 40k, bàn về Empty
        t.CurrentUser.ActAs(t.Staff);
        var payRes = await t.Bills.PayAsync(bill.Id, new PayRequest(PaymentMethod.Cash, 100000, bill.Version));
        Assert.Equal(40000, payRes.Change);
        Assert.Equal(BillStatus.Paid, payRes.Bill.Status);

        // T07: Thu lần 2 → 409
        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            t.Bills.PayAsync(bill.Id, new PayRequest(PaymentMethod.Cash, 100000, null)));

        var tables = await t.Tables.GetTablesAsync();
        Assert.Equal(TableStatus.Empty, tables.First(x => x.Id == t.Table1.Id).Status);

        // Báo cáo doanh thu & tỷ lệ hủy
        t.CurrentUser.ActAs(t.Admin);
        var rev = await t.Reports.GetRevenueAsync(null, null);
        Assert.Equal(60000, rev.TotalRevenue);
        Assert.Equal(1, rev.BillCount);

        var cancelRpt = await t.Reports.GetCancellationsAsync(null, null);
        Assert.Equal(2, cancelRpt.TotalOrders);
        Assert.Equal(1, cancelRpt.CancelledOrders);
        Assert.Equal(50.0, cancelRpt.CancellationRate);
    }

    [Fact]
    public async Task T17_CancelCheckout_RestoresCouponAndUnlocksSession()
    {
        using var t = new TestScope();
        t.CurrentUser.ActAs(t.Admin);
        var cpn = await t.Bills.CreateCouponAsync(new CouponRequest(
            "ONCE", DiscountType.FixedAmount, 10000, null, 0, null, null, 1));

        t.CurrentUser.ActAs(t.Staff);
        var opened = await t.Tables.OpenSessionAsync(t.Table1.Id);
        var (o, _) = await t.Orders.CreateOrderAsync(opened.SessionId, "k1",
            new CreateOrderRequest(null, [new CreateOrderItemRequest(t.MilkTea.Id, t.MilkTeaM.Id, 1, null)]));
        await t.Orders.MarkReadyAsync(o.Id, null);
        await t.Orders.CompleteAsync(o.Id, null);

        var bill = await t.Bills.StartCheckoutAsync(opened.SessionId);
        await t.Bills.ApplyCouponAsync(bill.Id, new ApplyCouponRequest("ONCE"));
        Assert.Equal(0, t.Db.Coupons.First(c => c.Id == cpn.Id).RemainingUses);

        await t.Bills.CancelCheckoutAsync(bill.Id);
        Assert.Equal(1, t.Db.Coupons.First(c => c.Id == cpn.Id).RemainingUses);

        var session = await t.Tables.GetSessionAsync(opened.SessionId);
        Assert.Equal(SessionStatus.Open, session.Status);
    }

    [Fact]
    public async Task T13_T14_AuthLockout_And_AdminProtection()
    {
        using var t = new TestScope();

        // Sai mật khẩu 5 lần → khóa tạm 15 phút (423)
        for (var i = 0; i < 4; i++)
            await Assert.ThrowsAsync<InvalidCredentialsException>(() =>
                t.Auth.LoginAsync(new LoginRequest("nv01", "wrongpass")));

        await Assert.ThrowsAsync<AccountLockedException>(() =>
            t.Auth.LoginAsync(new LoginRequest("nv01", "wrongpass")));

        // Đúng mật khẩu khi đang bị khóa vẫn bị 423
        await Assert.ThrowsAsync<AccountLockedException>(() =>
            t.Auth.LoginAsync(new LoginRequest("nv01", "Staff@123")));

        // Sau 16 phút → đăng nhập thành công
        t.Clock.AdvanceMinutes(16);
        var login = await t.Auth.LoginAsync(new LoginRequest("nv01", "Staff@123"));
        Assert.Equal("nv01", login.User.Username);

        // T14: Admin không tự khóa chính mình
        t.CurrentUser.ActAs(t.Admin);
        var selfEx = await Assert.ThrowsAsync<BusinessRuleException>(() => t.Auth.DisableUserAsync(t.Admin.Id));
        Assert.Equal(ErrorCodes.CannotModifySelf, selfEx.Code);
    }
}
