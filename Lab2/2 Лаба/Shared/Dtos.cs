using System.Collections.Generic;

namespace Lab2.Shared;

// Общий контракт данных для WCF-службы и её клиента
public class ClubDto
{
    public int ClubID { get; set; }
    public string ClubName { get; set; } = "";
}

public class TableData
{
    public List<string> Columns { get; set; } = new();
    public List<List<string>> Rows { get; set; } = new();
}

public class PlayerUpdate
{
    public string playerid { get; set; } = "";
    public List<FieldValue> fields { get; set; } = new();
}

public class FieldValue
{
    public string name { get; set; } = "";
    public string value { get; set; } = "";
}

public class UpdateResult
{
    public int originalClubId { get; set; }
}
