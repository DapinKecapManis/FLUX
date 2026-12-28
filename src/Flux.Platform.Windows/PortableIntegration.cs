// A former portable copy may have registered integration before the marker existed.

using System.Runtime.Versioning;
using Microsoft.Win32;

namespace Flux.Platform.Windows;

[SupportedOSPlatform("windows")]
public static class PortableIntegration
{
    internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";


    /// <summary>The verbs a copy of Flux registers for every file.</summary>
    private static string Shortcut => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.SendTo), "Flux.lnk");

    public static bool HasOwnedEntries(string executable) =>
        HasRegistryEntries(Registry.CurrentUser, executable)
        || SameExecutable(ShellLinks.TargetOf(Shortcut), executable);

    public static async Task RemoveOwnedEntriesAsync(string executable)
    {
        RemoveRegistryEntries(Registry.CurrentUser, executable);
        if (SameExecutable(ShellLinks.TargetOf(Shortcut), executable)) File.Delete(Shortcut);
    }


    internal static bool HasRegistryEntries(RegistryKey root, string executable)
    {
        using var run = root.OpenSubKey(RunKey);
        return CommandTargets(run?.GetValue("FLUX") as string, executable);
    }

    internal static void RemoveRegistryEntries(RegistryKey root, string executable)
    {
        using var run = root.OpenSubKey(RunKey, writable: true);
        if (CommandTargets(run?.GetValue("FLUX") as string, executable)) run!.DeleteValue("FLUX", false);
    }

    internal static bool CommandTargets(string? command, string executable)
    {
        if (string.IsNullOrWhiteSpace(command)) return false;
        command = command.Trim();
        string target;
        if (command.StartsWith('"'))
        {
            var end = command.IndexOf('"', 1);
            if (end < 0) return false;
            target = command[1..end];
        }
        else target = command.Split([' ', '\t'], 2)[0];
        return SameExecutable(target, executable);
    }

    private static bool SameExecutable(string? a, string b)
    {
        if (string.IsNullOrWhiteSpace(a) || !Path.IsPathFullyQualified(a)) return false;
        try { return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase); }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or IOException) { return false; }
    }
}
