using CafeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CafeHub.Infrastructure.Persistence.Configurations;

public class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> b)
    {
        b.ToTable("users");
        b.HasKey(x => x.Id);
        b.Property(x => x.Username).HasMaxLength(50).IsRequired();
        b.HasIndex(x => x.Username).IsUnique();
        b.Property(x => x.FullName).HasMaxLength(100).IsRequired();
        b.Property(x => x.PasswordHash).HasMaxLength(200).IsRequired();
        b.Property(x => x.Role).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Version).IsConcurrencyToken();
    }
}

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> b)
    {
        b.ToTable("categories");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Version).IsConcurrencyToken();
    }
}

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> b)
    {
        b.ToTable("products", t =>
            t.HasCheckConstraint("ck_products_stock_non_negative", "stock_quantity IS NULL OR stock_quantity >= 0"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Description).HasMaxLength(500);
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.StockQuantity).HasColumnName("stock_quantity");
        b.Property(x => x.Version).IsConcurrencyToken();

        b.HasOne(x => x.Category).WithMany(c => c.Products)
            .HasForeignKey(x => x.CategoryId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Sizes).WithOne()
            .HasForeignKey(s => s.ProductId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.AvailableToppings).WithMany(t => t.Products)
            .UsingEntity("product_toppings");
    }
}

