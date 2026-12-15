using CafeHub.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Application.Abstractions;

/// <summary>
/// Unit of Work / Repository (spec 11.2). Nghiệp vụ chỉ biết interface này, không biết CSDL cụ thể.
/// Mỗi lần SaveChangesAsync là một transaction: tạo đơn + trừ kho, thanh toán + đóng phiên... luôn đi cùng nhau (NFR-04).
/// </summary>
public interface IAppDbContext
{
    DbSet<User> Users { get; }
    DbSet<Category> Categories { get; }
    DbSet<Product> Products { get; }
    DbSet<ProductSize> ProductSizes { get; }
    DbSet<Topping> Toppings { get; }
    DbSet<CafeTable> CafeTables { get; }
    DbSet<TableSession> TableSessions { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<Bill> Bills { get; }
    DbSet<Payment> Payments { get; }
    DbSet<Coupon> Coupons { get; }
    DbSet<AuditLog> AuditLogs { get; }
    DbSet<SystemSetting> SystemSettings { get; }
    DbSet<RefreshToken> RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>Bỏ theo dõi mọi thực thể (dùng sau khi lưu thất bại để đọc lại dữ liệu mới).</summary>
    void ClearTracking();
}
