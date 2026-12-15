using CafeHub.Application.Abstractions;
using CafeHub.Application.Services;
using CafeHub.Domain.Services;
using CafeHub.Infrastructure.Decorators;
using CafeHub.Infrastructure.Notifications;
using CafeHub.Infrastructure.Persistence;
using CafeHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace CafeHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCafeHubInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtOptions>(opt => config.GetSection(JwtOptions.SectionName).Bind(opt));

        var provider = config["Database:Provider"] ?? "Postgres";
        var conn = config.GetConnectionString("Default")
                   ?? "Host=localhost;Port=5432;Database=cafehub;Username=cafehub;Password=cafehub_dev_password";

        services.AddDbContext<AppDbContext>(opt =>
        {
            if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
                opt.UseSqlite(conn);
            else
                opt.UseNpgsql(conn);
        });

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, Argon2PasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<LoggingOrderNotifier>();
        services.AddSingleton<IOrderNotifier>(sp =>
            new CompositeOrderNotifier([sp.GetRequiredService<LoggingOrderNotifier>()]));
        services.AddSingleton<BillCalculator>();

        services.AddScoped<SettingsAndAuditService>();
        services.AddScoped<AuthService>();
        services.AddScoped<MenuService>();
        services.AddScoped<IMenuService>(sp =>
            new LoggingMenuServiceDecorator(
                sp.GetRequiredService<MenuService>(),
                sp.GetRequiredService<ILogger<LoggingMenuServiceDecorator>>()));
        services.AddScoped<TableSessionService>();
        services.AddScoped<OrderService>();
        services.AddScoped<BillService>();
        services.AddScoped<ReportService>();

        return services;
    }
}
