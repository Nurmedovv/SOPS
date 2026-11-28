using System.Data;
using Lab2.Shared;
using Lab2Wcf.Services;
using Microsoft.AspNetCore.Mvc;

namespace Lab2Wcf.Controllers;

// Приложение не ходит в БД — все данные приходят из WCF-службы
public class ClubsController : Controller
{
    private readonly WcfClubProxy _service;

    public ClubsController(WcfClubProxy service) => _service = service;

    public async Task<IActionResult> Index()
    {
        FileLog.Write("lab2wcf", "GET /Clubs/Index -> вызов WCF-службы GetClubs");
        var clubs = (await _service.GetClubsAsync())
            .Select(c => new ClubVm { ClubID = c.ClubID, ClubName = c.ClubName })
            .ToList();
        FileLog.Write("lab2wcf", $"получено клубов: {clubs.Count}");
        return View(clubs);
    }

    public async Task<IActionResult> Players(int clubId)
    {
        FileLog.Write("lab2wcf", $"GET /Clubs/Players?clubId={clubId} -> вызов WCF-службы GetPlayers");
        var data = await _service.GetPlayersAsync(clubId);
        ViewBag.Clubs = (await _service.GetClubsAsync())
            .Select(c => new ClubVm { ClubID = c.ClubID, ClubName = c.ClubName })
            .ToList();
        ViewBag.ClubId = clubId;
        var table = ToDataTable(data);
        FileLog.Write("lab2wcf", $"получено игроков: {table.Rows.Count}");
        return View(table);
    }

    [HttpPost]
    public async Task<IActionResult> UpdatePlayer(string playerid, IFormCollection form)
    {
        var update = new PlayerUpdate { playerid = playerid };
        foreach (var key in form.Keys)
            update.fields.Add(new FieldValue { name = key, value = form[key].ToString() ?? "" });

        FileLog.Write("lab2wcf", $"POST UpdatePlayer player={playerid} -> вызов WCF-службы");
        var originalClubId = await _service.UpdatePlayerAsync(update);
        FileLog.Write("lab2wcf", $"ответ службы: club={originalClubId} -> redirect на страницу клуба");
        return originalClubId > 0
            ? RedirectToAction("Players", new { clubId = originalClubId })
            : RedirectToAction("Index");
    }

    // таблица из службы превращается в DataTable — такой вид ждёт представление
    private static DataTable ToDataTable(TableData data)
    {
        var table = new DataTable();
        foreach (var col in data.Columns) table.Columns.Add(col);
        foreach (var cells in data.Rows) table.Rows.Add(cells.Cast<object>().ToArray());
        return table;
    }
}

public class ClubVm
{
    public int ClubID { get; set; }
    public string ClubName { get; set; } = "";
}
