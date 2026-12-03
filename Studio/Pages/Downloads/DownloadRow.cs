using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;

public partial class StudioWindow
{
    readonly HashSet<string> removingThemes=new();
    FrameworkElement ThemeRow(ThemeLibrary.Entry entry)
    {
        async void Click(object sender,RoutedEventArgs args){
            if(removingThemes.Contains(entry.Id))return;
            var action=(Button)sender;
            if(!ThemeLibrary.Installed(entry.Id)){
                action.IsEnabled=false;
                action.Content="正在下载…";
                try {
                    await ThemeLibrary.Download(entry.Id);
                    Packs.ItemsSource=AllThemes.Where(ThemeLibrary.Installed).ToArray();
                    Packs.SelectedItem=entry.Id;
                    DrawCards(true);
                } catch(Exception ex){MessageBox.Show(this,"下载失败："+ex.Message);action.Content="重新下载";action.IsEnabled=true;}
                return;
            }
            LocalPage(sender,args);
            Packs.SelectedItem=entry.Id;
            IconsPage(sender,args);
        }
        async void Uninstall(object sender,RoutedEventArgs args)
        {
            if(applyingPack){
                MessageBox.Show(this,"请先应用另一个主题，再卸载当前主题。");
                return;
            }
            if(MessageBox.Show(this,"卸载「"+entry.Title+"」？再次使用时需要重新下载。","卸载主题",MessageBoxButton.YesNo)!=MessageBoxResult.Yes)return;
            if(!removingThemes.Add(entry.Id))return;
            var remove=(Button)sender;
            remove.Content="正在卸载…";
            remove.IsEnabled=false;
            try{
                if(entry.Id==desk.Theme){board?.Close();desk.Theme="";desk.Save();AppliedTheme.Text="当前无主题";} if(Packs.SelectedItem as string==entry.Id){Packs.SelectedItem=null;model.Theme="";model.Selected=null;DesktopIcons.Children.Clear();}
                WorkbenchArtwork.Release(entry.Id);
                await Task.Run(()=>ThemeLibrary.Uninstall(entry.Id));
            }catch(Exception ex){MessageBox.Show(this,"卸载未完成："+ex.Message);}
            finally{
                removingThemes.Remove(entry.Id);
                var available=AllThemes.Where(ThemeLibrary.Installed).ToArray();
                Packs.ItemsSource=available;
                Packs.SelectedItem=available.Contains(desk.Theme)?desk.Theme:available.FirstOrDefault();
                DrawCards(true);
            }
        }
        bool installed=ThemeLibrary.Installed(entry.Id);
        var wallpaper=Pic(entry.Id,"Wallpaper.jpg");
        if(wallpaper==null && entry.Preview?.StartsWith("https://github.com/jiwang0011/NOVA-DESK/releases/download/",StringComparison.Ordinal)==true)
            wallpaper=new BitmapImage(new Uri(entry.Preview));
        return DownloadRow.Create(entry.Title,installed,wallpaper,id=>Pic(entry.Id,id+".png"),(Style)FindResource("Glass"),Click,entry.Url==null?null:Uninstall);
    }
}