using CafeHub.Domain.Common;
using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;
using CafeHub.Domain.Services;

namespace CafeHub.Tests;

public class DomainTests
{
    private static readonly DateTime Now = new(2026, 12, 11, 6, 0, 0, DateTimeKind.Utc);
    private static readonly Guid StaffId = Guid.NewGuid();
    private static readonly Guid AdminId = Guid.NewGuid();

    private static (Product product, ProductSize size, Topping pearl) SampleProduct()
    {
        var p = new Product(Guid.NewGuid(), "Trà sữa", null, false, null);
        var m = p.AddSize("M", 35000);
        var pearl = new Topping("Trân châu", 5000);
        p.SetToppings([pearl]);
        return (p, m, pearl);
    }

    private static Order CreateSampleOrder(Guid sessionId, int qty = 2)
    {
        var (p, m, pearl) = SampleProduct();
        var item = OrderItem.Create(p, m.Id, [pearl.Id], qty, 50, IceLevel.Less);
        return Order.Create(sessionId, Guid.NewGuid().ToString(), null, StaffId, Now, [item]);
    }

    // ── Order State Machine (spec 5.1) ──────────────────────────────────────
    [Fact]
    public void Order_ValidFlow_Preparing_Ready_Completed()
    {
        var order = CreateSampleOrder(Guid.NewGuid());
        Assert.Equal(OrderState.Preparing, order.State);

        order.MarkReady(StaffId, Now);
        Assert.Equal(OrderState.Ready, order.State);

        order.Complete(StaffId, Now);
        Assert.Equal(OrderState.Completed, order.State);
        Assert.True(order.IsFinal);
    }

    [Fact]
    public void Order_Preparing_CannotCompleteDirectly()
    {
        var order = CreateSampleOrder(Guid.NewGuid());
        var ex = Assert.Throws<BusinessRuleException>(() => order.Complete(StaffId, Now));
        Assert.Equal(ErrorCodes.InvalidStateTransition, ex.Code);
    }

    [Fact]
    public void Order_StaffCanCancelPreparing_WithReason()
    {
        var order = CreateSampleOrder(Guid.NewGuid());
        order.Cancel("Khách đổi ý", UserRole.Staff, StaffId, Now);
        Assert.Equal(OrderState.Cancelled, order.State);
        Assert.Equal("Khách đổi ý", order.CancelReason);
    }

    [Fact]
    public void Order_CancelWithoutReason_Throws()
    {
        var order = CreateSampleOrder(Guid.NewGuid());
        var ex = Assert.Throws<BusinessRuleException>(() => order.Cancel("  ", UserRole.Staff, StaffId, Now));
        Assert.Equal(ErrorCodes.ReasonRequired, ex.Code);
    }

    [Fact]
    public void Order_Ready_StaffCannotCancel_AdminCan()
    {
        var order = CreateSampleOrder(Guid.NewGuid());
        order.MarkReady(StaffId, Now);

        Assert.Throws<ForbiddenException>(() => order.Cancel("Đổ ly", UserRole.Staff, StaffId, Now));

        order.Cancel("Lỗi phía quán", UserRole.Admin, AdminId, Now);
        Assert.Equal(OrderState.Cancelled, order.State);
    }

    [Fact]
    public void Order_CompletedAndCancelled_AreFinal()
    {
        var completed = CreateSampleOrder(Guid.NewGuid());
        completed.MarkReady(StaffId, Now);
        completed.Complete(StaffId, Now);

        Assert.Throws<BusinessRuleException>(() => completed.Cancel("Thử hủy", UserRole.Admin, AdminId, Now));
        Assert.Throws<BusinessRuleException>(() => completed.MarkReady(AdminId, Now));

        var cancelled = CreateSampleOrder(Guid.NewGuid());
        cancelled.Cancel("Nhập nhầm", UserRole.Staff, StaffId, Now);
        Assert.Throws<BusinessRuleException>(() => cancelled.MarkReady(StaffId, Now));
        Assert.Throws<BusinessRuleException>(() => cancelled.Complete(StaffId, Now));
    }

