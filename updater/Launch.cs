using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

internal static class Launch
{
    [STAThread]
    private static int Main()
    {
        try
        {
            string directory = AppDomain.CurrentDomain.BaseDirectory;
            string script = Path.Combine(directory, "Launcher.ps1");
            string system = Environment.GetFolderPath(Environment.SpecialFolder.System);
            var info = new ProcessStartInfo
            {
                FileName = Path.Combine(system, @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \"" + script + "\"",
                WorkingDirectory = directory,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using (var process = Process.Start(info))
            {
                process.WaitForExit();
                return process.ExitCode;
            }
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, "NOVA DESK", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
