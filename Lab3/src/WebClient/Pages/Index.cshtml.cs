using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Json;
using System.Text.Json;

namespace WebClient.Pages;

public class IndexModel : PageModel
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly TokenState _tokens;

    public IndexModel(IHttpClientFactory httpFactory, TokenState tokens, IConfiguration config)
    {
        _httpFactory = httpFactory;
        _tokens = tokens;
        RegistryUrl = config["ServiceUrls:Registry"] ?? "http://localhost:5101";
        PaymentUrl = config["ServiceUrls:Payment"] ?? "http://localhost:5102";
        ShopUrl = config["ServiceUrls:Shop"] ?? "http://localhost:5103";
        ExternalUrl = config["ServiceUrls:External"] ?? "http://localhost:5105";
    }

    public string RegistryUrl { get; }
    public string PaymentUrl { get; }
    public string ShopUrl { get; }
    public string ExternalUrl { get; }

    public List<ServiceVm> Services { get; set; } = new();
    public List<string> AllMethods { get; set; } = new();
    public List<ProductVm>? Products { get; set; }
    public Dictionary<string, string> Tokens { get; set; } = new();

    [BindProperty] public PayFormVm PayForm { get; set; } = new();
    [BindProperty] public string DeliveryCity { get; set; } = "Москва";
    [BindProperty] public decimal DeliveryWeight { get; set; } = 1.5m;

    public string? Message { get; set; }
    public string? Error { get; set; }
    public string? ShopError { get; set; }
    public string? DeliveryResult { get; set; }

    public async Task OnGetAsync()
    {
        await LoadRegistryAsync();
        SyncTokens();
    }

    public async Task OnPostRefreshAsync()
    {
        await LoadRegistryAsync();
        SyncTokens();
    }

    public async Task OnPostPayAsync()
    {
        await LoadRegistryAsync();
        SyncTokens();

        if (string.IsNullOrWhiteSpace(PayForm.Organization))
        {
            Error = "Укажите организацию.";
            return;
        }

        try
        {
            using var http = _httpFactory.CreateClient();
            var resp = await http.PostAsJsonAsync($"{PaymentUrl}/api/payments", new
            {
                organization = PayForm.Organization,
                serviceName = PayForm.ServiceName,
                methodName = PayForm.MethodName,
                paidFrom = DateTime.Parse(PayForm.PaidFrom).ToUniversalTime(),
                paidTo = DateTime.Parse(PayForm.PaidTo).ToUniversalTime()
            });

            if (resp.IsSuccessStatusCode)
            {
                var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
                var token = json.GetProperty("token").GetString()!;
                _tokens.Set(PayForm.MethodName, token);
                SyncTokens();
                Message = $"Оплата прошла. Токен для «{PayForm.MethodName}» сохранён.";
            }
            else
            {
                Error = $"Ошибка оплаты: {await resp.Content.ReadAsStringAsync()}";
            }
        }
        catch (Exception ex)
        {
            Error = $"Сервис оплаты недоступен: {ex.Message}";
        }
    }

    public async Task OnPostLoadProductsAsync()
    {
        await LoadRegistryAsync();
        SyncTokens();

        var token = _tokens.Get("catalog.view");
        if (token is null)
        {
            ShopError = "Сначала оплатите метод catalog.view.";
            return;
        }

        try
        {
            using var http = _httpFactory.CreateClient();
            var items = await http.GetFromJsonAsync<List<ProductVm>>($"{ShopUrl}/api/products?token={token}");
            Products = items ?? new();
            Message = $"Загружено {Products.Count} товаров из удалённой БД.";
        }
        catch (Exception ex)
        {
            ShopError = $"Магазин недоступен: {ex.Message}";
        }
    }

    public async Task OnPostCreateAsync(string name, string category, decimal price, int quantity)
    {
        await LoadRegistryAsync();
        SyncTokens();
        var token = _tokens.Get("catalog.edit");
        if (token is null)
        {
            ShopError = "Сначала оплатите метод catalog.edit.";
            return;
        }

        using var http = _httpFactory.CreateClient();
        var resp = await http.PostAsJsonAsync($"{ShopUrl}/api/products?token={token}",
            new { name, category, price, quantity });
        Message = resp.IsSuccessStatusCode ? "Товар добавлен." : $"Ошибка: {await resp.Content.ReadAsStringAsync()}";
        await ReloadProductsInternalAsync();
    }

    public async Task OnPostUpdateAsync(int id, string name, string category, decimal price, int quantity)
    {
        await LoadRegistryAsync();
        SyncTokens();
        var token = _tokens.Get("catalog.edit");
        if (token is null)
        {
            ShopError = "Сначала оплатите метод catalog.edit.";
            return;
        }

        using var http = _httpFactory.CreateClient();
        var resp = await http.PutAsJsonAsync($"{ShopUrl}/api/products/{id}?token={token}",
            new { name, category, price, quantity });
        Message = resp.IsSuccessStatusCode ? "Изменения сохранены в БД." : $"Ошибка: {await resp.Content.ReadAsStringAsync()}";
        await ReloadProductsInternalAsync();
    }

    public async Task OnPostDeleteAsync(int id)
    {
        await LoadRegistryAsync();
        SyncTokens();
        var token = _tokens.Get("catalog.edit");
        if (token is null)
        {
            ShopError = "Сначала оплатите метод catalog.edit.";
            return;
        }

        using var http = _httpFactory.CreateClient();
        var resp = await http.DeleteAsync($"{ShopUrl}/api/products/{id}?token={token}");
        Message = resp.IsSuccessStatusCode ? "Строка удалена из БД." : $"Ошибка: {await resp.Content.ReadAsStringAsync()}";
        await ReloadProductsInternalAsync();
    }

    public async Task OnPostDeliveryAsync()
    {
        await LoadRegistryAsync();
        SyncTokens();
        try
        {
            using var http = _httpFactory.CreateClient();
            http.DefaultRequestHeaders.Add("X-Api-Key", "demo-shop-key");
            var resp = await http.GetAsync($"{ExternalUrl}/api/delivery/estimate?city={Uri.EscapeDataString(DeliveryCity)}&weightKg={DeliveryWeight}");
            if (resp.IsSuccessStatusCode)
            {
                var json = await resp.Content.ReadFromJsonAsync<JsonElement>();
                var cost = json.GetProperty("costRub").GetDecimal();
                var org = json.GetProperty("organization").GetString();
                DeliveryResult = $"Доставка в «{DeliveryCity}» ({DeliveryWeight} кг): {cost} ₽. Оплачено организацией: {org}.";
            }
            else
            {
                DeliveryResult = $"API доставки отклонил запрос: {await resp.Content.ReadAsStringAsync()}";
            }
        }
        catch (Exception ex)
        {
            DeliveryResult = $"Сторонний API недоступен: {ex.Message}";
        }
    }

    private async Task ReloadProductsInternalAsync()
    {
        var token = _tokens.Get("catalog.view");
        if (token is null) return;
        using var http = _httpFactory.CreateClient();
        try
        {
            Products = await http.GetFromJsonAsync<List<ProductVm>>($"{ShopUrl}/api/products?token={token}") ?? new();
        }
        catch { /* ошибка уже показана через Message */ }
    }

    private async Task LoadRegistryAsync()
    {
        try
        {
            using var http = _httpFactory.CreateClient();
            var services = await http.GetFromJsonAsync<List<ServiceVm>>($"{RegistryUrl}/api/services");
            Services = services ?? new();
            AllMethods = Services.SelectMany(s => s.Methods).Select(m => m.Name).Distinct().ToList();
        }
        catch
        {
            Error = "Реестр недоступен. Запустите ServiceRegistry (порт 5101).";
        }
    }

    private void SyncTokens()
    {
        Tokens = new();
        foreach (var m in new[] { "catalog.view", "catalog.edit" })
        {
            var t = _tokens.Get(m);
            if (t is not null) Tokens[m] = t;
        }
    }
}

public class ServiceVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public List<MethodVm> Methods { get; set; } = new();
}

public class MethodVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
}

public class ProductVm
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

public class PayFormVm
{
    public string Organization { get; set; } = "ООО «Компьютерный мир»";
    public string ServiceName { get; set; } = "ShopService";
    public string MethodName { get; set; } = "catalog.view";
    public string PaidFrom { get; set; } = DateTime.Now.ToString("yyyy-MM-ddTHH:mm");
    public string PaidTo { get; set; } = DateTime.Now.AddDays(1).ToString("yyyy-MM-ddTHH:mm");
}