    // ── OrderItem & LineTotal ───────────────────────────────────────────────
    [Fact]
    public void OrderItem_LineTotal_IncludesToppingsAndQuantity()
    {
        var (p, m, pearl) = SampleProduct();
        var item = OrderItem.Create(p, m.Id, [pearl.Id], 2, 100, IceLevel.Normal);
        Assert.Equal(40000, item.UnitPrice());
        Assert.Equal(80000, item.LineTotal());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100)]
    public void OrderItem_InvalidQuantity_Throws(int qty)
    {
        var (p, m, _) = SampleProduct();
        Assert.Throws<ValidationException>(() => OrderItem.Create(p, m.Id, [], qty, 100, IceLevel.Normal));
    }

    [Fact]
    public void OrderItem_OutOfStockProduct_Throws()
    {
        var (p, m, _) = SampleProduct();
        p.ChangeStatus(ProductStatus.OutOfStock, UserRole.Staff);
        var ex = Assert.Throws<BusinessRuleException>(() => OrderItem.Create(p, m.Id, [], 1, 100, IceLevel.Normal));
        Assert.Equal(ErrorCodes.ProductNotAvailable, ex.Code);
    }

    // ── BillCalculator & Strategy (spec mục 6) ──────────────────────────────
    [Fact]
    public void BillCalculator_MatchesSpecExample()
    {
        var table = new CafeTable("B05", "Tầng 1");
        var session = table.OpenSession(StaffId, Now);

        // Trà sữa M 35k + Trân châu 5k x 2 = 80k
        var o1 = CreateSampleOrder(session.Id, 2);
        o1.MarkReady(StaffId, Now);
        o1.Complete(StaffId, Now);
        session.AddOrder(o1, 3);

        // Cà phê sữa L 30k x 1 = 30k
        var cf = new Product(Guid.NewGuid(), "Cà phê sữa", null, false, null);
        var cfL = cf.AddSize("L", 30000);
        var o2 = Order.Create(session.Id, "k2", null, StaffId, Now,
            [OrderItem.Create(cf, cfL.Id, [], 1, 100, IceLevel.Normal)]);
        o2.MarkReady(StaffId, Now);
        o2.Complete(StaffId, Now);
        session.AddOrder(o2, 3);

        // Đơn bị hủy không được tính vào hóa đơn
        var o3 = CreateSampleOrder(session.Id, 5);
        o3.Cancel("Khách đổi ý", UserRole.Staff, StaffId, Now);
        session.AddOrder(o3, 3);

        var calc = new BillCalculator();
        var bill = calc.Calculate(session, StaffId, Now);
        Assert.Equal(110000, bill.Subtotal);
        Assert.Equal(SessionStatus.Locked, session.Status);

        var coupon = new Coupon("GIAM10", DiscountType.Percentage, 10, 20000, 50000, Now.AddDays(-1), Now.AddDays(5), 10);
        bill.ApplyCoupon(coupon, Now);
        Assert.Equal(11000, bill.DiscountAmount);
        Assert.Equal(9, coupon.RemainingUses);

        bill.ApplyAdjustment(30000, "Ly cà phê bị đổ", UserRole.Admin, AdminId);
        Assert.Equal(69000, bill.Total);
    }

    [Fact]
    public void PercentageDiscount_FloorsToVndAndRespectsMax()
    {
        var strategy = DiscountStrategyFactory.For(DiscountType.Percentage);
        var c1 = new Coupon("P15", DiscountType.Percentage, 15, null, 0, null, null, 10);
        Assert.Equal(4999, strategy.Calculate(33333, c1)); // floor(4999.95) = 4999

        var c2 = new Coupon("P50", DiscountType.Percentage, 50, 20000, 0, null, null, 10);
        Assert.Equal(20000, strategy.Calculate(100000, c2));
    }

    [Fact]
    public void Coupon_InvalidPercentageOrExpired_Throws()
    {
        Assert.Throws<ValidationException>(() => new Coupon("BAD", DiscountType.Percentage, 0, null, 0, null, null, 1));
        Assert.Throws<ValidationException>(() => new Coupon("BAD2", DiscountType.Percentage, 101, null, 0, null, null, 1));

        var expired = new Coupon("OLD", DiscountType.FixedAmount, 10000, null, 0, Now.AddDays(-5), Now.AddDays(-1), 5);
        var ex = Assert.Throws<BusinessRuleException>(() => expired.EnsureApplicable(50000, Now));
        Assert.Equal(ErrorCodes.CouponInvalid, ex.Code);
    }

    // ── TableSession rules ──────────────────────────────────────────────────
    [Fact]
    public void TableSession_TransferAndMergeRules()
    {
        var t1 = new CafeTable("B01", "T1");
        var t2 = new CafeTable("B02", "T1");
        var s1 = t1.OpenSession(StaffId, Now);

        // Không thể mở phiên cho bàn đã có khách
        Assert.Throws<BusinessRuleException>(() => t1.OpenSession(StaffId, Now));

        // Chuyển bàn sang B02 (trống)
        s1.TransferTo(t1, t2);
        Assert.Equal(TableStatus.Empty, t1.Status);
        Assert.Equal(TableStatus.Serving, t2.Status);
        Assert.Equal(t2.Id, s1.TableId);

        // Không thể gộp với chính mình
        Assert.Throws<BusinessRuleException>(() => s1.MergeInto(s1, t2, StaffId, Now));

        // Không thể đóng phiên không thanh toán khi còn đơn hợp lệ
        var o = CreateSampleOrder(s1.Id);
        s1.AddOrder(o, 3);
        Assert.Throws<BusinessRuleException>(() => s1.CloseWithoutPayment(t2, StaffId, Now));
    }
}
