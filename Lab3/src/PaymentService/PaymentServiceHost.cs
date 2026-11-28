using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<PaymentDb>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=payments.db"));
builder.Services.AddHttpClient();
builder.Services.AddOpenApi();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<PaymentDb>().Database.EnsureCreated();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

var registryUrl = builder.Configuration["RegistryUrl"] ?? "http://localhost:5101";

// Оплата метода сервиса за период → выдача токена
app.MapPost("/api/payments", async (PaymentDb db, HttpClient http, PayRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Organization) ||
        string.IsNullOrWhiteSpace(req.ServiceName) ||
        string.IsNullOrWhiteSpace(req.MethodName))
        return Results.BadRequest("Organization, ServiceName, MethodName обязательны");

    if (req.PaidFrom > req.PaidTo)
        return Results.BadRequest("Дата начала должна быть не позже даты окончания");

    var paidFromUtc = req.PaidFrom.Kind == DateTimeKind.Utc ? req.PaidFrom : req.PaidFrom.ToUniversalTime();
    var paidToUtc = req.PaidTo.Kind == DateTimeKind.Utc ? req.PaidTo : req.PaidTo.ToUniversalTime();

    // Проверяем в реестре наличие сервиса и метода
    var check = await http.GetAsync($"{registryUrl}/api/services/{req.ServiceName}/methods/{req.MethodName}");
    if (!check.IsSuccessStatusCode)
        return Results.BadRequest($"Сервис «{req.ServiceName}» или метод «{req.MethodName}» не найдены в реестре");

    var service = await http.GetFromJsonAsync<ServiceInfo>($"{registryUrl}/api/services/{req.ServiceName}");
    if (service is null)
        return Results.BadRequest("Сервис не найден в реестре");

    var token = Guid.NewGuid().ToString("N");
    var payment = new PaymentEntity
    {
        Token = token,
        Organization = req.Organization,
        ServiceName = req.ServiceName,
        MethodName = req.MethodName,
        PaidFrom = paidFromUtc,
        PaidTo = paidToUtc,
        CreatedAt = DateTime.UtcNow
    };
    db.Payments.Add(payment);
    await db.SaveChangesAsync();

    // Высылаем прикладному сервису токен + интервал + метод (в UTC)
    var notify = await http.PostAsJsonAsync($"{service.Address.TrimEnd('/')}/api/payments/confirm", new
    {
        token,
        organization = req.Organization,
        methodName = req.MethodName,
        paidFrom = paidFromUtc,
        paidTo = paidToUtc
    });

    if (!notify.IsSuccessStatusCode)
        return Results.Problem($"Не удалось уведомить сервис {req.ServiceName}: {(int)notify.StatusCode}");

    return Results.Ok(new
    {
        token,
        organization = req.Organization,
        service = req.ServiceName,
        method = req.MethodName,
        paidFrom = req.PaidFrom,
        paidTo = req.PaidTo
    });
});

// Информация о платеже по токену
app.MapGet("/api/payments/{token}", async (PaymentDb db, string token) =>
{
    var p = await db.Payments.AsNoTracking().FirstOrDefaultAsync(x => x.Token == token);
    return p is null
        ? Results.NotFound()
        : Results.Ok(new
        {
            p.Token, p.Organization, p.ServiceName, p.MethodName, p.PaidFrom, p.PaidTo
        });
});

// Список платежей (для оснастки и отладки)
app.MapGet("/api/payments", async (PaymentDb db) =>
{
    var list = await db.Payments.AsNoTracking()
        .OrderByDescending(p => p.CreatedAt)
        .Select(p => new { p.Token, p.Organization, p.ServiceName, p.MethodName, p.PaidFrom, p.PaidTo, p.CreatedAt })
        .ToListAsync();
    return Results.Ok(list);
});

// Веб-оснастка оплаты (публичная страница, не только консоль)
app.MapGet("/", async (PaymentDb db) =>
{
    var payments = await db.Payments.AsNoTracking()
        .OrderByDescending(p => p.CreatedAt)
        .Select(p => $"<tr><td><code>{p.Token}</code></td><td>{p.Organization}</td>" +
                     $"<td>{p.ServiceName}</td><td>{p.MethodName}</td>" +
                     $"<td>{p.PaidFrom:u} — {p.PaidTo:u}</td></tr>")
        .ToListAsync();
    var rows = payments.Count == 0
        ? "<tr><td colspan=\"5\" style=\"color:#888\">Платежей пока нет</td></tr>"
        : string.Join("\n", payments);

    var html = """
<!DOCTYPE html><html lang="ru"><head><meta charset="utf-8"><title>Оснастка оплаты · ЛР3</title>
<style>
body{font-family:Segoe UI,sans-serif;margin:2rem;background:#0b0f1a;color:#e8eefc}
h1{font-size:1.3rem} a{color:#7dd3fc}
table{border-collapse:collapse;width:100%;margin-top:1rem;background:#121a2e}
th,td{border:1px solid #2a3550;padding:.55rem;text-align:left;font-size:.9rem}
th{background:#1a2440} code{color:#a5b4fc;word-break:break-all}
.box{background:#121a2e;border:1px solid #2a3550;border-radius:10px;padding:1rem;margin:1rem 0}
</style></head><body>
<h1>Оснастка сервиса оплаты</h1>
<p>Реестр: <a href="__REG__">__REG__</a> · JSON: <a href="/api/payments">/api/payments</a></p>
<div class="box"><strong>Как пользоваться</strong>
<ol><li>Посмотри сервисы в <a href="__REG__">реестре</a></li>
<li>Оплати метод через <a href="__CLIENT__">клиента</a> или POST /api/payments</li>
<li>Токен и интервал уйдут в прикладной сервис</li></ol></div>
<h2>Платежи</h2>
<table><tr><th>Токен</th><th>Организация</th><th>Сервис</th><th>Метод</th><th>Период (UTC)</th></tr>
__ROWS__</table>
</body></html>
"""
        .Replace("__ROWS__", rows)
        .Replace("__REG__", registryUrl)
        .Replace("__CLIENT__", builder.Configuration["ClientUrl"] ?? "#");

    return Results.Content(html, "text/html; charset=utf-8");
});

app.Run();

record PayRequest(string Organization, string ServiceName, string MethodName, DateTime PaidFrom, DateTime PaidTo);
record ServiceInfo(int Id, string Name, string Address, List<object> Methods);

class PaymentEntity
{
    public int Id { get; set; }
    public string Token { get; set; } = "";
    public string Organization { get; set; } = "";
    public string ServiceName { get; set; } = "";
    public string MethodName { get; set; } = "";
    public DateTime PaidFrom { get; set; }
    public DateTime PaidTo { get; set; }
    public DateTime CreatedAt { get; set; }
}

class PaymentDb(DbContextOptions<PaymentDb> options) : DbContext(options)
{
    public DbSet<PaymentEntity> Payments => Set<PaymentEntity>();

    protected override void OnModelCreating(ModelBuilder b)
        => b.Entity<PaymentEntity>().HasIndex(p => p.Token).IsUnique();
}

// Для WebApplicationFactory в тестах
public partial class Program { }
