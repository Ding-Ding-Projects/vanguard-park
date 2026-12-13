using System.ComponentModel;
using System.Diagnostics;
using System.Security.Principal;

namespace VanguardPark.Core;

public record ElevatedResult(bool Ok, string Message);

/// <summary>Runs this executable again with a verb argument through the normal UAC prompt.</summary>
public static class Elevation
{
    const int ErrorCancelled = 1223;

    public static bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public static Task<ElevatedResult> RunAsync(string verb) => Task.Run(() =>
    {
        var exe = Environment.ProcessPath ?? throw new InvalidOperationException("Executable path is unknown.");
        try
        {
            using var process = Process.Start(new ProcessStartInfo(exe, verb)
            {
                UseShellExecute = true,
                Verb = "runas",
            }) ?? throw new InvalidOperationException("The elevated process did not start.");
            process.WaitForExit();
            return process.ExitCode == 0
                ? new ElevatedResult(true, "Done.")
                : new ElevatedResult(false, $"The elevated step failed with exit code {process.ExitCode}. See the log file.");
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelled)
        {
            return new ElevatedResult(false, "The administrator prompt was cancelled. Nothing changed.");
        }
    });
}
