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
partial class Board:Window{
 readonly DeskState state; readonly WrapPanel files=new(){HorizontalAlignment=HorizontalAlignment.Center};readonly StackPanel tasks=new();readonly TextBlock clock=new(){FontSize=66},day=new(){FontSize=18};readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
 FocusWindow focusWindow;Button focus=new();string query=""; bool foldersOnly;
 internal bool Rose => state.Theme=="FEEL THE WIND";
 Brush Glass=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(state.Theme switch{"FEEL THE WIND"=>"#D970425C","PLUSH WORLD"=>"#CE48506D","CARTOON WORLD"=>"#D03D5342","CYBER TECH"=>"#DC102F40","LUXURY SILVER"=>"#D2444C59","ALPINE LAKE"=>"#D02C5049","AURORA NIGHT"=>"#D0204645",_=>"#CF514564"}));
 public Board(DeskState s,int mode=0){Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/NOVA_DESK;component/ScrollChrome.xaml",UriKind.Relative)});
 clock.FontSize=mode switch{2=>148,4=>164,1=>90,_=>112};clock.FontWeight=FontWeights.Light;state=s;Title="NOVA · "+(mode==1?"效率工作台":"桌面");WindowStyle=WindowStyle.None;WindowState=WindowState.Maximized;Foreground=Brushes.White;
 string assets=ThemeLibrary.Assets(s.Theme);var img=File.Exists(s.Wall)?s.Wall:Path.Combine(assets,"Wallpaper.jpg"); if(!File.Exists(img))Background=Brushes.DarkSlateGray;else Background=new ImageBrush(ThemeLibrary.LoadImage(new Uri(img))){Stretch=Stretch.UniformToFill};
 var outer=new DockPanel{Margin=new Thickness(36,24,36,80)};Content=outer;Loaded+=(sender,args)=>new ModeDock(this,modeDesktop:true,rose:Rose).Show();
 var header=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,22,0,26)};DockPanel.SetDock(header,Dock.Top);outer.Children.Add(header);clock.HorizontalAlignment=HorizontalAlignment.Center;header.Children.Add(clock);day.HorizontalAlignment=HorizontalAlignment.Center;header.Children.Add(day);if(Rose && mode!=4)clock.Foreground=day.Foreground=Brushes.Black;
 var foot=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,16,0,0)};DockPanel.SetDock(foot,Dock.Bottom);outer.Children.Add(foot);var exit=Btn("退出  ·  Esc",()=>Close());foot.Children.Add(exit);var bin=Btn("回收站",RecycleBin.Open);var binImage=new Image{Width=32,Height=32};var binPanel=new StackPanel{Orientation=Orientation.Horizontal};binPanel.Children.Add(binImage);binPanel.Children.Add(new TextBlock{Text="回收站",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,0,0)});bin.Content=binPanel;foot.Children.Add(bin);string last=null;void UpdateBin(){var key=RecycleBin.Icon();if(last!=key){binImage.Source=File.Exists(Path.Combine(assets,key+".png"))?ThemeLibrary.LoadImage(new Uri(Path.Combine(assets,key+".png"))):null;last=key;}}UpdateBin();Activated+=(o,e)=>UpdateBin();focusWindow=new FocusWindow(Btn){Visibility=Visibility.Collapsed};DockPanel.SetDock(focusWindow,Dock.Bottom);outer.Children.Add(focusWindow);focus=Btn("专注与计时",()=>focusWindow.Visibility=focusWindow.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible);foot.Children.Add(focus);
 switch(mode)
 {
     case 0: BuildMinimalFiles(outer); break;
     case 1: BuildWorkbenchHome(outer,s); break;
     case 3: BuildMonitorHome(outer,header,assets); break;
     default: BuildClockHome(outer,header,foot,mode==4); break;
 } KeyDown+=(o,e)=>{if(e.Key==Key.Escape)Close();};timer.Tick+=(o,e)=>Tick();timer.Start();Closed+=(o,e)=>timer.Stop();Tick();}
 Button Btn(string name,Action click){var b=new Button{Content=name,Padding=new Thickness(10,7,10,7),Margin=new Thickness(3)};b.Foreground=Brushes.White;b.Background=Glass;var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(15));frame.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);content.SetValue(FrameworkElement.MarginProperty,new Thickness(8,5,8,5));frame.AppendChild(content);b.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};b.Click+=(o,e)=>{try{click();}catch(Exception ex){MessageBox.Show(ex.Message);}};return b;}
 Border Field(TextBox box){box.Background=Brushes.Transparent;box.Foreground=Brushes.White;box.CaretBrush=Brushes.White;box.BorderThickness=new Thickness(0);box.VerticalContentAlignment=VerticalAlignment.Center;return new Border{CornerRadius=new CornerRadius(16),Background=Glass,BorderBrush=new SolidColorBrush(Color.FromArgb(80,225,239,255)),BorderThickness=new Thickness(1),Padding=new Thickness(12,2,12,2),Child=box};}
 void Tick(){clock.Text=DateTime.Now.ToString("HH:mm");day.Text=DateTime.Now.ToString("M月d日  dddd",new System.Globalization.CultureInfo("zh-CN"));focus.Content=focusWindow?.Summary??"专注与计时";}
 void ShowTasks(){tasks.Children.Clear();foreach(var t in state.Tasks){var b=new CheckBox{Content=t,Foreground=Brushes.White,Margin=new Thickness(4,8,4,4)};b.Checked+=(o,e)=>{state.Tasks.Remove(t);state.Save();ShowTasks();};tasks.Children.Add(b);}}
 ImageSource Artwork(string path){if(state.OriginalIcons.Contains(path))return ModeDock.LoadIcon(path);var key=state.Maps.GetValueOrDefault(path)??state.ShellMaps.GetValueOrDefault(path)??AppIcons.Resolve(path);if(key!=null){var file=Path.Combine(ThemeLibrary.Assets(state.Theme),Path.GetFileNameWithoutExtension(key)+".png");if(File.Exists(file))return ThemeLibrary.LoadImage(new Uri(file));}return ModeDock.LoadIcon(path);} void ShowFiles(){files.Children.Clear();foreach(var path in DeskState.Files().Where(p=>(!foldersOnly || Directory.Exists(p)) && Path.GetFileName(p).Contains(query,StringComparison.OrdinalIgnoreCase)).OrderBy(p=>!Directory.Exists(p)).ThenBy(Path.GetFileName)){
 files.Children.Add(DesktopTile(path,()=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true})));} if (files.Children.Count == 0) files.Children.Add(new TextBlock{Text=foldersOnly?"桌面上暂无文件夹":"桌面上暂无项目",Margin=new Thickness(12)});}
 Button DesktopTile(string path, Action open, string label = null, WorkbenchLocation? location = null, bool useSystemFolder = false){var row=new StackPanel{Width=location.HasValue?double.NaN:80,HorizontalAlignment=HorizontalAlignment.Center};row.Children.Add(new Image{Width=50,Height=50,Source=useSystemFolder ? ModeDock.DefaultFolderIcon : location is { } kind ? WorkbenchArtwork.Get(state.Theme, kind) : Artwork(path)});row.Children.Add(new TextBlock{Text=label??Path.GetFileName(path),HorizontalAlignment=HorizontalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(1,4,1,0)});var btn=Btn("",open);btn.Width=location.HasValue?double.NaN:94;btn.Height=location.HasValue?82:94;btn.Padding=new Thickness(4);btn.Background=Glass;btn.Foreground=Brushes.White;btn.BorderThickness=new Thickness(0);btn.ToolTip=path??label;btn.Content=row;return btn;}
}















