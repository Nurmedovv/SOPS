using Lab2Wcf.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
// прокси службы регистрируется один раз на все запросы
builder.Services.AddSingleton<WcfClubProxy>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Clubs}/{action=Index}/{id?}");

app.Run();
