using System.IO;
using System.Reflection;

namespace NovaDesk;

internal static class InstalledLauncher
{
    internal static void CleanUpPreviousVersions()
    {
        var current = new FileInfo(Environment.ProcessPath!).Directory;
        var versions = current?.Parent;
        if (versions?.Name != "versions" || !Version.TryParse(current!.Name, out var runningVersion)) return;
        if (!File.Exists(Path.Combine(versions.Parent!.FullName, "Launcher.ps1"))) return;

        try
        {
            if ((versions.Attributes & FileAttributes.ReparsePoint) != 0) return;
            StartupRegistration.MigrateSiblingRelease();
            foreach (var folder in versions.EnumerateDirectories())
            {
                if (!Version.TryParse(folder.Name, out var candidate) || candidate >= runningVersion ||
                    candidate.Build < 0 || candidate.Revision >= 0 ||
                    (folder.Attributes & FileAttributes.ReparsePoint) != 0) continue;

                var executable = new FileInfo(Path.Combine(folder.FullName, "NOVA_DESK.exe"));
                try
                {
                    if (executable.Exists && (executable.Attributes & FileAttributes.ReparsePoint) == 0)
                        executable.Delete();
                    foreach (var temporary in folder.EnumerateFiles("NOVA_DESK.exe~RF*.TMP"))
                    {
                        if ((temporary.Attributes & FileAttributes.ReparsePoint) == 0 &&
                            System.Text.RegularExpressions.Regex.IsMatch(temporary.Name,
                                @"\ANOVA_DESK\.exe~RF[0-9a-f]{7,8}\.TMP\z",
                                System.Text.RegularExpressions.RegexOptions.IgnoreCase))
                        {
                            try { temporary.Delete(); }
                            catch (IOException) { }
                            catch (UnauthorizedAccessException) { }
                        }
                    }
                    if (!folder.EnumerateFileSystemInfos().Any()) folder.Delete();
                }
                catch (IOException) { } // A running copy keeps its executable locked until it closes.
                catch (UnauthorizedAccessException) { }
            }
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        catch (System.Security.SecurityException) { }
    }
    internal static void Migrate()
    {
        var version = new FileInfo(Environment.ProcessPath!).Directory;
        if (version?.Parent?.Name != "versions" || !Version.TryParse(version.Name, out _)) return;
        var root = version.Parent.Parent!.FullName;
        var path = Path.Combine(root, "Launcher.ps1");
        var staged = Path.Combine(root, Guid.NewGuid() + ".tmp");
        try
        {
            if (!File.Exists(path)) return;
            var existing = File.ReadAllText(path);
            var check = existing.LastIndexOf("try { Update-App $current", StringComparison.Ordinal);
            var start = existing.LastIndexOf("Start-Process (Join-Path $current.FullName", StringComparison.Ordinal);
            if (check < 0 || start < 0 || !existing.Contains("jiwang0011/NOVA-DESK/releases") ||
                System.Text.RegularExpressions.Regex.IsMatch(existing, @"(?m)^# NOVA updater protocol (?:[6-9]|[1-9][0-9]+)\s*$")) return;
            using var payload = Assembly.GetExecutingAssembly().GetManifestResourceStream("NovaDesk.Launcher.ps1")!;
            using (var output = File.Create(staged)) payload.CopyTo(output);
            File.Replace(staged, path, path + ".pre-background-update.bak");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
        finally
        {
            try { File.Delete(staged); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
