using CafeHub.Application.Abstractions;
using CafeHub.Application.Services;
using CafeHub.Domain.Services;
using CafeHub.Infrastructure.Persistence;
using CafeHub.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CafeHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddCafeHubInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        services.Configure<JwtOptions>(opt => config.GetSection(JwtOptions.SectionName).Bind(opt));

        var provider = config["Database:Provider"] ?? "Sqlite";
        var conn = config.GetConnectionString("Default") ?? "Data Source=cafehub.db";

        services.AddDbContext<AppDbContext>(opt =>
        {
            if (provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
                opt.UseNpgsql(conn);
            else
                opt.UseSqlite(conn);
        });

        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IPasswordHasher, BcryptPasswordHasher>();
        services.AddSingleton<ITokenService, JwtTokenService>();
        services.AddSingleton<IOrderNotifier, NullOrderNotifier>();
        services.AddSingleton<BillCalculator>();

        services.AddScoped<SettingsAndAuditService>();
        services.AddScoped<AuthService>();
        services.AddScoped<MenuService>();
        services.AddScoped<TableSessionService>();
        services.AddScoped<OrderService>();
        services.AddScoped<BillService>();
        services.AddScoped<ReportService>();

        return services;
    }
}
