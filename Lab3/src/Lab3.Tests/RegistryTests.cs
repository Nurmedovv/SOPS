extern alias Registry;

using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Lab3.Tests;

/// <summary>
/// Интеграционные тесты реестра сервисов через in-process TestServer.
/// БД — временный SQLite-файл, удаляется после теста.
/// </summary>
public class RegistryTests : IClassFixture<RegistryFactory>
{
    private readonly HttpClient _client;

    public RegistryTests(RegistryFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Register_Then_GetList_ContainsService()
    {
        var reg = await _client.PostAsJsonAsync("/api/services/register", new
        {
            name = "TestService",
            address = "http://localhost:9999",
            methods = new[]
            {
                new
                {
                    name = "test.read",
                    description = "тестовый метод",
                    arguments = new[] { new { name = "token", type = "string" } }
                }
            }
        });
        Assert.True(reg.IsSuccessStatusCode, await reg.Content.ReadAsStringAsync());

        var list = await _client.GetFromJsonAsync<List<RegServiceDto>>("/api/services");
        Assert.NotNull(list);
        Assert.Contains(list!, s => s.Name == "TestService" && s.Methods.Any(m => m.Name == "test.read"));
    }

    [Fact]
    public async Task MethodCheck_ExistingMethod_ReturnsOk()
    {
        await _client.PostAsJsonAsync("/api/services/register", new
        {
            name = "CheckService",
            address = "http://localhost:9998",
            methods = new[] { new { name = "a.b", description = "x", arguments = Array.Empty<object>() } }
        });

        var resp = await _client.GetAsync("/api/services/CheckService/methods/a.b");
        Assert.Equal(System.Net.HttpStatusCode.OK, resp.StatusCode);
    }

    [Fact]
    public async Task MethodCheck_UnknownMethod_Returns404()
    {
        await _client.PostAsJsonAsync("/api/services/register", new
        {
            name = "CheckService2",
            address = "http://localhost:9997",
            methods = new[] { new { name = "a.b", description = "x", arguments = Array.Empty<object>() } }
        });

        var resp = await _client.GetAsync("/api/services/CheckService2/methods/does.not.exist");
        Assert.Equal(System.Net.HttpStatusCode.NotFound, resp.StatusCode);
    }

    [Fact]
    public async Task HtmlPage_ReturnsHtml()
    {
        var resp = await _client.GetAsync("/");
        Assert.True(resp.IsSuccessStatusCode);
        Assert.Contains("text/html", resp.Content.Headers.ContentType?.ToString());
    }
}

public class RegistryFactory : WebApplicationFactory<Registry::Program>
{
    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"registry-test-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseEnvironment("Development");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try { File.Delete(_dbPath); } catch { /* ignore */ }
    }
}

public record RegServiceDto(int Id, string Name, string Address, List<RegMethodDto> Methods);
public record RegMethodDto(int Id, string Name, string? Description, List<object> Arguments);
