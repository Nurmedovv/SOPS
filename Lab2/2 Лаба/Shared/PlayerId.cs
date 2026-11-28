namespace Lab2.Shared;

// Правило идентификатора игрока: фамилия (до 7 знаков) + первая буква имени, в нижнем регистре
public static class PlayerId
{
    public static string FromName(string surname, string firstname)
    {
        var s = (surname ?? "").Trim().ToLowerInvariant();
        var f = (firstname ?? "").Trim().ToLowerInvariant();
        if (s.Length == 0) return "";
        if (s.Length > 7) s = s.Substring(0, 7);
        return s + (f.Length > 0 ? f.Substring(0, 1) : "");
    }
}
