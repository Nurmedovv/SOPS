using System;
using System.IO;

namespace Lab2.Shared;

// Логи пишутся в <папка лабы>/logs/<имя>.log — один файл на каждый процесс
public static class FileLog
{
    private static readonly object Sync = new();

    public static void Write(string name, string message)
    {
        var line = string.Format("[{0:yyyy-MM-dd HH:mm:ss.fff}] {1}{2}",
            DateTime.Now, message, Environment.NewLine);
        lock (Sync)
        {
            var dir = FindLogsDir();
            Directory.CreateDirectory(dir);
            File.AppendAllText(Path.Combine(dir, name + ".log"), line);
        }
    }

    // папку лабы ищем так же, как базу: вверх от каталога сборки до App_Data/CRITTERS.accdb
    private static string FindLogsDir()
    {
        var path = AppDomain.CurrentDomain.BaseDirectory;
        while (path != null && path != "")
        {
            if (File.Exists(Path.Combine(path, "App_Data", "CRITTERS.accdb")))
                return Path.Combine(path, "logs");
            path = Path.GetDirectoryName(path) ?? "";
        }
        return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "logs");
    }
}
