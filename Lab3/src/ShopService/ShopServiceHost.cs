using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<ShopDb>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=shop.db"));
builder.Services.AddHttpClient();
builder.Services.AddSingleton<AccessStore>();
builder.Services.AddOpenApi();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ShopDb>();
    db.Database.EnsureCreated();
    if (!db.Products.Any())
    {
        db.Products.AddRange(
            new Product { Name = "Intel Core i5-14600K", Category = "Процессоры", Price = 32000, Quantity = 12 },
            new Product { Name = "NVIDIA GeForce RTX 4060", Category = "Видеокарты", Price = 41000, Quantity = 7 },
            new Product { Name = "Kingston Fury 32GB DDR5", Category = "Оперативная память", Price = 14500, Quantity = 25 },
            new Product { Name = "Samsung 980 Pro 1TB", Category = "SSD", Price = 11200, Quantity = 18 },
            new Product { Name = "Corsair RM750e", Category = "Блоки питания", Price = 9800, Quantity = 9 });
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

var selfName = builder.Configuration["ServiceName"] ?? "ShopService";
var selfAddress = builder.Configuration["ServiceAddress"] ?? "http://localhost:5103";
var registryUrl = builder.Configuration["RegistryUrl"] ?? "http://localhost:5101";

// --- Служебные (скрытые) методы ---

// Приём токена от сервиса оплаты
app.MapPost("/api/payments/confirm", (AccessStore store, ConfirmRequest req) =>
{
    store.Grant(req.Token, req.Organization, req.MethodName, req.PaidFrom, req.PaidTo);
    return Results.Ok(new { status = "granted", req.Token, req.MethodName });
});

// --- Платные методы ---

// Метод 1: catalog.view — просмотр товаров
app.MapGet("/api/products", async (ShopDb db, AccessStore store, string? token) =>
{
    var access = store.Check(token, "catalog.view");
    if (!access.Allowed) return Results.Json(new { error = access.Error }, statusCode: access.StatusCode);
    var items = await db.Products.AsNoTracking().OrderBy(p => p.Id).ToListAsync();
    return Results.Ok(items);
});

// Метод 2: catalog.edit — добавление
app.MapPost("/api/products", async (ShopDb db, AccessStore store, ProductDto dto, string? token) =>
{
    var access = store.Check(token, "catalog.edit");
    if (!access.Allowed) return Results.Json(new { error = access.Error }, statusCode: access.StatusCode);
    if (string.IsNullOrWhiteSpace(dto.Name))
        return Results.BadRequest("Name обязателен");

    var product = new Product
    {
        Name = dto.Name,
        Category = dto.Category ?? "",
        Price = dto.Price,
        Quantity = dto.Quantity
    };
    db.Products.Add(product);
    await db.SaveChangesAsync();
    return Results.Ok(product);
});

// Метод 2: catalog.edit — редактирование
app.MapPut("/api/products/{id:int}", async (ShopDb db, AccessStore store, int id, ProductDto dto, string? token) =>
{
    var access = store.Check(token, "catalog.edit");
    if (!access.Allowed) return Results.Json(new { error = access.Error }, statusCode: access.StatusCode);
    var product = await db.Products.FindAsync(id);
    if (product is null) return Results.NotFound();

    product.Name = dto.Name;
    product.Category = dto.Category ?? product.Category;
    product.Price = dto.Price;
    product.Quantity = dto.Quantity;
    await db.SaveChangesAsync();
    return Results.Ok(product);
});

// Метод 2: catalog.edit — удаление
app.MapDelete("/api/products/{id:int}", async (ShopDb db, AccessStore store, int id, string? token) =>
{
    var access = store.Check(token, "catalog.edit");
    if (!access.Allowed) return Results.Json(new { error = access.Error }, statusCode: access.StatusCode);
    var product = await db.Products.FindAsync(id);
    if (product is null) return Results.NotFound();
    db.Products.Remove(product);
    await db.SaveChangesAsync();
    return Results.Ok(new { deleted = id });
});

// --- Регистрация в реестре при старте (с повторами, т.к. в Docker реестр может подняться позже) ---
app.Lifetime.ApplicationStarted.Register(async () =>
{
    var payload = new
    {
        Name = selfName,
        Address = selfAddress,
        Methods = new object[]
        {
            new
            {
                Name = "catalog.view",
                Description = "Просмотр каталога товаров",
                Arguments = new object[] { new { Name = "token", Type = "string" } }
            },
            new
            {
                Name = "catalog.edit",
                Description = "Изменение каталога: добавить, изменить, удалить товар",
                Arguments = new object[] { new { Name = "token", Type = "string" } }
            }
        }
    };

    for (var attempt = 1; attempt <= 30; attempt++)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            var resp = await http.PostAsJsonAsync($"{registryUrl}/api/services/register", payload);
            if (resp.IsSuccessStatusCode)
            {
                Console.WriteLine($"[ShopService] зарегистрирован в реестре: {selfName} @ {selfAddress}");
                return;
            }
            Console.WriteLine($"[ShopService] попытка {attempt}: реестр ответил {(int)resp.StatusCode}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[ShopService] попытка {attempt}: {ex.Message}");
        }
        await Task.Delay(2000);
    }
    Console.WriteLine("[ShopService] не удалось зарегистрироваться в реестре");
});

app.Run();

record ConfirmRequest(string Token, string Organization, string MethodName, DateTime PaidFrom, DateTime PaidTo);
record ProductDto(string Name, string? Category, decimal Price, int Quantity);

class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Price { get; set; }
    public int Quantity { get; set; }
}

class ShopDb(DbContextOptions<ShopDb> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
}

public class AccessStore
{
    private readonly object _lock = new();
    private readonly List<AccessGrant> _grants = new();

    public void Grant(string token, string org, string method, DateTime from, DateTime to)
    {
        var fromUtc = from.Kind == DateTimeKind.Utc ? from : from.ToUniversalTime();
        var toUtc = to.Kind == DateTimeKind.Utc ? to : to.ToUniversalTime();
        lock (_lock)
            _grants.Add(new AccessGrant(token, org, method, fromUtc, toUtc));
    }

    /// <summary>Проверка токена и интервала. Allowed=true — доступ разрешён.</summary>
    public AccessDecision Check(string? token, string method)
    {
        if (string.IsNullOrWhiteSpace(token))
            return AccessDecision.Denied("Токен не передан. Сначала оплатите метод.");

        lock (_lock)
        {
            var now = DateTime.UtcNow;
            var ok = _grants.Any(g =>
                g.Token == token && g.Method == method && g.From <= now && now <= g.To);
            return ok
                ? AccessDecision.AllowedResult()
                : AccessDecision.Denied($"Токен не оплачен для метода {method} или истёк период оплаты");
        }
    }

    private record AccessGrant(string Token, string Org, string Method, DateTime From, DateTime To);
}

public record AccessDecision(bool Allowed, int StatusCode, string? Error)
{
    public static AccessDecision AllowedResult() => new(true, 200, null);
    public static AccessDecision Denied(string error) => new(false, 402, error);
}

// Для WebApplicationFactory в тестах
public partial class Program { }
