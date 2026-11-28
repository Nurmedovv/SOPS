using System.Text;
using System.Text.Json;
using Lab2.Shared;

namespace Lab2Wcf.Services;

// Прокси-класс веб-службы: повторяет операции контракта IClubService
// и обращается к ним по адресам службы (тот же контракт, что и в WSDL)
public class WcfClubProxy
{
    private const string ServiceUrl = "http://localhost:5201/";
    private static readonly JsonSerializerOptions Json = new() { PropertyNameCaseInsensitive = true };

    private readonly HttpClient _http = new() { BaseAddress = new Uri(ServiceUrl) };

    // GET /clubs
    public Task<List<ClubDto>> GetClubsAsync() => GetAsync<List<ClubDto>>("clubs");

    // GET /clubs/{clubId}/players
    public Task<TableData> GetPlayersAsync(int clubId) => GetAsync<TableData>($"clubs/{clubId}/players");

    // POST /players/update
    public async Task<int> UpdatePlayerAsync(PlayerUpdate update)
    {
        var body = new StringContent(JsonSerializer.Serialize(update), Encoding.UTF8, "application/json");
        var response = await _http.PostAsync("players/update", body);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<UpdateResult>(Json);
        return result?.originalClubId ?? 0;
    }

    private async Task<T> GetAsync<T>(string path)
    {
        var data = await _http.GetFromJsonAsync<T>(path, Json);
        return data ?? throw new InvalidOperationException("Служба вернула пустой ответ: " + path);
    }
}
