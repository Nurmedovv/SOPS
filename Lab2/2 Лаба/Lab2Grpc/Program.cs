using Grpc.Net.Client;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
// канал к gRPC-службе создаётся один раз (HTTP/2, без TLS)
builder.Services.AddSingleton(_ => GrpcChannel.ForAddress("http://localhost:5202"));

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