public class ProductSizeConfiguration : IEntityTypeConfiguration<ProductSize>
{
    public void Configure(EntityTypeBuilder<ProductSize> b)
    {
        b.ToTable("product_sizes", t => t.HasCheckConstraint("ck_product_sizes_price_pos", "price > 0"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(20).IsRequired();
        b.Property(x => x.Price).HasColumnName("price");
        b.Property(x => x.Version).IsConcurrencyToken();
    }
}

public class ToppingConfiguration : IEntityTypeConfiguration<Topping>
{
    public void Configure(EntityTypeBuilder<Topping> b)
    {
        b.ToTable("toppings");
        b.HasKey(x => x.Id);
        b.Property(x => x.Name).HasMaxLength(100).IsRequired();
        b.Property(x => x.Version).IsConcurrencyToken();
    }
}

public class CafeTableConfiguration : IEntityTypeConfiguration<CafeTable>
{
    public void Configure(EntityTypeBuilder<CafeTable> b)
    {
        b.ToTable("cafe_tables");
        b.HasKey(x => x.Id);
        b.Property(x => x.Number).HasMaxLength(20).IsRequired();
        b.HasIndex(x => x.Number).IsUnique();
        b.Property(x => x.Area).HasMaxLength(50).IsRequired();
        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Version).IsConcurrencyToken();
    }
}

public class TableSessionConfiguration : IEntityTypeConfiguration<TableSession>
{
    public void Configure(EntityTypeBuilder<TableSession> b)
    {
        b.ToTable("table_sessions");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Ignore(x => x.ValidOrders);
        b.Ignore(x => x.HasRunningOrders);
        b.Ignore(x => x.PreparingCount);
        b.Property(x => x.TableId).HasColumnName("table_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Version).IsConcurrencyToken();

        // BR-20: mỗi bàn tối đa 1 phiên đang mở (Open hoặc Locked).
        b.HasIndex(x => x.TableId)
            .IsUnique()
            .HasFilter("status IN ('Open', 'Locked')");

        b.HasOne(x => x.Table).WithMany()
            .HasForeignKey(x => x.TableId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Orders).WithOne()
            .HasForeignKey(o => o.TableSessionId).OnDelete(DeleteBehavior.Restrict);

        b.HasMany(x => x.Bills).WithOne()
            .HasForeignKey(bill => bill.TableSessionId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> b)
    {
        b.ToTable("orders");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Ignore(x => x.Total);
        b.Ignore(x => x.IsFinal);
        b.Property(x => x.State).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.IdempotencyKey).HasMaxLength(64).IsRequired();
        b.Property(x => x.Note).HasMaxLength(200);
        b.Property(x => x.CancelReason).HasMaxLength(200);
        b.Property(x => x.Version).IsConcurrencyToken();

        // BR-26: chặn trùng đơn theo (TableSessionId, IdempotencyKey).
        b.HasIndex(x => new { x.TableSessionId, x.IdempotencyKey }).IsUnique();
        b.HasIndex(x => new { x.TableSessionId, x.State });

        b.HasMany(x => x.Items).WithOne()
            .HasForeignKey(i => i.OrderId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> b)
    {
        b.ToTable("order_items", t =>
        {
            t.HasCheckConstraint("ck_order_items_qty", "quantity >= 1 AND quantity <= 99");
            t.HasCheckConstraint("ck_order_items_price", "price_snapshot > 0");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.ProductNameSnapshot).HasMaxLength(100).IsRequired();
        b.Property(x => x.SizeNameSnapshot).HasMaxLength(20).IsRequired();
        b.Property(x => x.PriceSnapshot).HasColumnName("price_snapshot");
        b.Property(x => x.Quantity).HasColumnName("quantity");
        b.Property(x => x.IceLevel).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Version).IsConcurrencyToken();

        b.HasMany(x => x.Toppings).WithOne()
            .HasForeignKey(t => t.OrderItemId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class OrderItemToppingConfiguration : IEntityTypeConfiguration<OrderItemTopping>
{
    public void Configure(EntityTypeBuilder<OrderItemTopping> b)
    {
        b.ToTable("order_item_toppings");
        b.HasKey(x => new { x.OrderItemId, x.ToppingId });
        b.Property(x => x.ToppingNameSnapshot).HasMaxLength(100).IsRequired();
    }
}

public class BillConfiguration : IEntityTypeConfiguration<Bill>
{
    public void Configure(EntityTypeBuilder<Bill> b)
    {
        b.ToTable("bills", t =>
        {
            t.HasCheckConstraint("ck_bills_total_non_neg", "total >= 0");
            t.HasCheckConstraint("ck_bills_disc_adj", "discount_amount + adjustment_amount <= subtotal");
        });
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TableSessionId).HasColumnName("table_session_id");
        b.Property(x => x.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Subtotal).HasColumnName("subtotal");
        b.Property(x => x.DiscountAmount).HasColumnName("discount_amount");
        b.Property(x => x.AdjustmentAmount).HasColumnName("adjustment_amount");
        b.Property(x => x.Total).HasColumnName("total");
        b.Property(x => x.AdjustmentReason).HasMaxLength(200);
        b.Property(x => x.Version).IsConcurrencyToken();

        // BR-43: mỗi phiên tối đa 1 hóa đơn Pending hoặc Paid.
        b.HasIndex(x => x.TableSessionId)
            .IsUnique()
            .HasFilter("status IN ('Pending', 'Paid')");

        b.HasOne(x => x.Coupon).WithMany()
            .HasForeignKey(x => x.CouponId).OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Payment).WithOne()
            .HasForeignKey<Payment>(p => p.BillId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> b)
    {
        b.ToTable("payments");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.HasIndex(x => x.BillId).IsUnique();
        b.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Version).IsConcurrencyToken();
    }
}

public class CouponConfiguration : IEntityTypeConfiguration<Coupon>
{
    public void Configure(EntityTypeBuilder<Coupon> b)
    {
        b.ToTable("coupons", t =>
            t.HasCheckConstraint("ck_coupons_uses", "remaining_uses >= 0 AND remaining_uses <= total_uses"));
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Ignore(x => x.IsUsed);
        b.Property(x => x.Code).HasMaxLength(30).IsRequired();
        b.HasIndex(x => x.Code).IsUnique();
        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.TotalUses).HasColumnName("total_uses");
        b.Property(x => x.RemainingUses).HasColumnName("remaining_uses");
        b.Property(x => x.Version).IsConcurrencyToken();
    }
}

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> b)
    {
        b.ToTable("audit_logs");
        b.HasKey(x => x.Id);
        b.Property(x => x.Action).HasMaxLength(60).IsRequired();
        b.Property(x => x.EntityName).HasMaxLength(60).IsRequired();
        b.Property(x => x.Username).HasMaxLength(50);
        b.Property(x => x.Reason).HasMaxLength(200);
        b.HasIndex(x => x.CreatedAt);
    }
}

public class SystemSettingConfiguration : IEntityTypeConfiguration<SystemSetting>
{
    public void Configure(EntityTypeBuilder<SystemSetting> b)
    {
        b.ToTable("system_settings");
        b.HasKey(x => x.Key);
        b.Property(x => x.Key).HasMaxLength(80);
        b.Property(x => x.Value).HasMaxLength(200).IsRequired();
    }
}

public class RefreshTokenConfiguration : IEntityTypeConfiguration<RefreshToken>
{
    public void Configure(EntityTypeBuilder<RefreshToken> b)
    {
        b.ToTable("refresh_tokens");
        b.HasKey(x => x.Id);
        b.Property(x => x.Id).ValueGeneratedNever();
        b.Property(x => x.TokenHash).HasMaxLength(128).IsRequired();
        b.HasIndex(x => x.TokenHash).IsUnique();
        b.HasIndex(x => new { x.UserId, x.RevokedAt });
        b.Property(x => x.ReplacedByTokenHash).HasMaxLength(128);
        b.Property(x => x.Version).IsConcurrencyToken();

        b.HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
