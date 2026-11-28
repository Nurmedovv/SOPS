using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using Lab2.Shared;

namespace WcfService;

// Реализация службы: весь доступ к БД вынесен из веб-приложения сюда
public class ClubService : IClubService
{
    private readonly string _connStr =
        "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + FindDatabase() +
        ";Persist Security Info=False;";

    // база одна на всю лабу: лежит в App_Data рядом с проектами, ищем её вверх по каталогам
    public static string FindDatabase()
    {
        var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);
        while (dir != null)
        {
            var file = Path.Combine(dir.FullName, "App_Data", "CRITTERS.accdb");
            if (File.Exists(file)) return file;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Не найдена база App_Data\\CRITTERS.accdb");
    }

    public List<ClubDto> GetClubs()
    {
        var clubs = new List<ClubDto>();
        using var conn = new OleDbConnection(_connStr);
        conn.Open();
        using var cmd = new OleDbCommand("SELECT ClubID, ClubName FROM Clubs ORDER BY ClubName", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            clubs.Add(new ClubDto
            {
                ClubID = Convert.ToInt32(reader["ClubID"]),
                ClubName = reader["ClubName"].ToString() ?? ""
            });
        FileLog.Write("wcf-service", $"GET /clubs -> клубов: {clubs.Count}");
        return clubs;
    }

    public TableData GetPlayers(string clubId)
    {
        var table = new DataTable();
        using (var conn = new OleDbConnection(_connStr))
        {
            conn.Open();
            using var cmd = new OleDbCommand("SELECT * FROM Roster WHERE ClubID = ?", conn);
            cmd.Parameters.AddWithValue("?", Convert.ToInt32(clubId));
            using var adapter = new OleDbDataAdapter(cmd);
            adapter.Fill(table);
        }

        var data = new TableData();
        foreach (DataColumn col in table.Columns) data.Columns.Add(col.ColumnName);
        foreach (DataRow row in table.Rows)
        {
            var cells = new List<string>();
            foreach (var cell in row.ItemArray) cells.Add(cell?.ToString() ?? "");
            data.Rows.Add(cells);
        }
        FileLog.Write("wcf-service", $"GET /clubs/{clubId}/players -> игроков: {data.Rows.Count}");
        return data;
    }

    public UpdateResult UpdatePlayer(PlayerUpdate update)
    {
        // исходный клуб игрока — на него вернётся клиент
        int originalClubId = 0;
        var currentFname = "";
        var currentSname = "";

        using var conn = new OleDbConnection(_connStr);
        conn.Open();

        // текущее состояние игрока
        using (var cmd = new OleDbCommand("SELECT ClubID, fname, sname FROM Roster WHERE playerid = ?", conn))
        {
            cmd.Parameters.AddWithValue("?", update.playerid);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                if (reader[0] != DBNull.Value) originalClubId = Convert.ToInt32(reader[0]);
                currentFname = reader[1]?.ToString() ?? "";
                currentSname = reader[2]?.ToString() ?? "";
            }
        }

        var fname = FieldValue(update, "fname", currentFname);
        var sname = FieldValue(update, "sname", currentSname);

        // id пересчитываем, только если имя или фамилия действительно изменились
        var newId = update.playerid;
        if (!SameText(fname, currentFname) || !SameText(sname, currentSname))
        {
            var generated = PlayerId.FromName(sname, fname);
            if (generated.Length > 0) newId = FreePlayerId(conn, generated, update.playerid);
        }

        var updated = 0;
        if (update.fields != null && update.fields.Count > 0)
        {
            // имена колонок берём только из схемы таблицы — защита от SQL-вставки
            var known = new HashSet<string>(GetRosterColumns(conn), StringComparer.OrdinalIgnoreCase);
            var sets = new List<string>();
            using var cmd = new OleDbCommand { Connection = conn };
            foreach (var f in update.fields)
            {
                if (string.Equals(f.name, "playerid", StringComparison.OrdinalIgnoreCase) ||
                    !known.Contains(f.name))
                    continue;
                sets.Add($"[{f.name}] = ?");
                cmd.Parameters.AddWithValue("?", f.value);
            }

            // новый идентификатор добавляем последним параметром
            if (sets.Count > 0 && !string.Equals(newId, update.playerid, StringComparison.Ordinal))
            {
                sets.Add("[playerid] = ?");
                cmd.Parameters.AddWithValue("?", newId);
            }

            if (sets.Count > 0)
            {
                cmd.CommandText = $"UPDATE Roster SET {string.Join(", ", sets)} WHERE playerid = ?";
                cmd.Parameters.AddWithValue("?", update.playerid);
                updated = cmd.ExecuteNonQuery();
            }
        }

        FileLog.Write("wcf-service",
            $"POST /players/update player={update.playerid} -> id={newId}, " +
            $"клуб до правки={originalClubId}, обновлено строк={updated}");
        return new UpdateResult { originalClubId = originalClubId };
    }

    private static string FieldValue(PlayerUpdate update, string name, string fallback)
    {
        if (update.fields != null)
            foreach (var f in update.fields)
                if (string.Equals(f.name, name, StringComparison.OrdinalIgnoreCase))
                    return f.value ?? "";
        return fallback;
    }

    private static bool SameText(string a, string b) =>
        string.Equals((a ?? "").Trim(), (b ?? "").Trim(), StringComparison.OrdinalIgnoreCase);

    // сгенерированный id может быть занят другим игроком — приписываем номер
    private static string FreePlayerId(OleDbConnection conn, string baseId, string oldId)
    {
        var id = baseId;
        var n = 1;
        while (true)
        {
            using var cmd = new OleDbCommand(
                "SELECT COUNT(*) FROM Roster WHERE playerid = ? AND playerid <> ?", conn);
            cmd.Parameters.AddWithValue("?", id);
            cmd.Parameters.AddWithValue("?", oldId);
            if (Convert.ToInt32(cmd.ExecuteScalar()) == 0) return id;
            id = baseId + ++n;
        }
    }

    private static List<string> GetRosterColumns(OleDbConnection conn)
    {
        var cols = new List<string>();
        using var cmd = new OleDbCommand("SELECT * FROM Roster WHERE 1=0", conn);
        using var reader = cmd.ExecuteReader();
        var schema = reader.GetSchemaTable();
        if (schema != null)
            foreach (DataRow row in schema.Rows)
                cols.Add(row["ColumnName"].ToString() ?? "");
        return cols;
    }
}
