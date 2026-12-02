using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;

public partial class StudioWindow
{
    void SettingsMenu(object sender,RoutedEventArgs e){var panel=new StackPanel();var popup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=(Button)sender,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true,Child=new Border{Child=panel,Padding=new Thickness(10),CornerRadius=new CornerRadius(14),Background=System.Windows.Media.Brushes.DarkSlateGray}};var auto=new CheckBox{Content="登录 Windows 时启动",Foreground=System.Windows.Media.Brushes.White,Margin=new Thickness(8),IsChecked=StartupRegistration.Enabled};auto.Click+=(s,a)=>Run(()=>StartupRegistration.Set(auto.IsChecked==true));panel.Children.Add(auto);
        panel.Children.Add(new TextBlock
        {
            Text = "普通桌面任务栏",
            Foreground = System.Windows.Media.Brushes.LightBlue,
            Margin = new Thickness(8, 12, 8, 5)
        });
        foreach (var (style, label) in new[]
        {
            (NativeTaskbarStyle.System, "系统原貌"),
            (NativeTaskbarStyle.Clear, "清透"),
            (NativeTaskbarStyle.Satin, "暖银缎面"),
            (NativeTaskbarStyle.Graphite, "石墨磨砂")
        })
        {
            var option = new Button
            {
                Content = (desk.NativeTaskbar == style ? "✓  " : "") + label,
                Style = (Style)FindResource("Glass"),
                Margin = new Thickness(0, 3, 0, 0)
            };
            option.Click += async (s, a) =>
            {
                popup.IsOpen = false;
                await ApplyTaskbar(style);
            };
            panel.Children.Add(option);
        }
        popup.IsOpen = true;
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
