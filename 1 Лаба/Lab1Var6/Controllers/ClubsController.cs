using System.Data;
using System.Data.OleDb;
using Microsoft.AspNetCore.Mvc;

namespace Lab1Var6.Controllers;

public class ClubsController : Controller
{
    private readonly string _connStr;

    public ClubsController(IWebHostEnvironment env)
    {
        var dbPath = Path.Combine(env.ContentRootPath, "App_Data", "critters.accdb");
        _connStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath};Persist Security Info=False;";
    }

    public IActionResult Index()
    {
        var clubs = new List<ClubVm>();
        using var conn = new OleDbConnection(_connStr);
        conn.Open();
        using var cmd = new OleDbCommand("SELECT ClubID, ClubName FROM Clubs ORDER BY ClubName", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            clubs.Add(new ClubVm
            {
                ClubID = Convert.ToInt32(reader["ClubID"]),
                ClubName = reader["ClubName"].ToString() ?? ""
            });
        return View(clubs);
    }

    public IActionResult Players(int clubId)
    {
        var dt = new DataTable();
        using (var conn = new OleDbConnection(_connStr))
        {
            conn.Open();
            using var cmd = new OleDbCommand("SELECT * FROM Roster WHERE ClubID = ?", conn);
            cmd.Parameters.AddWithValue("?", clubId);
            using var adapter = new OleDbDataAdapter(cmd);
            adapter.Fill(dt);
        }
        ViewBag.Clubs = LoadClubs();
        ViewBag.ClubId = clubId;
        return View(dt);
    }

    [HttpPost]
    public IActionResult UpdatePlayer(string playerid, IFormCollection form)
    {
        // 1) Запоминаем ИСХОДНЫЙ клуб игрока — туда и вернёмся
        int originalClubId = 0;
        using (var conn = new OleDbConnection(_connStr))
        {
            conn.Open();
            using var cmd = new OleDbCommand("SELECT ClubID FROM Roster WHERE playerid = ?", conn);
            cmd.Parameters.AddWithValue("?", playerid);
            var r = cmd.ExecuteScalar();
            if (r != null && r != DBNull.Value) originalClubId = Convert.ToInt32(r);
        }

        // 2) Обновляем запись
        var columns = GetRosterColumns()
            .Where(c => !c.Equals("playerid", StringComparison.OrdinalIgnoreCase))
            .ToList();

        var sets = new List<string>();
        var values = new List<object>();
        foreach (var col in columns)
            if (form.ContainsKey(col))
            {
                sets.Add($"[{col}] = ?");
                values.Add(form[col].ToString()!);
            }

        if (sets.Count > 0)
        {
            using var conn = new OleDbConnection(_connStr);
            conn.Open();
            var sql = $"UPDATE Roster SET {string.Join(", ", sets)} WHERE playerid = ?";
            using var cmd = new OleDbCommand(sql, conn);
            foreach (var v in values) cmd.Parameters.AddWithValue("?", v);
            cmd.Parameters.AddWithValue("?", playerid);
            cmd.ExecuteNonQuery();
        }

        // 3) Возвращаемся на страницу ИСХОДНОГО клуба
        return originalClubId > 0
            ? RedirectToAction("Players", new { clubId = originalClubId })
            : RedirectToAction("Index");
    }

    private List<string> GetRosterColumns()
    {
        var cols = new List<string>();
        using var conn = new OleDbConnection(_connStr);
        conn.Open();
        using var cmd = new OleDbCommand("SELECT * FROM Roster WHERE 1=0", conn);
        using var reader = cmd.ExecuteReader();
        var schema = reader.GetSchemaTable();
        if (schema != null)
            foreach (DataRow row in schema.Rows)
                cols.Add(row["ColumnName"].ToString()!);
        return cols;
    }

    private List<ClubVm> LoadClubs()
    {
        var clubs = new List<ClubVm>();
        using var conn = new OleDbConnection(_connStr);
        conn.Open();
        using var cmd = new OleDbCommand("SELECT ClubID, ClubName FROM Clubs ORDER BY ClubName", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            clubs.Add(new ClubVm
            {
                ClubID = Convert.ToInt32(reader["ClubID"]),
                ClubName = reader["ClubName"].ToString() ?? ""
            });
        return clubs;
    }
}

public class ClubVm
{
    public int ClubID { get; set; }
    public string ClubName { get; set; } = "";
}