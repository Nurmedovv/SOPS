var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOpenApi();
var app = builder.Build();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// Сторонний платный WebAPI: оценка доставки заказа.
// Доступ только для оплаченных организаций (упрощённо — по заголовку X-Api-Key).
var paidOrgs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    ["demo-shop-key"] = "ООО «Компьютерный мир»"
};

app.MapGet("/api/delivery/estimate", (HttpRequest req, string city, decimal weightKg) =>
{
    if (!req.Headers.TryGetValue("X-Api-Key", out var key) ||
        !paidOrgs.TryGetValue(key!, out var org))
        return Results.Json(new { error = "Доступ к API доставки не оплачен" }, statusCode: 402);

    var basePrice = 300m;
    var perKg = 50m;
    var cityFactor = city.ToLowerInvariant() switch
    {
        "москва" or "moscow" => 1.0m,
        "санкт-петербург" or "спб" or "spb" => 1.1m,
        "казань" or "kazan" => 1.3m,
        "новосибирск" or "novosibirsk" => 1.8m,
        _ => 1.5m
    };
    var cost = Math.Round((basePrice + perKg * weightKg) * cityFactor, 2);

    return Results.Ok(new
    {
        organization = org,
        city,
        weightKg,
        costRub = cost,
        currency = "RUB"
    });
});

app.MapGet("/", () => Results.Content("""
    <!DOCTYPE html><html><head><meta charset="utf-8"><title>Delivery API</title></head>
    <body style="font-family:Segoe UI,sans-serif;margin:2rem">
    <h1>Сторонний API: оценка доставки</h1>
    <p>GET /api/delivery/estimate?city=Москва&amp;weightKg=2.5</p>
    <p>Заголовок: <code>X-Api-Key: demo-shop-key</code></p>
    </body></html>
    """, "text/html; charset=utf-8"));

app.Run();
