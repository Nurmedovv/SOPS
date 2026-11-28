using System.Data;
using System.Data.OleDb;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Lab2.Shared;

namespace GrpcService;

// Реализация gRPC-службы: весь доступ к БД вынесен из веб-приложения
public class ClubGrpcService : ClubService.ClubServiceBase
{
    private readonly string _connStr =
        "Provider=Microsoft.ACE.OLEDB.12.0;Data Source=" + FindDatabase() +
        ";Persist Security Info=False;";

    // база одна на всю лабу: лежит в App_Data рядом с проектами, ищем её вверх по каталогам
    public static string FindDatabase()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var file = Path.Combine(dir.FullName, "App_Data", "CRITTERS.accdb");
            if (File.Exists(file)) return file;
            dir = dir.Parent;
        }
        throw new FileNotFoundException("Не найдена база App_Data\\CRITTERS.accdb");
    }

    public override Task<ClubList> GetClubs(Empty request, ServerCallContext context)
    {
        var result = new ClubList();
        using var conn = new OleDbConnection(_connStr);
        conn.Open();
        using var cmd = new OleDbCommand("SELECT ClubID, ClubName FROM Clubs ORDER BY ClubName", conn);
        using var reader = cmd.ExecuteReader();
        while (reader.Read())
            result.Clubs.Add(new Club
            {
                ClubId = Convert.ToInt32(reader["ClubID"]),
                ClubName = reader["ClubName"].ToString() ?? ""
            });
        FileLog.Write("grpc-service", $"RPC GetClubs -> клубов: {result.Clubs.Count}");
        return Task.FromResult(result);
    }

    public override Task<TableData> GetPlayers(ClubRequest request, ServerCallContext context)
    {
        var table = new DataTable();
        using (var conn = new OleDbConnection(_connStr))
        {
            conn.Open();
            using var cmd = new OleDbCommand("SELECT * FROM Roster WHERE ClubID = ?", conn);
            cmd.Parameters.AddWithValue("?", request.ClubId);
            using var adapter = new OleDbDataAdapter(cmd);
            adapter.Fill(table);
        }

        var data = new TableData();
        foreach (DataColumn col in table.Columns) data.Columns.Add(col.ColumnName);
        foreach (DataRow row in table.Rows)
        {
            var item = new Row();
            foreach (var cell in row.ItemArray) item.Cells.Add(cell?.ToString() ?? "");
            data.Rows.Add(item);
        }
        FileLog.Write("grpc-service", $"RPC GetPlayers clubId={request.ClubId} -> игроков: {data.Rows.Count}");
        return Task.FromResult(data);
    }

    public override Task<UpdateResult> UpdatePlayer(PlayerUpdate request, ServerCallContext context)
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
            cmd.Parameters.AddWithValue("?", request.Playerid);
            using var reader = cmd.ExecuteReader();
            if (reader.Read())
            {
                if (reader[0] != DBNull.Value) originalClubId = Convert.ToInt32(reader[0]);
                currentFname = reader[1]?.ToString() ?? "";
                currentSname = reader[2]?.ToString() ?? "";
            }
        }

        var fname = FieldValue(request, "fname", currentFname);
        var sname = FieldValue(request, "sname", currentSname);

        // id пересчитываем, только если имя или фамилия действительно изменились
        var newId = request.Playerid;
        if (!SameText(fname, currentFname) || !SameText(sname, currentSname))
        {
            var generated = PlayerId.FromName(sname, fname);
            if (generated.Length > 0) newId = FreePlayerId(conn, generated, request.Playerid);
        }

        var updated = 0;
        if (request.Fields.Count > 0)
        {
            // имена колонок берём только из схемы таблицы — защита от SQL-вставки
            var known = new HashSet<string>(GetRosterColumns(conn), StringComparer.OrdinalIgnoreCase);
            var sets = new List<string>();
            using var cmd = new OleDbCommand { Connection = conn };
            foreach (var f in request.Fields)
            {
                if (string.Equals(f.Name, "playerid", StringComparison.OrdinalIgnoreCase) ||
                    !known.Contains(f.Name))
                    continue;
                sets.Add($"[{f.Name}] = ?");
                cmd.Parameters.AddWithValue("?", f.Value);
            }

            // новый идентификатор добавляем последним параметром
            if (sets.Count > 0 && !string.Equals(newId, request.Playerid, StringComparison.Ordinal))
            {
                sets.Add("[playerid] = ?");
                cmd.Parameters.AddWithValue("?", newId);
            }

            if (sets.Count > 0)
            {
                cmd.CommandText = $"UPDATE Roster SET {string.Join(", ", sets)} WHERE playerid = ?";
                cmd.Parameters.AddWithValue("?", request.Playerid);
                updated = cmd.ExecuteNonQuery();
            }
        }

        FileLog.Write("grpc-service",
            $"RPC UpdatePlayer player={request.Playerid} -> id={newId}, " +
            $"клуб до правки={originalClubId}, обновлено строк={updated}");
        return Task.FromResult(new UpdateResult { OriginalClubId = originalClubId });
    }

    private static string FieldValue(PlayerUpdate request, string name, string fallback)
    {
        foreach (var f in request.Fields)
            if (string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase))
                return f.Value ?? "";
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
