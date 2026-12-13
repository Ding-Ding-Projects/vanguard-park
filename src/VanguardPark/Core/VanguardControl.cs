using System.IO;
using System.ServiceProcess;
using System.Text.Json;
using Microsoft.Win32;

namespace VanguardPark.Core;

public enum VanguardState
{
    NotInstalled,
    Active,
    ActivePendingRestart,
    Parked,
    ParkedPendingRestart,
}

/// <summary>
/// Reads and changes the start type of the Riot Vanguard driver (vgk) and service (vgc).
/// Parking sets both to Disabled so the driver does not load at the next boot; unparking
/// restores the exact start types that were recorded before parking.
/// </summary>
public static class VanguardControl
{
    public const string DriverName = "vgk";
    public const string ServiceName = "vgc";
    const int Disabled = 4;
    const int DefaultDriverStart = 1;   // System start, as installed by Riot
    const int DefaultServiceStart = 3;  // Demand start, as installed by Riot

    static string ServiceKey(string name) => $@"SYSTEM\CurrentControlSet\Services\{name}";

    static string StateFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        "VanguardPark", "original-start.json");

    public static int? ReadStart(string name)
    {
        using var key = Registry.LocalMachine.OpenSubKey(ServiceKey(name));
        return key?.GetValue("Start") is int value ? value : null;
    }

    public static bool IsRunning(string name)
    {
        try
        {
            using var controller = new ServiceController(name);
            return controller.Status == ServiceControllerStatus.Running;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    public static VanguardState GetState()
    {
        var start = ReadStart(DriverName);
        if (start is null) return VanguardState.NotInstalled;
        var loaded = IsRunning(DriverName);
        var parked = start == Disabled;
        return (parked, loaded) switch
        {
            (true, true) => VanguardState.ParkedPendingRestart,
            (true, false) => VanguardState.Parked,
            (false, true) => VanguardState.Active,
            (false, false) => VanguardState.ActivePendingRestart,
        };
    }

    public static string Describe(VanguardState state) => state switch
    {
        VanguardState.NotInstalled => "Vanguard is not installed. The Riot Client installs it the first time you play.",
        VanguardState.Active => "Vanguard is active. League is ready to play.",
        VanguardState.ActivePendingRestart => "Vanguard is enabled but not loaded yet. Restart Windows to play.",
        VanguardState.Parked => "Vanguard is parked. The driver is not loaded.",
        VanguardState.ParkedPendingRestart => "Vanguard is parked. The driver stays loaded until the next restart.",
        _ => state.ToString(),
    };

    record OriginalStart(int Driver, int Service);

    /// <summary>Requires administrator rights. Returns a readable result line.</summary>
    public static string Park()
    {
        var driver = ReadStart(DriverName) ?? throw new InvalidOperationException("Vanguard is not installed.");
        var service = ReadStart(ServiceName) ?? DefaultServiceStart;

        if (driver != Disabled)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(StateFile)!);
            File.WriteAllText(StateFile, JsonSerializer.Serialize(new OriginalStart(driver, service)));
        }

        WriteStart(DriverName, Disabled);
        WriteStart(ServiceName, Disabled);

        // Stop the user-mode service first, then try to unload the driver right away.
        TryStop(ServiceName);
        var driverUnloaded = TryStop(DriverName);

        if (ReadStart(DriverName) != Disabled || ReadStart(ServiceName) != Disabled)
            throw new InvalidOperationException("The start types did not read back as Disabled.");
        return driverUnloaded
            ? "Parked: vgk and vgc are Disabled and the driver is unloaded now."
            : "Parked: vgk and vgc are Disabled. Windows kept the driver loaded; it is gone after the next restart.";
    }

    static bool TryStop(string name)
    {
        try
        {
            using var controller = new ServiceController(name);
            if (controller.Status == ServiceControllerStatus.Stopped) return true;
            controller.Stop();
            controller.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(15));
            return true;
        }
        catch (Exception)
        {
            // Boot drivers often refuse to stop. The Disabled start type still applies at the next boot.
            return false;
        }
    }

    /// <summary>Requires administrator rights. Returns a readable result line.</summary>
    public static string Unpark()
    {
        if (ReadStart(DriverName) is null) throw new InvalidOperationException("Vanguard is not installed.");
        var original = new OriginalStart(DefaultDriverStart, DefaultServiceStart);
        if (File.Exists(StateFile))
        {
            original = JsonSerializer.Deserialize<OriginalStart>(File.ReadAllText(StateFile)) ?? original;
        }
        if (original.Driver == Disabled) original = original with { Driver = DefaultDriverStart };
        if (original.Service == Disabled) original = original with { Service = DefaultServiceStart };

        WriteStart(DriverName, original.Driver);
        WriteStart(ServiceName, original.Service);

        if (ReadStart(DriverName) != original.Driver || ReadStart(ServiceName) != original.Service)
            throw new InvalidOperationException("The restored start types did not read back.");
        return $"Unparked: vgk start {original.Driver}, vgc start {original.Service}.";
    }

    static void WriteStart(string name, int value)
    {
        using var key = Registry.LocalMachine.OpenSubKey(ServiceKey(name), writable: true)
            ?? throw new InvalidOperationException($"Service key for {name} is missing.");
        key.SetValue("Start", value, RegistryValueKind.DWord);
    }
}
