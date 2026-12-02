using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;

public partial class StudioWindow
{
    void Wall(object o,RoutedEventArgs e){var d=new OpenFileDialog{Filter="壁纸|*.jpg;*.jpeg;*.png;*.bmp"};if(d.ShowDialog(this)==true)Run(()=>{desk.SetWall(d.FileName);model.Status="已导入并设置壁纸。";});}
    bool applyingPack;

    async void Pack(object sender, RoutedEventArgs e)
    {
        if (applyingPack) return;
        var button = (Button)sender;
        var theme = model.Theme;
        var wallpaper = model.Wallpaper;
        var assets = model.Assets;
        applyingPack = true;
        button.IsEnabled = false;
        button.Content = "正在应用…";
        model.Status = $"正在设置「{theme}」的壁纸…";
        bool wallpaperApplied = false;
        int changed = 0;
        var skipped = new List<string>();
        try
        {
            await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
            desk.SetWall(wallpaper, theme);
            wallpaperApplied = true;
            AppliedTheme.Text = "当前已应用 · " + theme;
            var entries = DeskState.Files()
                .Where(AppIcons.IsThemeTarget).ToArray();
            for (int index = 0; index < entries.Length; index++)
            {
                var path = entries[index];
                model.Status = $"壁纸已更新，正在处理桌面图标 {index + 1}/{entries.Length}…";
                await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.Background);
                try
                {
                    var id = desk.ShellMaps.GetValueOrDefault(path) ?? AppIcons.Resolve(path);
                    var icon = id == null ? null : Path.Combine(assets, id + ".ico");
                    if (File.Exists(icon) && AppIcons.Writable(path))
                    {
                        store.Apply(new[] { path }, icon);
                        desk.OriginalIcons.Remove(path);
                        changed++;
                    }
                    else
                    {
                        skipped.Add(Path.GetFileName(path));
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.COMException)
                {
                    skipped.Add(Path.GetFileName(path));
                    System.Diagnostics.Trace.WriteLine(ex);
                }
            }
            if (changed > 0) DesktopIconRefresh.Refresh();

            desk.Save();
            model.Status = entries.Length == 0
                ? "壁纸已更新。桌面上没有可自动更换的应用快捷方式。"
                : $"已应用「{theme}」壁纸和 {changed} 个桌面图标。"
                    + (skipped.Count == 0 ? "" : $" {skipped.Count} 项保留原图标。");
        }
        catch (Exception ex)
        {
            model.Status = wallpaperApplied
                ? $"壁纸已更新，已更换 {changed} 个图标。应用过程中出现问题：{ex.Message}"
                : $"无法更换壁纸：{ex.Message}";
        }
        finally
        {
            button.Content = "应用整套主题";
            button.IsEnabled = true;
            applyingPack = false;
        }
    }
    void RefreshDesktopIcons(object sender, RoutedEventArgs e) => Run(() =>
    {
        model.Status = DesktopIconRefresh.Refresh() ? "已刷新 Windows 桌面图标。" : "已通知 Windows 更新图标缓存。";
    });
    void Map(object o,RoutedEventArgs e){var d=new OpenFileDialog{Multiselect=true,DereferenceLinks=false,Title="选择在极简桌面中单独换图标的桌面文件",InitialDirectory=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)};if(d.ShowDialog(this)==true)Run(()=>{foreach(var p in d.FileNames)desk.Maps[p]=Path.GetFileName(model.Selected.Image);desk.Save();model.Status="已保存极简桌面中的文件外观。";});}
}
