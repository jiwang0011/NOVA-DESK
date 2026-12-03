using System.IO;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace NovaDesk;

partial class Board
{
 void BuildWorkbench(StackPanel panel){
 var tabs=new WrapPanel();var body=new StackPanel();panel.Children.Add(tabs);panel.Children.Add(body);
 void Apps(){body.Children.Clear();var tiles=new WrapPanel();body.Children.Add(tiles);foreach(var p in DeskState.Files().Where(p=>new[]{".lnk",".url",".exe"}.Contains(Path.GetExtension(p),StringComparer.OrdinalIgnoreCase)).Concat(state.PinnedApps).Distinct(StringComparer.OrdinalIgnoreCase)){var item=Btn(Path.GetFileNameWithoutExtension(p),()=>Process.Start(new ProcessStartInfo(p){UseShellExecute=true}));item.ToolTip=p;var tile=new StackPanel();tile.Children.Add(new Image{Height=44,Width=44,Source=Artwork(p)});tile.Children.Add(new TextBlock{Text=Path.GetFileNameWithoutExtension(p),TextTrimming=TextTrimming.CharacterEllipsis,TextAlignment=TextAlignment.Center,Width=92});item.Content=tile;item.Width=108;item.Height=85;tiles.Children.Add(item);}
 body.Children.Add(Btn("＋ 从正在运行的应用添加",()=>{var menu=new ContextMenu();foreach(var process in Process.GetProcesses()){using(process){try{if(process.MainWindowHandle==IntPtr.Zero||string.IsNullOrWhiteSpace(process.MainWindowTitle))continue;string path=process.MainModule?.FileName;if(string.IsNullOrEmpty(path))continue;var item=new MenuItem{Header=process.MainWindowTitle};item.Click+=(o,e)=>{if(!state.PinnedApps.Contains(path,StringComparer.OrdinalIgnoreCase)){state.PinnedApps.Add(path);state.Save();}Apps();};menu.Items.Add(item);}catch(System.ComponentModel.Win32Exception){}catch(InvalidOperationException){}}}menu.PlacementTarget=body;menu.IsOpen=true;}));
 foreach(var p in state.PinnedApps.ToArray())body.Children.Add(Btn("移除固定 · "+Path.GetFileNameWithoutExtension(p),()=>{state.PinnedApps.Remove(p);state.Save();Apps();}));
 }
 void OpenFiles(string path = null)
 {
     body.Children.Clear();
     BuildBrowser(body, path);
 }
 void DesktopFolders()
 {
     body.Children.Clear();
     var locations = new System.Windows.Controls.Primitives.UniformGrid { Rows = 1, Margin = new Thickness(0, 0, 0, 14) };
     body.Children.Add(new TextBlock { Text = "常用位置", FontSize = 14, Margin = new Thickness(4, 6, 0, 5) });
     body.Children.Add(locations);
     foreach (var (label, path, icon) in new[]
     {
         ("桌面", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), WorkbenchLocation.Desktop),
         ("文档", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), WorkbenchLocation.Documents),
         ("图片", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), WorkbenchLocation.Pictures),
         ("视频", Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), WorkbenchLocation.Video)
     })
     {
         if (Directory.Exists(path))
             locations.Children.Add(DesktopTile(path, () => OpenFiles(path), label, icon));
     }
     locations.Children.Add(DesktopTile(null, () => OpenFiles(), "此电脑", WorkbenchLocation.Computer));

     body.Children.Add(new TextBlock { Text = "桌面文件夹", FontSize = 14, Margin = new Thickness(4, 6, 0, 5) });
     var tiles = new WrapPanel();
     body.Children.Add(tiles);
     foreach (var path in DeskState.Files().OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase))
     {
         var target = AppIcons.FolderTarget(path);
         if (target == null) continue;
         var name = Directory.Exists(path) ? Path.GetFileName(path) : Path.GetFileNameWithoutExtension(path);
         tiles.Children.Add(DesktopTile(target, () => OpenFiles(target), name, useSystemFolder: !Rose));
     }
     if (tiles.Children.Count == 0)
         body.Children.Add(new TextBlock { Text = "当前桌面没有文件夹或文件夹快捷方式", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4, 7, 0, 0) });
 }
 tabs.Children.Add(Btn("文件夹", DesktopFolders));
 tabs.Children.Add(Btn("桌面应用", Apps));
 tabs.Children.Add(Btn("此电脑", () => OpenFiles()));
 DesktopFolders();
 }
 void BuildBrowser(StackPanel panel, string initialPath = null){string current=initialPath;var nav=new WrapPanel();var location=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(4,8,4,8)};var search=new TextBox{Height=30,ToolTip="筛选当前文件夹"};var list=new StackPanel();
 void Refresh(){location.Text=current??"此电脑";list.Children.Clear();if(current==null){foreach(var drive in DriveInfo.GetDrives()){var root=drive.Name;var button=Btn(root+"   "+drive.DriveType,()=>{current=root;Refresh();});list.Children.Add(button);}return;}try{foreach(var path in Directory.EnumerateFileSystemEntries(current).Where(p=>(File.GetAttributes(p)&(FileAttributes.Hidden|(Directory.Exists(p)?0:FileAttributes.System)))==0 && Path.GetFileName(p).Contains(search.Text,StringComparison.OrdinalIgnoreCase)).OrderByDescending(Directory.Exists).ThenBy(Path.GetFileName)){var folder=AppIcons.FolderTarget(path);var button=Btn("",()=>{if(folder!=null){current=folder;Refresh();}else Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}); var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(new Image{Width=24,Height=24,Source=(folder!=null) ? ModeDock.DefaultFolderIcon : Artwork(path),Margin=new Thickness(0,0,9,0)});row.Children.Add(new TextBlock{Text=Path.GetFileName(path),TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});button.Content=row;button.HorizontalAlignment=HorizontalAlignment.Stretch;button.ToolTip=path;list.Children.Add(button);}if(list.Children.Count==0)list.Children.Add(new TextBlock{Text="没有匹配的文件",Margin=new Thickness(8)});}catch(Exception ex){list.Children.Add(new TextBlock{Text=ex.Message,TextWrapping=TextWrapping.Wrap});}}
 nav.Children.Add(Btn("此电脑",()=>{current=null;Refresh();}));nav.Children.Add(Btn("上一级",()=>{if(current!=null)current=Directory.GetParent(current)?.FullName;Refresh();}));nav.Children.Add(Btn("文档",()=>{current=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);Refresh();}));nav.Children.Add(Btn("选文件夹",()=>{var dialog=new Microsoft.Win32.OpenFolderDialog();if(dialog.ShowDialog(this)==true){current=dialog.FolderName;Refresh();}}));panel.Children.Add(nav);panel.Children.Add(location);panel.Children.Add(Field(search));panel.Children.Add(list);search.TextChanged+=(s,e)=>Refresh();Refresh();}
}
