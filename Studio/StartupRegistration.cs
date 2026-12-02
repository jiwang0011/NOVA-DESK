using System.IO;
using Microsoft.Win32;

namespace NovaDesk;

static class StartupRegistration
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string Entry = "NovaDesk";

    public static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(Entry) is string;
        }
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled) key.SetValue(Entry, $"\"{Environment.ProcessPath}\"");
        else key.DeleteValue(Entry, false);
    }

    public static bool MigrateSiblingRelease()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        if (key?.GetValue(Entry) is not string command || Environment.ProcessPath is not string running)
            return false;

        var previous = command.Trim().Trim('"');
        if (!Path.IsPathFullyQualified(previous) ||
            !Path.GetFileName(previous).Equals("NOVA_DESK.exe", StringComparison.OrdinalIgnoreCase) ||
            previous.Equals(running, StringComparison.OrdinalIgnoreCase))
            return false;

        var release = Directory.GetParent(Path.GetDirectoryName(running));
        var previousRelease = Directory.GetParent(Path.GetDirectoryName(previous));
        if (release?.Name == "versions" &&
            string.Equals(release.FullName, previousRelease?.FullName, StringComparison.OrdinalIgnoreCase) &&
            Version.TryParse(Path.GetFileName(Path.GetDirectoryName(running)), out var currentVersion) &&
            Version.TryParse(Path.GetFileName(Path.GetDirectoryName(previous)), out var previousVersion) &&
            currentVersion > previousVersion)
        {
            Set(true);
            return true;
        }
        if (release?.Name != "Release" ||
            !string.Equals(release.FullName, previousRelease?.FullName, StringComparison.OrdinalIgnoreCase))
            return false;
        if (File.Exists(previous) && File.GetLastWriteTimeUtc(running) <= File.GetLastWriteTimeUtc(previous))
            return false;

        Set(true);
        return true;
    }
}
