extern alias Shop;

using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lab3.Tests;

/// <summary>
/// Интеграционные тесты ShopService: 402 без токена, доступ по токену, CRUD.
/// </summary>
public class ShopServiceTests : IClassFixture<ShopFactory>
{
    private readonly HttpClient _client;

    public ShopServiceTests(ShopFactory factory) => _client = factory.CreateClient();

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
    public async Task GetProducts_WithoutToken_Returns402()
    {
        var resp = await _client.GetAsync("/api/products");
        Assert.Equal(HttpStatusCode.PaymentRequired, resp.StatusCode);
    }

    [Fact]
    public async Task GetProducts_WithValidReadToken_ReturnsList()
    {
        var token = await GrantAsync("catalog.view");
        var resp = await _client.GetAsync($"/api/products?token={token}");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadAsStringAsync();
        Assert.Contains("Intel", body);
    }

    [Fact]
    public async Task CreateProduct_WithWriteToken_Works()
    {
        var write = await GrantAsync("catalog.edit");
        var read = await GrantAsync("catalog.view");

        var resp = await _client.PostAsJsonAsync($"/api/products?token={write}", new
        {
            name = "Тестовый SSD",
            category = "SSD",
            price = 12345m,
            quantity = 3
        });
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        var list = await _client.GetFromJsonAsync<List<ProductDto>>($"/api/products?token={read}");
        Assert.NotNull(list);
        Assert.Contains(list!, p => p.Name == "Тестовый SSD");
    }

    [Fact]
    public async Task CreateProduct_WithReadTokenOnly_Returns402()
    {
        var read = await GrantAsync("catalog.view");
        var resp = await _client.PostAsJsonAsync($"/api/products?token={read}", new
        {
            name = "Не должно пройти",
            category = "X",
            price = 1m,
            quantity = 1
        });
        Assert.Equal(HttpStatusCode.PaymentRequired, resp.StatusCode);
    }

    [Fact]
    public async Task DeleteProduct_WithWriteToken_Works()
    {
        var write = await GrantAsync("catalog.edit");

        var created = await _client.PostAsJsonAsync($"/api/products?token={write}", new
        {
            name = "К удалению",
            category = "Тест",
            price = 100m,
            quantity = 1
        });
        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        var dto = await created.Content.ReadFromJsonAsync<ProductDto>();
        Assert.NotNull(dto);

        var del = await _client.DeleteAsync($"/api/products/{dto!.Id}?token={write}");
        Assert.Equal(HttpStatusCode.OK, del.StatusCode);
    }
}

public record ProductDto(int Id, string Name, string Category, decimal Price, int Quantity);

public class ShopFactory : WebApplicationFactory<Shop::Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"shop-test-{Guid.NewGuid():N}.db");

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
