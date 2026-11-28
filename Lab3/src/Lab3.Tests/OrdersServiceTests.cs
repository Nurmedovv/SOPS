extern alias Orders;

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lab3.Tests;

/// <summary>
/// Интеграционные тесты OrdersService (второй прикладной сервис).
/// </summary>
public class OrdersServiceTests : IClassFixture<OrdersFactory>
{
    private readonly HttpClient _client;

    public OrdersServiceTests(OrdersFactory factory) => _client = factory.CreateClient();

    private async Task<string> GrantAsync(string method)
    {
        var token = Guid.NewGuid().ToString("N");
        var resp = await _client.PostAsJsonAsync("/api/payments/confirm", new
        {
            token,
            organization = "Тестовая фирма",
            methodName = method,
            paidFrom = DateTime.UtcNow.AddMinutes(-5),
            paidTo = DateTime.UtcNow.AddHours(1)
        });
        Assert.True(resp.IsSuccessStatusCode, await resp.Content.ReadAsStringAsync());
        return token;
    }

    [Fact]
    public async Task GetOrders_WithoutToken_Returns402()
    {
        var resp = await _client.GetAsync("/api/orders");
        Assert.Equal(HttpStatusCode.PaymentRequired, resp.StatusCode);
    }

    [Fact]
    public async Task GetOrders_WithReadToken_ReturnsSeedData()
    {
        var token = await GrantAsync("orders.view");
        var resp = await _client.GetAsync($"/api/orders?token={token}");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("Иванов", body);
    }

    [Fact]
    public async Task CreateOrder_WithWriteToken_Works()
    {
        var write = await GrantAsync("orders.edit");
        var read = await GrantAsync("orders.view");

        var resp = await _client.PostAsJsonAsync($"/api/orders?token={write}", new
        {
            customer = "Тестовый клиент",
            product = "Тестовый заказ",
            quantity = 2,
            status = "Новый"
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var list = await _client.GetFromJsonAsync<List<OrderDto>>($"/api/orders?token={read}");
        Assert.NotNull(list);
        Assert.Contains(list!, o => o.Customer == "Тестовый клиент");
    }

    [Fact]
    public async Task UpdateOrder_WithWriteToken_Persists()
    {
        var write = await GrantAsync("orders.edit");
        var read = await GrantAsync("orders.view");

        var created = await _client.PostAsJsonAsync($"/api/orders?token={write}", new
        {
            customer = "До изменения",
            product = "X",
            quantity = 1,
            status = "Новый"
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var dto = await created.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(dto);

        var upd = await _client.PutAsJsonAsync($"/api/orders/{dto!.Id}?token={write}", new
        {
            customer = "После изменения",
            product = "Y",
            quantity = 5,
            status = "Оплачен"
        });
        Assert.Equal(HttpStatusCode.OK, upd.StatusCode);

        var list = await _client.GetFromJsonAsync<List<OrderDto>>($"/api/orders?token={read}");
        var updated = Assert.Single(list!, o => o.Id == dto.Id);
        Assert.Equal("После изменения", updated.Customer);
        Assert.Equal("Оплачен", updated.Status);
    }

    [Fact]
    public async Task DeleteOrder_WithWriteToken_Works()
    {
        var write = await GrantAsync("orders.edit");
        var created = await _client.PostAsJsonAsync($"/api/orders?token={write}", new
        {
            customer = "Удалить",
            product = "Z",
            quantity = 1,
            status = "Новый"
        });
        var dto = await created.Content.ReadFromJsonAsync<OrderDto>();
        Assert.NotNull(dto);

        var del = await _client.DeleteAsync($"/api/orders/{dto!.Id}?token={write}");
        Assert.Equal(HttpStatusCode.OK, del.StatusCode);
    }
}

public record OrderDto(int Id, string Customer, string Product, int Quantity, string Status);

public class OrdersFactory : WebApplicationFactory<Orders::Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"orders-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseEnvironment("Development");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_dbPath); } catch { /* ignore */ }
    }
}
