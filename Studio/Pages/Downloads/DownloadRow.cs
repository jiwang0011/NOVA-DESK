using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;

public partial class StudioWindow
{
FrameworkElement ThemeRow(ThemeLibrary.Entry entry)
    {
        async void Click(object sender,RoutedEventArgs args){
            var action=(Button)sender;
            if(!ThemeLibrary.Installed(entry.Id)){
                action.IsEnabled=false;
                action.Content="正在下载…";
                try {
                    await ThemeLibrary.Download(entry.Id);
                    Packs.ItemsSource=AllThemes.Where(ThemeLibrary.Installed).ToArray();
                    Packs.SelectedItem=entry.Id;
                    DrawCards();
                } catch(Exception ex){MessageBox.Show(this,"下载失败："+ex.Message);action.Content="重新下载";action.IsEnabled=true;}
                return;
            }
            LocalPage(sender,args);
            Packs.SelectedItem=entry.Id;
            IconsPage(sender,args);
        }
        void Uninstall(object sender,RoutedEventArgs args)
        {
            if(entry.Id==desk.Theme || applyingPack || AllThemes.Count(ThemeLibrary.Installed)<=1){
                MessageBox.Show(this,"请先应用另一个主题，再卸载当前主题。");
                return;
            }
            if(MessageBox.Show(this,"卸载「"+entry.Title+"」？再次使用时需要重新下载。","卸载主题",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            Run(()=>{
                ThemeLibrary.Uninstall(entry.Id);
                var installedThemes=AllThemes.Where(ThemeLibrary.Installed).ToArray();
                Packs.ItemsSource=installedThemes;
                Packs.SelectedItem=installedThemes.Contains(desk.Theme)?desk.Theme:installedThemes.FirstOrDefault();
                DrawCards();
            });
        }
        bool installed=ThemeLibrary.Installed(entry.Id);
        var wallpaper=entry.Preview?.StartsWith("https://github.com/jiwang0011/NOVA-DESK/releases/download/",StringComparison.Ordinal)==true && !installed
            ? new BitmapImage(new Uri(entry.Preview)) : Pic(entry.Id,"Wallpaper.jpg");
        return DownloadRow.Create(entry.Title,installed,wallpaper,id=>Pic(entry.Id,id+".png"),(Style)FindResource("Glass"),Click,entry.Url==null?null:Uninstall);
    }
}