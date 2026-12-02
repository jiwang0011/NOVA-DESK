using System.IO;
using System.Reflection;

namespace NovaDesk;

internal static class InstalledLauncher
{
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
                existing.Contains("# NOVA updater protocol 2")) return;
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
