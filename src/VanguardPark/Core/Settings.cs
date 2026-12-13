using System.IO;
using System.Text.Json;

namespace VanguardPark.Core;

public class Settings
{
    public bool ParkWhenGameCloses { get; set; } = true;
    public bool LaunchAfterRestart { get; set; } = true;
    public int ExitGraceSeconds { get; set; } = 20;
    public string? RiotClientPath { get; set; }

    public static string Folder => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VanguardPark");

    static string FilePath => Path.Combine(Folder, "settings.json");

    public static Settings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<Settings>(File.ReadAllText(FilePath)) ?? new Settings();
        }
        catch (JsonException) { }
        return new Settings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}

public static class Log
{
    static string FilePath => Path.Combine(Settings.Folder, "vanguard-park.log");

    public static string Write(string message)
    {
        var line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {message}";
        try
        {
            Directory.CreateDirectory(Settings.Folder);
            File.AppendAllText(FilePath, line + Environment.NewLine);
        }
        catch (IOException) { }
        return line;
    }
}
