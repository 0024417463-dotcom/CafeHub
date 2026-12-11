using CafeHub.Application.Abstractions;
using CafeHub.Application.Services;
using CafeHub.Domain.Entities;
using CafeHub.Domain.Enums;
using CafeHub.Domain.Services;
using CafeHub.Infrastructure.Persistence;
using CafeHub.Infrastructure.Security;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace CafeHub.Tests;

public class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2026, 12, 11, 6, 0, 0, DateTimeKind.Utc);
    public void AdvanceMinutes(int m) => UtcNow = UtcNow.AddMinutes(m);
}

public class FakeCurrentUser : ICurrentUser
{
    public bool IsAuthenticated { get; set; } = true;
    public Guid UserId { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = "nv01";
    public UserRole Role { get; set; } = UserRole.Staff;

    public void ActAs(User user)
    {
        IsAuthenticated = true;
        UserId = user.Id;
        Username = user.Username;
        Role = user.Role;
    }
}

public sealed class TestScope : IDisposable
{
    private readonly SqliteConnection _conn;
    public AppDbContext Db { get; }
    public FakeClock Clock { get; } = new();
    public FakeCurrentUser CurrentUser { get; } = new();
    public IPasswordHasher Hasher { get; } = new BcryptPasswordHasher();
    public SettingsAndAuditService Audit { get; }
    public AuthService Auth { get; }
    public MenuService Menu { get; }
    public TableSessionService Tables { get; }
    public OrderService Orders { get; }
    public BillService Bills { get; }
    public ReportService Reports { get; }

    public User Admin { get; }
    public User Staff { get; }
    public CafeTable Table1 { get; }
    public CafeTable Table2 { get; }
    public Product MilkTea { get; }
    public ProductSize MilkTeaM { get; }
    public Product PackagedBeans { get; }
    public ProductSize Beans250g { get; }
    public Topping Pearl { get; }

    public TestScope()
    {
        _conn = new SqliteConnection("Data Source=:memory:");
        _conn.Open();

        var opt = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_conn).Options;
        Db = new AppDbContext(opt);
        Db.Database.EnsureCreated();

        var notifier = new NullOrderNotifier();
        var calc = new BillCalculator();
        var tokenService = new JwtTokenService(
            Microsoft.Extensions.Options.Options.Create(new JwtOptions()), Clock);

        Audit = new SettingsAndAuditService(Db, Clock, CurrentUser);
        Auth = new AuthService(Db, Hasher, tokenService, Clock, CurrentUser, Audit);
        Menu = new MenuService(Db, CurrentUser, Audit);
        Tables = new TableSessionService(Db, Clock, CurrentUser, notifier, Audit, calc);
        Orders = new OrderService(Db, Clock, CurrentUser, notifier, Audit);
        Bills = new BillService(Db, Clock, CurrentUser, notifier, Audit, calc);
        Reports = new ReportService(Db, Clock, CurrentUser, Audit);

        Admin = new User("admin", "Admin", Hasher.Hash("Admin@123"), UserRole.Admin, Clock.UtcNow);
        Staff = new User("nv01", "Nhân viên 1", Hasher.Hash("Staff@123"), UserRole.Staff, Clock.UtcNow);
        Db.Users.AddRange(Admin, Staff);

        Table1 = new CafeTable("B01", "Tầng 1");
        Table2 = new CafeTable("B02", "Tầng 1");
        Db.CafeTables.AddRange(Table1, Table2);

        var cat = new Category("Đồ uống", 1);
        Db.Categories.Add(cat);

        Pearl = new Topping("Trân châu", 5000);
        Db.Toppings.Add(Pearl);

        MilkTea = new Product(cat.Id, "Trà sữa", null, false, null);
        MilkTeaM = MilkTea.AddSize("M", 35000);
        MilkTea.SetToppings([Pearl]);

        PackagedBeans = new Product(cat.Id, "Hạt Arabica", null, true, 5);
        Beans250g = PackagedBeans.AddSize("250g", 120000);

        Db.Products.AddRange(MilkTea, PackagedBeans);
        Db.SaveChanges();

        CurrentUser.ActAs(Staff);
    }

    public void Dispose()
    {
        Db.Dispose();
        _conn.Dispose();
    }
}
