using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<OrdersDb>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=orders.db"));
builder.Services.AddSingleton<OrdersAccessStore>();
builder.Services.AddOpenApi();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<OrdersDb>();
    db.Database.EnsureCreated();
    if (!db.Orders.Any())
    {
        db.Orders.AddRange(
            new OrderEntity { Customer = "Иванов И.И.", Product = "Intel Core i5-14600K", Quantity = 1, Status = "Новый" },
            new OrderEntity { Customer = "Петров П.П.", Product = "NVIDIA GeForce RTX 4060", Quantity = 2, Status = "Оплачен" },
            new OrderEntity { Customer = "Сидорова А.В.", Product = "Kingston Fury 32GB", Quantity = 1, Status = "Отгружен" });
        db.SaveChanges();
    }
}

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

var selfName = builder.Configuration["ServiceName"] ?? "OrdersService";
var selfAddress = builder.Configuration["ServiceAddress"] ?? "http://localhost:5106";
var registryUrl = builder.Configuration["RegistryUrl"] ?? "http://localhost:5101";

// --- Служебный (скрытый) метод ---
app.MapPost("/api/payments/confirm", (OrdersAccessStore store, ConfirmRequest req) =>
{
    store.Grant(req.Token, req.Organization, req.MethodName, req.PaidFrom, req.PaidTo);
    return Results.Ok(new { status = "granted", req.Token, req.MethodName });
});

// --- Платный метод 1: orders.view ---
app.MapGet("/api/orders", async (OrdersDb db, OrdersAccessStore store, string? token) =>
{
    var access = store.Check(token, "orders.view");
    if (!access.Allowed) return Results.Json(new { error = access.Error }, statusCode: access.StatusCode);
    var items = await db.Orders.AsNoTracking().OrderBy(o => o.Id).ToListAsync();
    return Results.Ok(items);
});

// --- Платный метод 2: orders.edit ---
app.MapPost("/api/orders", async (OrdersDb db, OrdersAccessStore store, OrderDto dto, string? token) =>
{
    var access = store.Check(token, "orders.edit");
    if (!access.Allowed) return Results.Json(new { error = access.Error }, statusCode: access.StatusCode);
    if (string.IsNullOrWhiteSpace(dto.Customer) || string.IsNullOrWhiteSpace(dto.Product))
        return Results.BadRequest("Customer и Product обязательны");

    var order = new OrderEntity
    {
        Customer = dto.Customer,
        Product = dto.Product,
        Quantity = dto.Quantity <= 0 ? 1 : dto.Quantity,
        Status = string.IsNullOrWhiteSpace(dto.Status) ? "Новый" : dto.Status
    };
    db.Orders.Add(order);
    await db.SaveChangesAsync();
    return Results.Ok(order);
});

app.MapPut("/api/orders/{id:int}", async (OrdersDb db, OrdersAccessStore store, int id, OrderDto dto, string? token) =>
{
    var access = store.Check(token, "orders.edit");
    if (!access.Allowed) return Results.Json(new { error = access.Error }, statusCode: access.StatusCode);
    var order = await db.Orders.FindAsync(id);
    if (order is null) return Results.NotFound();

    order.Customer = dto.Customer;
    order.Product = dto.Product;
    order.Quantity = dto.Quantity;
    order.Status = dto.Status;
    await db.SaveChangesAsync();
    return Results.Ok(order);
});

app.MapDelete("/api/orders/{id:int}", async (OrdersDb db, OrdersAccessStore store, int id, string? token) =>
{
    var access = store.Check(token, "orders.edit");
    if (!access.Allowed) return Results.Json(new { error = access.Error }, statusCode: access.StatusCode);
    var order = await db.Orders.FindAsync(id);
    if (order is null) return Results.NotFound();
    db.Orders.Remove(order);
    await db.SaveChangesAsync();
    return Results.Ok(new { deleted = id });
});

// --- Регистрация в реестре при старте ---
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
                Name = "orders.view",
                Description = "Просмотр списка заказов",
                Arguments = new object[] { new { Name = "token", Type = "string" } }
            },
            new
            {
                Name = "orders.edit",
                Description = "Изменение заказов: добавить, изменить, удалить",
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
                Console.WriteLine($"[OrdersService] зарегистрирован в реестре: {selfName} @ {selfAddress}");
                return;
            }
            Console.WriteLine($"[OrdersService] попытка {attempt}: реестр ответил {(int)resp.StatusCode}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"[OrdersService] попытка {attempt}: {ex.Message}");
        }
        await Task.Delay(2000);
    }
    Console.WriteLine("[OrdersService] не удалось зарегистрироваться в реестре");
});

app.Run();

record ConfirmRequest(string Token, string Organization, string MethodName, DateTime PaidFrom, DateTime PaidTo);
record OrderDto(string Customer, string Product, int Quantity, string Status);

class OrderEntity
{
    public int Id { get; set; }
    public string Customer { get; set; } = "";
    public string Product { get; set; } = "";
    public int Quantity { get; set; }
    public string Status { get; set; } = "";
}

class OrdersDb(DbContextOptions<OrdersDb> options) : DbContext(options)
{
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();
}

public class OrdersAccessStore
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

    public Decision Check(string? token, string method)
    {
        if (string.IsNullOrWhiteSpace(token))
            return Decision.Denied("Токен не передан. Сначала оплатите метод.");

        lock (_lock)
        {
            var now = DateTime.UtcNow;
            var ok = _grants.Any(g =>
                g.Token == token && g.Method == method && g.From <= now && now <= g.To);
            return ok
                ? Decision.AllowedResult()
                : Decision.Denied($"Токен не оплачен для метода {method} или истёк период оплаты");
        }
    }

    public record Decision(bool Allowed, int StatusCode, string? Error)
    {
        public static Decision AllowedResult() => new(true, 200, null);
        public static Decision Denied(string error) => new(false, 402, error);
    }

    private record AccessGrant(string Token, string Org, string Method, DateTime From, DateTime To);
}

// Для WebApplicationFactory в тестах
public partial class Program { }
