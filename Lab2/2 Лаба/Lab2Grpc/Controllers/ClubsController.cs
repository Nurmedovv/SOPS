using System.Data;
using Google.Protobuf.WellKnownTypes;
using Grpc.Net.Client;
using Lab2.Shared;
using Microsoft.AspNetCore.Mvc;

namespace Lab2Grpc.Controllers;

// Приложение больше не ходит в БД — все данные приходят из gRPC-службы
public class ClubsController : Controller
{
    private readonly ClubService.ClubServiceClient _client;

    public ClubsController(GrpcChannel channel) =>
        _client = new ClubService.ClubServiceClient(channel);

    public async Task<IActionResult> Index()
    {
        FileLog.Write("lab2grpc", "GET /Clubs/Index -> вызов gRPC-службы GetClubs");
        var reply = await _client.GetClubsAsync(new Empty());
        var clubs = reply.Clubs
            .Select(c => new ClubVm { ClubID = c.ClubId, ClubName = c.ClubName })
            .ToList();
        FileLog.Write("lab2grpc", $"получено клубов: {clubs.Count}");
        return View(clubs);
    }

    public async Task<IActionResult> Players(int clubId)
    {
        FileLog.Write("lab2grpc", $"GET /Clubs/Players?clubId={clubId} -> вызов gRPC-службы GetPlayers");
        var data = await _client.GetPlayersAsync(new ClubRequest { ClubId = clubId });
        ViewBag.Clubs = (await _client.GetClubsAsync(new Empty())).Clubs
            .Select(c => new ClubVm { ClubID = c.ClubId, ClubName = c.ClubName })
            .ToList();
        ViewBag.ClubId = clubId;
        var table = ToDataTable(data);
        FileLog.Write("lab2grpc", $"получено игроков: {table.Rows.Count}");
        return View(table);
    }

    [HttpPost]
    public async Task<IActionResult> UpdatePlayer(string playerid, IFormCollection form)
    {
        var update = new PlayerUpdate { Playerid = playerid };
        foreach (var key in form.Keys)
            update.Fields.Add(new FieldValue { Name = key, Value = form[key].ToString() ?? "" });

        FileLog.Write("lab2grpc", $"POST UpdatePlayer player={playerid} -> вызов gRPC-службы");
        var result = await _client.UpdatePlayerAsync(update);
        FileLog.Write("lab2grpc", $"ответ службы: club={result.OriginalClubId} -> redirect на страницу клуба");
        return result.OriginalClubId > 0
            ? RedirectToAction("Players", new { clubId = result.OriginalClubId })
            : RedirectToAction("Index");
    }

    // таблица из службы превращается в DataTable — такой вид ждёт представление
    private static DataTable ToDataTable(TableData data)
    {
        var table = new DataTable();
        foreach (var col in data.Columns) table.Columns.Add(col);
        foreach (var row in data.Rows) table.Rows.Add(row.Cells.Cast<object>().ToArray());
        return table;
    }
}

public class ClubVm
{
    public int ClubID { get; set; }
    public string ClubName { get; set; } = "";
}
