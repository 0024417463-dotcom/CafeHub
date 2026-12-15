using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CafeHub.Application.Dtos;
using CafeHub.Domain.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace CafeHub.Tests;

public sealed class CafeHubApiFactory : WebApplicationFactory<Program>, IDisposable
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"cafehub_test_{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("Database:Provider", "Sqlite");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseSetting("Jwt:Issuer", "CafeHub");
        builder.UseSetting("Jwt:Audience", "CafeHub.Client");
        builder.UseSetting("Jwt:Secret", "CafeHub_Integration_Test_Secret_Key_32Chars!!");
        builder.UseSetting("Seed:AdminPassword", "Admin@123");
        builder.UseSetting("Seed:StaffPassword", "Staff@123");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (File.Exists(_dbPath))
        {
            try { File.Delete(_dbPath); } catch { /* ignore temp cleanup */ }
        }
    }
}

public class ApiIntegrationTests : IClassFixture<CafeHubApiFactory>
{
    private readonly HttpClient _client;
    private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public ApiIntegrationTests(CafeHubApiFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsOk()
    {
        var res = await _client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutToken_Returns401()
    {
        var res = await _client.GetAsync("/api/menu");
        Assert.Equal(HttpStatusCode.Unauthorized, res.StatusCode);
    }

    [Fact]
    public async Task AuthLogin_Refresh_AndRoleAuthorization_WorksEndToEnd()
    {
        // 1. Login as Staff
        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nv01", "Staff@123"));
        Assert.Equal(HttpStatusCode.OK, loginRes.StatusCode);
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponse>(JsonOpts);
        Assert.NotNull(login);
        Assert.False(string.IsNullOrWhiteSpace(login!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(login.RefreshToken));

        // 2. Staff truy cập endpoint chỉ dành cho Admin → 403 Forbidden
        using var staffReq = new HttpRequestMessage(HttpMethod.Get, "/api/users");
        staffReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", login.AccessToken);
        var forbiddenRes = await _client.SendAsync(staffReq);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenRes.StatusCode);

        // 3. Refresh token rotation
        var refreshRes = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest(login.RefreshToken));
        Assert.Equal(HttpStatusCode.OK, refreshRes.StatusCode);
        var refreshed = await refreshRes.Content.ReadFromJsonAsync<LoginResponse>(JsonOpts);
        Assert.NotNull(refreshed);
        Assert.NotEqual(login.RefreshToken, refreshed!.RefreshToken);

        // 4. Tái sử dụng refresh token cũ → 401 + ProblemDetails
        var reuseRes = await _client.PostAsJsonAsync("/api/auth/refresh", new RefreshTokenRequest(login.RefreshToken));
        Assert.Equal(HttpStatusCode.Unauthorized, reuseRes.StatusCode);
        Assert.Equal("application/problem+json", reuseRes.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task FullOrderAndCheckoutFlow_ViaHttpApi_Succeeds()
    {
        var loginRes = await _client.PostAsJsonAsync("/api/auth/login", new LoginRequest("nv01", "Staff@123"));
        var login = await loginRes.Content.ReadFromJsonAsync<LoginResponse>(JsonOpts);
        Assert.NotNull(login);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);

        // Lấy danh sách bàn & thực đơn (đi qua LoggingMenuServiceDecorator)
        var tables = await _client.GetFromJsonAsync<List<TableDto>>("/api/tables", JsonOpts);
        var menu = await _client.GetFromJsonAsync<List<MenuCategoryDto>>("/api/menu", JsonOpts);
        Assert.NotNull(tables);
        Assert.NotNull(menu);

        var freeTable = tables!.First(t => t.Status == TableStatus.Empty);
        var product = menu!.SelectMany(c => c.Products).First();
        var size = product.Sizes.First();

        // Mở phiên bàn
        var openRes = await _client.PostAsync($"/api/tables/{freeTable.Id}/sessions", null);
        Assert.Equal(HttpStatusCode.Created, openRes.StatusCode);
        var opened = await openRes.Content.ReadFromJsonAsync<OpenSessionResponse>(JsonOpts);
        Assert.NotNull(opened);

        // Tạo đơn có Idempotency-Key
        using var orderReq = new HttpRequestMessage(HttpMethod.Post, $"/api/sessions/{opened!.SessionId}/orders")
        {
            Content = JsonContent.Create(new CreateOrderRequest("Ít đá",
                [new CreateOrderItemRequest(product.Id, size.Id, 2, null, 50, IceLevel.Less)]))
        };
        orderReq.Headers.Add("Idempotency-Key", Guid.NewGuid().ToString());
        var orderRes = await _client.SendAsync(orderReq);
        Assert.Equal(HttpStatusCode.Created, orderRes.StatusCode);
        var order = await orderRes.Content.ReadFromJsonAsync<OrderDto>(JsonOpts);
        Assert.NotNull(order);

        // Chuyển trạng thái Preparing -> Ready -> Completed
        var readyRes = await _client.PostAsJsonAsync($"/api/orders/{order!.Id}/ready", new OrderActionRequest(order.Version));
        Assert.Equal(HttpStatusCode.OK, readyRes.StatusCode);
        var readyOrder = await readyRes.Content.ReadFromJsonAsync<OrderDto>(JsonOpts);

        var completeRes = await _client.PostAsJsonAsync($"/api/orders/{order.Id}/complete", new OrderActionRequest(readyOrder!.Version));
        Assert.Equal(HttpStatusCode.OK, completeRes.StatusCode);

        // Bắt đầu thu tiền & thanh toán
        var billRes = await _client.PostAsync($"/api/sessions/{opened.SessionId}/bill", null);
        Assert.Equal(HttpStatusCode.Created, billRes.StatusCode);
        var bill = await billRes.Content.ReadFromJsonAsync<BillDto>(JsonOpts);
        Assert.NotNull(bill);

        var payRes = await _client.PostAsJsonAsync($"/api/bills/{bill!.Id}/pay",
            new PayRequest(PaymentMethod.Cash, bill.Total + 10000, bill.Version));
        Assert.Equal(HttpStatusCode.OK, payRes.StatusCode);
        var paid = await payRes.Content.ReadFromJsonAsync<PayResponse>(JsonOpts);
        Assert.NotNull(paid);
        Assert.Equal(BillStatus.Paid, paid!.Bill.Status);
        Assert.Equal(10000, paid.Change);
    }
}
