using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Net.Http.Json;

namespace OrdersClient.Pages;

public class IndexModel : PageModel
{
    private readonly IHttpClientFactory _httpFactory;
    private readonly Dictionary<string, string> _tokens = new();

    public IndexModel(IHttpClientFactory httpFactory, IConfiguration config)
    {
        _httpFactory = httpFactory;
        RegistryUrl = config["ServiceUrls:Registry"] ?? "http://localhost:5101";
        PaymentUrl = config["ServiceUrls:Payment"] ?? "http://localhost:5102";
        OrdersUrl = config["ServiceUrls:Orders"] ?? "http://localhost:5106";
    }

    public string RegistryUrl { get; }
    public string PaymentUrl { get; }
    public string OrdersUrl { get; }

    public List<ServiceVm> Services { get; set; } = new();
    public List<OrderVm>? Orders { get; set; }
    public Dictionary<string, string> Tokens => _tokens;

    [BindProperty] public string Organization { get; set; } = "ИП Иванов (клиент №2)";
    [BindProperty] public string ServiceName { get; set; } = "OrdersService";
    [BindProperty] public string MethodName { get; set; } = "orders.view";
    [BindProperty] public string PaidFrom { get; set; } = DateTime.Now.ToString("yyyy-MM-ddTHH:mm");
    [BindProperty] public string PaidTo { get; set; } = DateTime.Now.AddDays(1).ToString("yyyy-MM-ddTHH:mm");

    public string? Message { get; set; }
    public string? Error { get; set; }
    public string? ShopError { get; set; }

    public async Task OnGetAsync() => await LoadRegistryAsync();

    public async Task OnPostRefreshAsync() => await LoadRegistryAsync();

    public async Task OnPostPayAsync()
    {
        await LoadRegistryAsync();
        try
        {
            using var http = _httpFactory.CreateClient();
            var resp = await http.PostAsJsonAsync($"{PaymentUrl}/api/payments", new
            {
                organization = Organization,
                serviceName = ServiceName,
                methodName = MethodName,
                paidFrom = DateTime.Parse(PaidFrom).ToUniversalTime(),
                paidTo = DateTime.Parse(PaidTo).ToUniversalTime()
            });

            if (resp.IsSuccessStatusCode)
            {
                using var doc = System.Text.Json.JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
                var token = doc.RootElement.GetProperty("token").GetString()!;
                _tokens[MethodName] = token;
                Message = $"Оплачено «{MethodName}». Токен сохранён в сессии OrdersClient.";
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

    public async Task OnPostLoadAsync()
    {
        await LoadRegistryAsync();
        if (!_tokens.TryGetValue("orders.view", out var token))
        {
            ShopError = "Сначала оплатите orders.view.";
            return;
        }

        using var http = _httpFactory.CreateClient();
        try
        {
            Orders = await http.GetFromJsonAsync<List<OrderVm>>($"{OrdersUrl}/api/orders?token={token}") ?? new();
            Message = $"Загружено {Orders.Count} заказов.";
        }
        catch (Exception ex)
        {
            ShopError = $"OrdersService недоступен: {ex.Message}";
        }
    }

    public async Task OnPostCreateAsync(string customer, string product, int quantity, string status)
    {
        await LoadRegistryAsync();
        if (!_tokens.TryGetValue("orders.edit", out var token))
        {
            ShopError = "Сначала оплатите orders.edit.";
            return;
        }

        using var http = _httpFactory.CreateClient();
        var resp = await http.PostAsJsonAsync($"{OrdersUrl}/api/orders?token={token}",
            new { customer, product, quantity, status });
        Message = resp.IsSuccessStatusCode ? "Заказ добавлен." : await resp.Content.ReadAsStringAsync();
        await ReloadAsync();
    }

    public async Task OnPostUpdateAsync(int id, string customer, string product, int quantity, string status)
    {
        await LoadRegistryAsync();
        if (!_tokens.TryGetValue("orders.edit", out var token))
        {
            ShopError = "Сначала оплатите orders.edit.";
            return;
        }

        using var http = _httpFactory.CreateClient();
        var resp = await http.PutAsJsonAsync($"{OrdersUrl}/api/orders/{id}?token={token}",
            new { customer, product, quantity, status });
        Message = resp.IsSuccessStatusCode ? "Заказ обновлён." : await resp.Content.ReadAsStringAsync();
        await ReloadAsync();
    }

    public async Task OnPostDeleteAsync(int id)
    {
        await LoadRegistryAsync();
        if (!_tokens.TryGetValue("orders.edit", out var token))
        {
            ShopError = "Сначала оплатите orders.edit.";
            return;
        }

        using var http = _httpFactory.CreateClient();
        var resp = await http.DeleteAsync($"{OrdersUrl}/api/orders/{id}?token={token}");
        Message = resp.IsSuccessStatusCode ? "Заказ удалён." : await resp.Content.ReadAsStringAsync();
        await ReloadAsync();
    }

    private async Task ReloadAsync()
    {
        if (!_tokens.TryGetValue("orders.view", out var token)) return;
        using var http = _httpFactory.CreateClient();
        try
        {
            Orders = await http.GetFromJsonAsync<List<OrderVm>>($"{OrdersUrl}/api/orders?token={token}") ?? new();
        }
        catch { /* Message уже содержит ошибку */ }
    }

    private async Task LoadRegistryAsync()
    {
        try
        {
            using var http = _httpFactory.CreateClient();
            Services = await http.GetFromJsonAsync<List<ServiceVm>>($"{RegistryUrl}/api/services") ?? new();
        }
        catch
        {
            Error = "Реестр недоступен (порт 5101).";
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

public class OrderVm
{
    public int Id { get; set; }
    public string Customer { get; set; } = "";
    public string Product { get; set; } = "";
    public int Quantity { get; set; }
    public string Status { get; set; } = "";
}
