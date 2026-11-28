using GrpcService;
using Lab2.Shared;
using Microsoft.AspNetCore.Server.Kestrel.Core;

var builder = WebApplication.CreateBuilder(args);

// gRPC работает поверх HTTP/2
builder.WebHost.ConfigureKestrel(o => o.ListenLocalhost(5202, lo => lo.Protocols = HttpProtocols.Http2));
builder.Services.AddGrpc();

var app = builder.Build();

app.MapGrpcService<ClubGrpcService>();
app.MapGet("/", () => "gRPC-служба запущена, порт 5202 (HTTP/2). Используйте gRPC-клиент.");

FileLog.Write("grpc-service",
    $"Служба запущена: http://localhost:5202 (HTTP/2), база: {ClubGrpcService.FindDatabase()}");

app.Run();
