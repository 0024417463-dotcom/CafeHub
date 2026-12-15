using CafeHub.Application.Abstractions;
using CafeHub.Application.Services;
using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Infrastructure.Persistence;

/// <summary>Khởi tạo CSDL và dữ liệu mẫu khi chạy lần đầu (FR-AUTH-05).</summary>
public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher hasher, IClock clock,
        string adminPassword, string staffPassword)
    {
        var isPostgres = db.Database.ProviderName?.Contains("Npgsql", StringComparison.OrdinalIgnoreCase) == true;
        if (isPostgres && db.Database.GetMigrations().Any())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        var now = clock.UtcNow;

        // Cấu hình mặc định
        foreach (var (key, meta) in SettingsAndAuditService.Defaults)
        {
            if (!await db.SystemSettings.AnyAsync(s => s.Key == key))
                db.SystemSettings.Add(new SystemSetting(key, meta.Default, now));
        }

        // Tài khoản mặc định
        if (!await db.Users.AnyAsync())
        {
            db.Users.AddRange(
                new User("admin", "Quản trị viên", hasher.Hash(adminPassword), UserRole.Admin, now),
                new User("nv01", "Nguyễn Văn An", hasher.Hash(staffPassword), UserRole.Staff, now)
            );
        }

        // Bàn mẫu
        if (!await db.CafeTables.AnyAsync())
        {
            db.CafeTables.AddRange(
                new CafeTable("B01", "Tầng 1"),
                new CafeTable("B02", "Tầng 1"),
                new CafeTable("B03", "Tầng 1"),
                new CafeTable("B04", "Tầng 1"),
                new CafeTable("B05", "Sân vườn"),
                new CafeTable("B06", "Sân vườn"),
                new CafeTable("T2-01", "Tầng 2"),
                new CafeTable("T2-02", "Tầng 2")
            );
        }

        // Thực đơn mẫu
        if (!await db.Categories.AnyAsync())
        {
            var catCoffee = new Category("Cà phê", 1);
            var catTea = new Category("Trà & Trà sữa", 2);
            var catPackaged = new Category("Cà phê đóng gói", 3);
            db.Categories.AddRange(catCoffee, catTea, catPackaged);

            var tPearl = new Topping("Trân châu đen", 5000);
            var tCheese = new Topping("Kem phô mai", 10000);
            var tJelly = new Topping("Thạch cà phê", 7000);
            db.Toppings.AddRange(tPearl, tCheese, tJelly);

            var cfSua = new Product(catCoffee.Id, "Cà phê sữa đá", "Pha phin đậm vị, sữa đặc", false, null);
            cfSua.AddSize("M", 29000);
            cfSua.AddSize("L", 35000);
            cfSua.SetToppings([tJelly, tCheese]);

            var cfDen = new Product(catCoffee.Id, "Cà phê đen đá", "Cà phê rang mộc nguyên chất", false, null);
            cfDen.AddSize("M", 25000);
            cfDen.AddSize("L", 30000);
            cfDen.SetToppings([tJelly]);

            var bacXiu = new Product(catCoffee.Id, "Bạc xỉu", "Nhiều sữa, thơm nhẹ vị cà phê", false, null);
            bacXiu.AddSize("M", 32000);
            bacXiu.AddSize("L", 38000);
            bacXiu.SetToppings([tJelly, tCheese]);

            var traSua = new Product(catTea.Id, "Trà sữa truyền thống", "Hồng trà ủ đậm kết hợp sữa béo", false, null);
            traSua.AddSize("M", 35000);
            traSua.AddSize("L", 42000);
            traSua.SetToppings([tPearl, tCheese, tJelly]);

            var traDao = new Product(catTea.Id, "Trà đào cam sả", "Thanh mát, có lát đào giòn", false, null);
            traDao.AddSize("M", 39000);
            traDao.AddSize("L", 45000);
            traDao.SetToppings([tPearl]);

            var hatCf = new Product(catPackaged.Id, "Cà phê hạt Arabica 250g", "Rang vừa, đóng túi van 1 chiều", true, 15);
            hatCf.AddSize("250g", 120000);

            db.Products.AddRange(cfSua, cfDen, bacXiu, traSua, traDao, hatCf);
        }

        // Mã giảm giá mẫu
        if (!await db.Coupons.AnyAsync())
        {
            db.Coupons.AddRange(
                new Coupon("GIAM10", DiscountType.Percentage, 10, 20000, 50000, now.AddDays(-1), now.AddMonths(3), 100),
                new Coupon("GIAM15K", DiscountType.FixedAmount, 15000, null, 80000, now.AddDays(-1), now.AddMonths(3), 50)
            );
        }

        await db.SaveChangesAsync();
    }
}
