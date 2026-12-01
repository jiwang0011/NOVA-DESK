using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace NovaDesk;

enum NativeTaskbarStyle { System, Clear, Satin, Graphite }

static class BundledTaskbar
{
    static string Executable => Path.Combine(AppContext.BaseDirectory, "Vendor", "TranslucentTB", "TranslucentTB.exe");

    public static async Task ApplyAsync(NativeTaskbarStyle style)
    {
        var window = TrayWindow();
        var runningExecutable = BundledExecutable(window);
        if (style == NativeTaskbarStyle.System && runningExecutable == null)
            return;
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000) ||
            RuntimeInformation.OSArchitecture != Architecture.X64)
            throw new InvalidOperationException("内置任务栏效果适用于 Windows 11 x64。");

        if (window != IntPtr.Zero && runningExecutable == null)
            throw new InvalidOperationException("独立版 TranslucentTB 正在运行。退出该版本后即可用 NOVA 控制任务栏。");
        if (style == NativeTaskbarStyle.System)
        {
            if (!PostMessage(window, 0x0010, IntPtr.Zero, IntPtr.Zero))
                throw new Win32Exception();
            for (int i = 0; i < 40; i++)
            {
                await Task.Delay(100);
                if (TrayWindow() != window)
                    return;
            }
            throw new IOException("内置任务栏组件未能及时关闭。");
        }

        var appearance = new
        {
            accent = style == NativeTaskbarStyle.Satin ? "acrylic" : "clear",
            color = style switch
            {
                NativeTaskbarStyle.Satin => "#A599877D",
                NativeTaskbarStyle.Graphite => "#222830DC",
                _ => "#00000000"
            },
            show_line = false
        };
        var disabled = new { enabled = false };
        var config = Path.Combine(Path.GetDirectoryName(runningExecutable ?? Executable)!, "settings.json");
        var temp = config + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(new
            {
                desktop_appearance = appearance,
                visible_window_appearance = disabled,
                maximized_window_appearance = disabled,
                start_opened_appearance = disabled,
                search_opened_appearance = disabled,
                task_view_opened_appearance = disabled,
                battery_saver_appearance = disabled,
                hide_tray = true,
                disable_saving = true
            }));
            File.Move(temp, config, true);
        }
        finally
        {
            File.Delete(temp);
        }

        if (window != IntPtr.Zero)
            return;

        using var process = Process.Start(new ProcessStartInfo(Executable)
        {
            WorkingDirectory = Path.GetDirectoryName(Executable)!,
            UseShellExecute = false
        }) ?? throw new IOException("无法启动内置任务栏组件。");
        for (int i = 0; i < 60; i++)
        {
            await Task.Delay(100);
            window = TrayWindow();
            if (window != IntPtr.Zero && BundledExecutable(window) != null)
                return;
            if (process.HasExited)
                throw new IOException($"内置任务栏组件已退出（0x{process.ExitCode:X8}）。");
        }
        throw new IOException("内置任务栏组件启动超时。");
    }

    static IntPtr TrayWindow() => FindWindow("TrayWindow", "TranslucentTB");

    static string BundledExecutable(IntPtr window)
    {
        if (window == IntPtr.Zero) return null;
        GetWindowThreadProcessId(window, out int processId);
        try
        {
            using var process = Process.GetProcessById(processId);
            var path = process.MainModule?.FileName;
            if (string.Equals(path, Executable, StringComparison.OrdinalIgnoreCase)) return path;
            if (path == null) return null;

            // Previous single-file builds extract to a sibling directory under the NOVA bundle cache.
            var bundleRoot = Directory.GetParent(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
            if (!string.Equals(bundleRoot?.Name, "NOVA_DESK", StringComparison.OrdinalIgnoreCase)) return null;
            var relative = Path.GetRelativePath(bundleRoot.FullName, path).Split(Path.DirectorySeparatorChar);
            if (relative.Length != 4 || relative[0] == ".." ||
                !string.Equals(Path.Combine(relative[1], relative[2], relative[3]),
                    Path.Combine("Vendor", "TranslucentTB", "TranslucentTB.exe"), StringComparison.OrdinalIgnoreCase)) return null;
            return File.ReadAllBytes(path).AsSpan().SequenceEqual(File.ReadAllBytes(Executable)) ? path : null;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr FindWindow(string className, string title);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);
}
