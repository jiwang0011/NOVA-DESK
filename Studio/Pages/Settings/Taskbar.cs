using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;

public partial class StudioWindow
{
    void SettingsMenu(object sender,RoutedEventArgs e)
    {
        StudioSettingsMenu.Open(this,(Button)sender,(Style)FindResource("Glass"),
            StartupRegistration.Enabled, enabled=>Run(()=>StartupRegistration.Set(enabled)),
            desk.NativeTaskbar.ToString(), style=>ApplyTaskbar(Enum.Parse<NativeTaskbarStyle>(style)));
    }
    ShellTrim taskbarTrim;

    void RefreshTaskbarTrim()
    {
        taskbarTrim?.Close();
        taskbarTrim = null;
        if (board == null && desk.NativeTaskbar is NativeTaskbarStyle.Satin or NativeTaskbarStyle.Graphite)
        {
            taskbarTrim = new ShellTrim(desk.NativeTaskbar);
            taskbarTrim.Show();
        }
    }

    bool changingTaskbar;
    async Task ApplyTaskbar(NativeTaskbarStyle style)
    {
        if (changingTaskbar) return;
        changingTaskbar = true;
        try
        {
            await BundledTaskbar.ApplyAsync(style);
            desk.NativeTaskbar = style;
            RefreshTaskbarTrim();
            desk.Save();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "普通桌面任务栏");
        }
        finally
        {
            changingTaskbar = false;
        }
    }
}
