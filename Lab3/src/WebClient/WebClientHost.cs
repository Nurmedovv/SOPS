using System.Net.Http.Json;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddRazorPages();
builder.Services.AddHttpClient();
builder.Services.AddSingleton<TokenState>();
builder.Services.ConfigureHttpJsonOptions(o =>
{
    o.SerializerOptions.PropertyNameCaseInsensitive = true;
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

// Локальный HTTP без HTTPS — иначе редирект ломает межсервисные вызовы
app.Use(async (ctx, next) =>
{
    ctx.Request.Scheme = "http";
    await next();
});

app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapRazorPages().WithStaticAssets();
app.Run();

// Токены, полученные текущей сессией клиента
public class TokenState
{
    private readonly object _lock = new();
    private readonly Dictionary<string, string> _tokens = new();

    public void Set(string method, string token)
    {
        lock (_lock) _tokens[method] = token;
    }

    public string? Get(string method)
    {
        lock (_lock) return _tokens.TryGetValue(method, out var t) ? t : null;
    }
}
