using System.Data;
using System.Data.OleDb;

string dbPath = Path.GetFullPath(@"..\Lab1Var6\App_Data\critters.accdb");
string connStr = $"Provider=Microsoft.ACE.OLEDB.12.0;Data Source={dbPath};Persist Security Info=False;";

using var conn = new OleDbConnection(connStr);
conn.Open();
Console.WriteLine("Подключение ок: " + dbPath);

if (!ColumnExists(conn, "Roster", "ClubID"))
{
    Execute(conn, "ALTER TABLE Roster ADD COLUMN ClubID LONG");
    Console.WriteLine("+ Добавил ClubID в Roster");
}

if (!TableExists(conn, "Clubs"))
{
    Execute(conn, @"CREATE TABLE Clubs (
        ClubID COUNTER PRIMARY KEY,
        ClubName TEXT(100),
        City TEXT(100),
        Coach TEXT(100)
    )");
    Console.WriteLine("+ Создал таблицу Clubs");
}

if (Scalar(conn, "SELECT COUNT(*) FROM Clubs") == 0)
{
    Execute(conn, "INSERT INTO Clubs (ClubName, City, Coach) VALUES ('Динамо', 'Минск', 'Иванов')");
    Execute(conn, "INSERT INTO Clubs (ClubName, City, Coach) VALUES ('Шахтер', 'Солигорск', 'Петров')");
    Execute(conn, "INSERT INTO Clubs (ClubName, City, Coach) VALUES ('Юность', 'Минск', 'Сидоров')");
    Console.WriteLine("+ Добавил 3 клуба");
}

// playerid — ТЕКСТОВОЕ поле, поэтому храним его как строку
var playerIds = new List<string>();
using (var cmd = new OleDbCommand("SELECT playerid FROM Roster WHERE ClubID IS NULL", conn))
using (var r = cmd.ExecuteReader())
    while (r.Read()) playerIds.Add(r[0].ToString() ?? "");

var clubIds = new List<int>();
using (var cmd = new OleDbCommand("SELECT ClubID FROM Clubs ORDER BY ClubID", conn))
using (var r = cmd.ExecuteReader())
    while (r.Read()) clubIds.Add(Convert.ToInt32(r[0]));

for (int i = 0; i < playerIds.Count; i++)
{
    int clubId = clubIds[i % clubIds.Count];
    using var cmd = new OleDbCommand("UPDATE Roster SET ClubID = ? WHERE playerid = ?", conn);
    cmd.Parameters.AddWithValue("?", clubId);
    cmd.Parameters.AddWithValue("?", playerIds[i]);
    cmd.ExecuteNonQuery();
}
Console.WriteLine($"+ Привязал игроков к клубам: {playerIds.Count}");
Console.WriteLine("ГОТОВО.");

static bool TableExists(OleDbConnection conn, string table)
{
    foreach (DataRow row in conn.GetSchema("Tables").Rows)
        if (row["TABLE_NAME"].ToString()!.Equals(table, StringComparison.OrdinalIgnoreCase))
            return true;
    return false;
}
static bool ColumnExists(OleDbConnection conn, string table, string column)
{
    using var cmd = new OleDbCommand($"SELECT * FROM [{table}] WHERE 1=0", conn);
    using var reader = cmd.ExecuteReader();
    var schema = reader.GetSchemaTable();
    if (schema == null) return false;
    foreach (DataRow row in schema.Rows)
        if (row["ColumnName"].ToString()!.Equals(column, StringComparison.OrdinalIgnoreCase))
            return true;
    return false;
}
static void Execute(OleDbConnection conn, string sql)
{
    using var cmd = new OleDbCommand(sql, conn);
    cmd.ExecuteNonQuery();
}
static int Scalar(OleDbConnection conn, string sql)
{
    using var cmd = new OleDbCommand(sql, conn);
    return Convert.ToInt32(cmd.ExecuteScalar());
}