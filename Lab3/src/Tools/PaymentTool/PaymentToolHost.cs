using System.Net.Http.Json;
using System.Text.Json;

Console.WriteLine("=== Оснастка сервиса оплаты ===");

var paymentBase = args.Length > 0 ? args[0] : "http://localhost:5102";

while (true)
{
    Console.WriteLine("\n1 — оплатить метод");
    Console.WriteLine("2 — список платежей");
    Console.WriteLine("3 — информация по токену");
    Console.WriteLine("0 — выход");
    Console.Write("> ");
    var cmd = Console.ReadLine()?.Trim();

    try
    {
        using var http = new HttpClient();
        switch (cmd)
        {
            case "1":
            {
                Console.Write("Организация: ");
                var org = Console.ReadLine() ?? "";
                Console.Write("Сервис (например ShopService): ");
                var service = Console.ReadLine() ?? "";
                Console.Write("Метод (например catalog.view): ");
                var method = Console.ReadLine() ?? "";
                Console.Write("С (yyyy-MM-dd HH:mm): ");
                var from = DateTime.Parse(Console.ReadLine() ?? "");
                Console.Write("По (yyyy-MM-dd HH:mm): ");
                var to = DateTime.Parse(Console.ReadLine() ?? "");

                var resp = await http.PostAsJsonAsync($"{paymentBase}/api/payments", new
                {
                    organization = org,
                    serviceName = service,
                    methodName = method,
                    paidFrom = from.ToUniversalTime(),
                    paidTo = to.ToUniversalTime()
                });
                var body = await resp.Content.ReadAsStringAsync();
                Console.WriteLine(resp.IsSuccessStatusCode
                    ? $"OK. Токен: {JsonDocument.Parse(body).RootElement.GetProperty("token")}"
                    : $"Ошибка ({(int)resp.StatusCode}): {body}");
                break;
            }
            case "2":
            {
                var list = await http.GetFromJsonAsync<JsonElement>($"{paymentBase}/api/payments");
                foreach (var p in list.EnumerateArray())
                {
                    Console.WriteLine(
                        $"{p.GetProperty("ServiceName").GetString()}/{p.GetProperty("MethodName").GetString()} " +
                        $"| {p.GetProperty("Organization").GetString()} " +
                        $"| {p.GetProperty("PaidFrom").GetString()} — {p.GetProperty("PaidTo").GetString()} " +
                        $"| token={p.GetProperty("Token").GetString()}");
                }
                break;
            }
            case "3":
            {
                Console.Write("Токен: ");
                var token = Console.ReadLine()?.Trim();
                var resp = await http.GetAsync($"{paymentBase}/api/payments/{token}");
                Console.WriteLine(resp.IsSuccessStatusCode
                    ? await resp.Content.ReadAsStringAsync()
                    : "Платёж не найден.");
                break;
            }
            case "0":
                return;
            default:
                break;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Ошибка: {ex.Message}");
    }
}
