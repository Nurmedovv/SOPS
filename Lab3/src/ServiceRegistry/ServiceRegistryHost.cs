using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<RegistryDb>(o =>
    o.UseSqlite(builder.Configuration.GetConnectionString("Default") ?? "Data Source=registry.db"));
builder.Services.AddOpenApi();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
    scope.ServiceProvider.GetRequiredService<RegistryDb>().Database.EnsureCreated();

if (app.Environment.IsDevelopment())
    app.MapOpenApi();

// --- API ---

// Прикладные сервисы регистрируют себя при старте
app.MapPost("/api/services/register", async (RegistryDb db, RegisterRequest req) =>
{
    if (string.IsNullOrWhiteSpace(req.Name) || string.IsNullOrWhiteSpace(req.Address))
        return Results.BadRequest("Name и Address обязательны");

    var existing = await db.Services.Include(s => s.Methods).ThenInclude(m => m.Arguments)
        .FirstOrDefaultAsync(s => s.Name == req.Name);
    if (existing is not null)
    {
        db.Services.Remove(existing);
        await db.SaveChangesAsync();
    }

    var service = new ServiceEntity
    {
        Name = req.Name,
        Address = req.Address,
        Methods = (req.Methods ?? new()).Select(m => new MethodEntity
        {
            Name = m.Name,
            Description = m.Description,
            Arguments = (m.Arguments ?? new()).Select(a => new ArgumentEntity
            {
                Name = a.Name,
                Type = a.Type
            }).ToList()
        }).ToList()
    };
    db.Services.Add(service);
    await db.SaveChangesAsync();
    return Results.Ok(new { service.Id, service.Name, service.Address });
});

// Просмотр реестра клиентами
app.MapGet("/api/services", async (RegistryDb db) =>
{
    var services = await db.Services
        .Include(s => s.Methods).ThenInclude(m => m.Arguments)
        .AsNoTracking()
        .OrderBy(s => s.Name)
        .Select(s => new ServiceDto(s.Id, s.Name, s.Address,
            s.Methods.Select(m => new MethodDto(m.Id, m.Name, m.Description,
                m.Arguments.Select(a => new ArgumentDto(a.Id, a.Name, a.Type)).ToList())).ToList()))
        .ToListAsync();
    return Results.Ok(services);
});

app.MapGet("/api/services/{name}", async (RegistryDb db, string name) =>
{
    var s = await db.Services
        .Include(x => x.Methods).ThenInclude(m => m.Arguments)
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Name == name);
    return s is null
        ? Results.NotFound()
        : Results.Ok(new ServiceDto(s.Id, s.Name, s.Address,
            s.Methods.Select(m => new MethodDto(m.Id, m.Name, m.Description,
                m.Arguments.Select(a => new ArgumentDto(a.Id, a.Name, a.Type)).ToList())).ToList()));
});

// Проверка наличия сервиса и метода (вызывается сервисом оплаты)
app.MapGet("/api/services/{name}/methods/{method}", async (RegistryDb db, string name, string method) =>
{
    var exists = await db.Services
        .AnyAsync(s => s.Name == name && s.Methods.Any(m => m.Name == method));
    return exists ? Results.Ok(new { service = name, method, exists = true })
                  : Results.NotFound(new { service = name, method, exists = false });
});

// Простая HTML-страница просмотра реестра
app.MapGet("/", async (RegistryDb db) =>
{
    var services = await db.Services.Include(s => s.Methods).ThenInclude(m => m.Arguments)
        .AsNoTracking().OrderBy(s => s.Name).ToListAsync();

    var rows = string.Join("\n", services.Select(s =>
    {
        var methods = string.Join("<br/>", s.Methods.Select(m =>
            $"<code>{m.Name}</code> — {m.Description}"));
        return $"<tr><td>{s.Name}</td><td><a href=\"{s.Address}\" target=\"_blank\">{s.Address}</a></td><td>{methods}</td></tr>";
    }));

    const string style = "body{font-family:Segoe UI,sans-serif;margin:2rem;background:#0b0f1a;color:#e8eefc}table{border-collapse:collapse;width:100%;background:#121a2e}td,th{border:1px solid #2a3550;padding:.6rem;vertical-align:top}th{background:#1a2440}a{color:#7dd3fc}code{color:#a5b4fc}";
    var html = "<!DOCTYPE html><html><head><meta charset=\"utf-8\"><title>Реестр сервисов · ЛР3</title>"
        + "<style>" + style + "</style></head>"
        + "<body><h1>Оснастка: реестр сервисов</h1>"
        + "<p>JSON: <a href=\"/api/services\">/api/services</a></p>"
        + "<table><tr><th>Сервис</th><th>Адрес</th><th>Методы</th></tr>" + rows + "</table>"
        + "<p style=\"margin-top:1.5rem;color:#8aa\">Оснастка оплаты — на сервисе PaymentService (корень /).</p>"
        + "</body></html>";
    return Results.Content(html, "text/html; charset=utf-8");
});

app.Run();

// --- Модели ---

record RegisterRequest(string Name, string Address, List<RegisterMethod>? Methods);
record RegisterMethod(string Name, string? Description, List<RegisterArgument>? Arguments);
record RegisterArgument(string Name, string Type);
record ServiceDto(int Id, string Name, string Address, List<MethodDto> Methods);
record MethodDto(int Id, string Name, string? Description, List<ArgumentDto> Arguments);
record ArgumentDto(int Id, string Name, string Type);

class ServiceEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public List<MethodEntity> Methods { get; set; } = new();
}

class MethodEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public int ServiceId { get; set; }
    public List<ArgumentEntity> Arguments { get; set; } = new();
}

class ArgumentEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Type { get; set; } = "";
    public int MethodId { get; set; }
}

class RegistryDb(DbContextOptions<RegistryDb> options) : DbContext(options)
{
    public DbSet<ServiceEntity> Services => Set<ServiceEntity>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ServiceEntity>().HasIndex(s => s.Name).IsUnique();
        b.Entity<ServiceEntity>().HasMany(s => s.Methods).WithOne()
            .HasForeignKey(m => m.ServiceId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<MethodEntity>().HasMany(m => m.Arguments).WithOne()
            .HasForeignKey(a => a.MethodId).OnDelete(DeleteBehavior.Cascade);
    }
}

// Для WebApplicationFactory в тестах
public partial class Program { }
