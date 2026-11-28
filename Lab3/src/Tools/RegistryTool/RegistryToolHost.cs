using System.Net.Http.Json;

Console.WriteLine("=== Оснастка реестра сервисов ===");
Console.WriteLine("1 — список сервисов");
Console.WriteLine("2 — карточка сервиса по имени");
Console.WriteLine("0 — выход");

var baseAddr = args.Length > 0 ? args[0] : "http://localhost:5101";

while (true)
{
    Console.Write("\n> ");
    var cmd = Console.ReadLine()?.Trim();
    try
    {
        using var http = new HttpClient();
        switch (cmd)
        {
            case "1":
            {
                var services = await http.GetFromJsonAsync<List<ServiceDto>>($"{baseAddr}/api/services");
                Console.WriteLine($"\nВсего сервисов: {services?.Count ?? 0}");
                foreach (var s in services ?? new())
                {
                    Console.WriteLine($"  {s.Name}  ({s.Address})");
                    foreach (var m in s.Methods)
                        Console.WriteLine($"    - {m.Name}: {m.Description}");
                }
                break;
            }
            case "2":
            {
                Console.Write("Имя сервиса: ");
                var name = Console.ReadLine()?.Trim();
                var resp = await http.GetAsync($"{baseAddr}/api/services/{name}");
                if (!resp.IsSuccessStatusCode)
                {
                    Console.WriteLine("Сервис не найден.");
                    break;
                }
                var s = await resp.Content.ReadFromJsonAsync<ServiceDto>();
                Console.WriteLine($"\n[{s!.Name}] {s.Address}");
                foreach (var m in s.Methods)
                    Console.WriteLine($"  - {m.Name}: {m.Description}");
                break;
            }
            case "0":
                return;
            default:
                Console.WriteLine("Неизвестная команда.");
                break;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ошибка: {ex.Message}");
    }
}

record ServiceDto(int Id, string Name, string Address, List<MethodDto> Methods);
record MethodDto(int Id, string Name, string? Description);
