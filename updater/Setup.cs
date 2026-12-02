using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

internal static class Setup
{
    private const string AppName = "NOVA DESK";
    private static readonly string[] Payload = { "NOVA_DESK.exe", "Launcher.ps1", "nova-update.json", "NovaDesk.ico", "NovaDeskLaunch.exe" };

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var window = new Form())
        using (var iconStream = Assembly.GetExecutingAssembly().GetManifestResourceStream("NovaDesk.ico"))
        using (var icon = new Icon(iconStream))
        {
            window.Text = "安装 NOVA DESK";
            window.Icon = icon;
            window.Font = new Font("Microsoft YaHei UI", 9F);
            window.StartPosition = FormStartPosition.CenterScreen;
            window.ClientSize = new Size(560, 225);
            window.FormBorderStyle = FormBorderStyle.FixedDialog;
            window.MaximizeBox = false;
            window.MinimizeBox = false;

            var label = new Label { Text = "安装目录", AutoSize = true, Location = new Point(22, 22) };
            var path = new TextBox
            {
                Location = new Point(22, 50), Width = 420,
                Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName)
            };
            var browse = new Button { Text = "浏览…", Location = new Point(455, 49), Size = new Size(82, 27) };
            var desktop = new CheckBox { Text = "创建桌面快捷方式", Location = new Point(22, 94), AutoSize = true, Checked = true };
            var note = new Label { Text = "也可从开始菜单打开 NOVA DESK，启动时会检查更新。", AutoSize = true, Location = new Point(22, 128) };
            var install = new Button { Text = "安装", Location = new Point(359, 173), Size = new Size(84, 32) };
            var cancel = new Button { Text = "取消", Location = new Point(453, 173), Size = new Size(84, 32), DialogResult = DialogResult.Cancel };

            browse.Click += (sender, args) =>
            {
                using (var picker = new FolderBrowserDialog())
                {
                    picker.Description = "选择安装 NOVA DESK 的目录";
                    picker.SelectedPath = path.Text;
                    if (picker.ShowDialog(window) == DialogResult.OK)
                        path.Text = picker.SelectedPath;
                }
            };
            install.Click += (sender, args) =>
            {
                string directory = path.Text.Trim();
                try
                {
                    if (directory.Length < 3 || !Path.IsPathRooted(directory) ||
                        (directory[1] == ':' && directory[2] != '\\'))
                        throw new ArgumentException("请输入完整的安装路径，例如 D:\\Apps\\NOVA DESK。");
                    directory = Path.GetFullPath(directory);
                    if (string.Equals(directory.TrimEnd('\\'), Path.GetPathRoot(directory).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
                        throw new ArgumentException("请在驱动器下选择一个文件夹。");
                    window.UseWaitCursor = true;
                    Install(directory, desktop.Checked);
                    MessageBox.Show(window, "安装完成。\r\n\r\n实际安装目录：\r\n" + directory, window.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                    window.Close();
                }
                catch (Exception error)
                {
                    MessageBox.Show(window, error.Message, window.Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    window.UseWaitCursor = false;
                }
            };

            window.Controls.AddRange(new Control[] { label, path, browse, desktop, note, install, cancel });
            window.AcceptButton = install;
            window.CancelButton = cancel;
            Application.Run(window);
        }
    }

    private static void Install(string directory, bool desktopShortcut)
    {
        string staging = Path.Combine(Path.GetTempPath(), "NovaDeskSetup-" + Guid.NewGuid());
        try
        {
            Directory.CreateDirectory(staging);
            foreach (string name in Payload)
            {
                using (var source = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
                using (var destination = File.Create(Path.Combine(staging, name)))
                    source.CopyTo(destination);
            }
            var info = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"WindowsPowerShell\v1.0\powershell.exe"),
                Arguments = "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(staging, "Launcher.ps1") + "\" -Install",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            info.EnvironmentVariables["NOVA_DESK_SETUP_PATH"] = directory;
            info.EnvironmentVariables["NOVA_DESK_SETUP_DESKTOP"] = desktopShortcut ? "1" : "0";
            using (var process = Process.Start(info))
            {
                process.WaitForExit();
                if (process.ExitCode != 0)
                    throw new InvalidOperationException("安装未完成。请关闭正在运行的 NOVA DESK，再检查安装目录是否可写。");
            }
        }
        finally
        {
            try { Directory.Delete(staging, true); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
