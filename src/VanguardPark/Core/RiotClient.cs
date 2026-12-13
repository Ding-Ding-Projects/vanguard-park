using System.Diagnostics;
using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace VanguardPark.Core;

public static class RiotClient
{
    static readonly string InstallsFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "Riot Games", "RiotClientInstalls.json");

    public static readonly string[] LeagueProcesses =
    {
        "League of Legends", "LeagueClient", "LeagueClientUx", "LeagueClientUxRender",
    };

    public static string? FindClient(string? overridePath)
    {
        if (!string.IsNullOrWhiteSpace(overridePath) && File.Exists(overridePath)) return overridePath;
        try
        {
            if (File.Exists(InstallsFile))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(InstallsFile));
                foreach (var name in new[] { "rc_default", "rc_live" })
                {
                    if (doc.RootElement.TryGetProperty(name, out var value) && value.GetString() is { } path)
                    {
                        path = path.Replace('/', '\\');
                        if (File.Exists(path)) return path;
                    }
                }
            }
        }
        catch (JsonException) { }
        var fallback = @"C:\Riot Games\Riot Client\RiotClientServices.exe";
        return File.Exists(fallback) ? fallback : null;
    }

    public static void LaunchLeague(string clientPath)
    {
        Process.Start(new ProcessStartInfo(clientPath, "--launch-product=league_of_legends --launch-patchline=live")
        {
            UseShellExecute = true,
            WorkingDirectory = Path.GetDirectoryName(clientPath)!,
        });
    }

    public static bool IsLeagueRunning() =>
        LeagueProcesses.Any(name => Process.GetProcessesByName(name).Length > 0);

    const string RunOnceKey = @"Software\Microsoft\Windows\CurrentVersion\RunOnce";
    const string RunOnceName = "VanguardParkPlayAfterRestart";

    /// <summary>Starts Vanguard Park once after the next sign-in so League launches by itself.</summary>
    public static void ScheduleLaunchAfterRestart()
    {
        var exe = Environment.ProcessPath!;
        using var key = Registry.CurrentUser.CreateSubKey(RunOnceKey);
        key.SetValue(RunOnceName, $"\"{exe}\" --play-after-restart");
    }

    public static void CancelLaunchAfterRestart()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunOnceKey, writable: true);
        key?.DeleteValue(RunOnceName, throwOnMissingValue: false);
    }
}
