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
class DeskState{
 static string Root=>Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nova Desk","Workspace");
 static string Config=>Path.Combine(Root,"desktop.json");
 public string Theme{get;set;}="PLUSH WORLD";
 public int DesktopStyle{get;set;} public int Mode{get;set;} public int Accent{get;set;} public bool ClassicDock{get;set;} public HashSet<string> OriginalIcons{get;set;}=new(); public string Wall{get;set;}="";
 public NativeTaskbarStyle NativeTaskbar { get; set; }
 public string Original{get;set;}
 public string PreviousTheme{get;set;}
 public Dictionary<string,string> Maps{get;set;}=new();
 public List<string> Tasks{get;set;}=new();
 public Dictionary<string,string> ShellMaps{get;set;}=new(StringComparer.OrdinalIgnoreCase); public List<string> PinnedApps{get;set;}=new(); public string Note{get;set;}="";
 public static DeskState Load()=>File.Exists(Config)?JsonSerializer.Deserialize<DeskState>(File.ReadAllText(Config)):new();
 public void Save(){Directory.CreateDirectory(Root);File.WriteAllText(Config+".tmp",JsonSerializer.Serialize(this));File.Move(Config+".tmp",Config,true);}
 [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool GetWall(int action,int len,StringBuilder path,int flags);
 [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool PutWall(int action,int len,string path,int flags);
 public void SetWall(string source,string theme=null){
 var picture=new BitmapImage(new Uri(source));Directory.CreateDirectory(Root);
 string path=Path.Combine(Root,Guid.NewGuid()+".bmp");var bmp=new BmpBitmapEncoder();bmp.Frames.Add(BitmapFrame.Create(picture));using(var stream=File.Create(path))bmp.Save(stream);
 if(Original==null){var buffer=new StringBuilder(32768);if(!GetWall(115,buffer.Capacity,buffer,0))throw new IOException("无法读取原壁纸");Original=buffer.ToString();PreviousTheme=Theme;Save();}
 if(!PutWall(20,0,path,3))throw new IOException("Windows 未接受壁纸设置");Wall=path;if(theme!=null)Theme=theme;Save();}
 public void UndoWall(){if(Original==null)return;if(!PutWall(20,0,Original,3))throw new IOException("无法恢复壁纸");Wall=Original;Theme=PreviousTheme??Theme;Original=null;Save();}
 public static IEnumerable<string> Files()=>new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.CommonDesktopDirectory}.Select(Environment.GetFolderPath).Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).SelectMany(p => new DirectoryInfo(p).EnumerateFileSystemInfos("*", new EnumerationOptions
 {
     IgnoreInaccessible = true,
     AttributesToSkip = FileAttributes.Hidden
 })).Where(item => item is DirectoryInfo || (item.Attributes & FileAttributes.System) == 0)
 .Select(item => item.FullName).Distinct(StringComparer.OrdinalIgnoreCase);
}
class Board:Window{
 readonly DeskState state; readonly WrapPanel files=new(){HorizontalAlignment=HorizontalAlignment.Center};readonly StackPanel tasks=new();readonly TextBlock clock=new(){FontSize=66},day=new(){FontSize=18};readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
 FocusWindow focusWindow;Button focus=new();string query=""; bool foldersOnly;
 Brush Glass=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(state.Theme switch{"PLUSH WORLD"=>"#CE48506D","CARTOON WORLD"=>"#D03D5342","CYBER TECH"=>"#DC102F40","LUXURY SILVER"=>"#D2444C59","ALPINE LAKE"=>"#D02C5049","AURORA NIGHT"=>"#D0204645",_=>"#CF514564"}));
 public Board(DeskState s,int mode=0){Resources.MergedDictionaries.Add(new ResourceDictionary{Source=new Uri("/NOVA_DESK;component/ScrollChrome.xaml",UriKind.Relative)});
 clock.FontSize=mode switch{2=>148,4=>164,1=>90,_=>112};clock.FontWeight=FontWeights.Light;state=s;Title="NOVA · "+(mode==1?"效率工作台":"桌面");WindowStyle=WindowStyle.None;WindowState=WindowState.Maximized;Foreground=Brushes.White;
 string assets=ThemeLibrary.Assets(s.Theme);var img=File.Exists(s.Wall)?s.Wall:Path.Combine(assets,"Wallpaper.jpg"); Background=new ImageBrush(new BitmapImage(new Uri(img))){Stretch=Stretch.UniformToFill};
 bool orbitMonitor=s.Theme=="ORBIT BLOOM" && new[]{"Cpu","Gpu","Ram","Network"}.All(icon=>File.Exists(Path.Combine(assets,"Monitor",icon+".png"))); if(mode==3 && !orbitMonitor)Background=new ImageBrush(new BitmapImage(new Uri(Path.Combine(AppContext.BaseDirectory,"Themes","CYBER TECH","Monitor.png")))){Stretch=Stretch.UniformToFill};if(mode==4)Background=new SolidColorBrush(Color.FromRgb(13,18,30));var outer=new DockPanel{Margin=new Thickness(36,24,36,80)};Content=outer;Loaded+=(sender,args)=>new ModeDock(this).Show();
 var header=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,22,0,26)};DockPanel.SetDock(header,Dock.Top);outer.Children.Add(header);clock.HorizontalAlignment=HorizontalAlignment.Center;header.Children.Add(clock);day.HorizontalAlignment=HorizontalAlignment.Center;header.Children.Add(day);
 var foot=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center,Margin=new Thickness(0,16,0,0)};DockPanel.SetDock(foot,Dock.Bottom);outer.Children.Add(foot);var exit=Btn("退出  ·  Esc",()=>Close());foot.Children.Add(exit);var bin=Btn("回收站",RecycleBin.Open);var binImage=new Image{Width=32,Height=32};var binPanel=new StackPanel{Orientation=Orientation.Horizontal};binPanel.Children.Add(binImage);binPanel.Children.Add(new TextBlock{Text="回收站",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(4,0,0,0)});bin.Content=binPanel;foot.Children.Add(bin);string last=null;void UpdateBin(){var key=RecycleBin.Icon();if(last!=key){binImage.Source=new BitmapImage(new Uri(Path.Combine(assets,key+".png")));last=key;}}UpdateBin();Activated+=(o,e)=>UpdateBin();focusWindow=new FocusWindow(Btn){Visibility=Visibility.Collapsed};DockPanel.SetDock(focusWindow,Dock.Bottom);outer.Children.Add(focusWindow);focus=Btn("专注与计时",()=>focusWindow.Visibility=focusWindow.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible);foot.Children.Add(focus);
 var cols=new Grid();outer.Children.Add(cols);foreach(int weight in new[]{3,5,3})cols.ColumnDefinitions.Add(new(){Width=new GridLength(weight,GridUnitType.Star)});
 StackPanel Card(int col,string title){var panel=new StackPanel();panel.Children.Add(new TextBlock{Text=title,FontSize=20,Margin=new Thickness(0,0,0,16)});var border=new Border{CornerRadius=new CornerRadius(18),Background=Glass,Padding=new Thickness(18),Margin=new Thickness(7),Child=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};Grid.SetColumn(border,col);cols.Children.Add(border);return panel;}
 var left=Card(0,"今日待办");var input=new TextBox{Height=32};left.Children.Add(Field(input));left.Children.Add(Btn("添加待办",()=>{if(string.IsNullOrWhiteSpace(input.Text))return;s.Tasks.Add(input.Text.Trim());s.Save();input.Clear();ShowTasks();}));left.Children.Add(tasks);left.Children.Add(Month());ShowTasks();
 var mid=Card(1,"文件管理");if(mode==1)BuildWorkbench(mid);else{mid.Children.Add(files);ShowFiles();} var right=Card(2,"快速备忘");var note=new TextBox{Text=s.Note,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=160};note.Background=Brushes.Transparent;note.Foreground=Brushes.White;note.BorderThickness=new Thickness(0);note.Padding=new Thickness(12);right.Children.Add(new Border{CornerRadius=new CornerRadius(14),Background=Glass,Child=note});right.Children.Add(Btn("保存备忘",()=>{s.Note=note.Text;s.Save();}));
 if(mode!=1){cols.Children.Clear();outer.Children.Remove(cols);if(mode==0){mid.Children.Remove(files);BuildMinimalFiles(outer);}else if(mode==3){clock.FontSize=64;header.HorizontalAlignment=HorizontalAlignment.Right;outer.Children.Add(new PerformancePanel(orbitMonitor));}else{if(mode==4){foot.Children.Remove(focus);clock.Foreground=Brushes.LightSlateGray;}outer.Children.Remove(header);header.VerticalAlignment=VerticalAlignment.Center;outer.Children.Add(header);}} KeyDown+=(o,e)=>{if(e.Key==Key.Escape)Close();};timer.Tick+=(o,e)=>Tick();timer.Start();Closed+=(o,e)=>timer.Stop();Tick();}
 Button Btn(string name,Action click){var b=new Button{Content=name,Padding=new Thickness(10,7,10,7),Margin=new Thickness(3)};b.Foreground=Brushes.White;b.Background=Glass;var frame=new FrameworkElementFactory(typeof(Border));frame.SetValue(Border.CornerRadiusProperty,new CornerRadius(15));frame.SetBinding(Border.BackgroundProperty,new System.Windows.Data.Binding("Background"){RelativeSource=System.Windows.Data.RelativeSource.TemplatedParent});var content=new FrameworkElementFactory(typeof(ContentPresenter));content.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Center);content.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Center);content.SetValue(FrameworkElement.MarginProperty,new Thickness(8,5,8,5));frame.AppendChild(content);b.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};b.Click+=(o,e)=>{try{click();}catch(Exception ex){MessageBox.Show(ex.Message);}};return b;}
 Border Field(TextBox box){box.Background=Brushes.Transparent;box.Foreground=Brushes.White;box.CaretBrush=Brushes.White;box.BorderThickness=new Thickness(0);box.VerticalContentAlignment=VerticalAlignment.Center;return new Border{CornerRadius=new CornerRadius(16),Background=Glass,BorderBrush=new SolidColorBrush(Color.FromArgb(80,225,239,255)),BorderThickness=new Thickness(1),Padding=new Thickness(12,2,12,2),Child=box};}
 FrameworkElement Month(){var panel=new StackPanel{Margin=new Thickness(0,16,0,0)};var month=new DateTime(DateTime.Today.Year,DateTime.Today.Month,1);void Draw(){panel.Children.Clear();var nav=new DockPanel();nav.Children.Add(Btn("‹",()=>{month=month.AddMonths(-1);Draw();}));var next=Btn("›",()=>{month=month.AddMonths(1);Draw();});DockPanel.SetDock(next,Dock.Right);nav.Children.Add(next);nav.Children.Add(new TextBlock{Text=month.ToString("yyyy · MM"),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,FontSize=18});panel.Children.Add(nav);var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=7};panel.Children.Add(grid);foreach(char c in "一二三四五六日")grid.Children.Add(new TextBlock{Text=c.ToString(),HorizontalAlignment=HorizontalAlignment.Center,Opacity=.7});int skip=((int)month.DayOfWeek+6)%7;for(int i=0;i<skip;i++)grid.Children.Add(new Border());for(int d=1;d<=DateTime.DaysInMonth(month.Year,month.Month);d++){bool today=month.AddDays(d-1)==DateTime.Today;grid.Children.Add(new Border{CornerRadius=new CornerRadius(12),Margin=new Thickness(1,3,1,3),Background=today?Brushes.SteelBlue:Brushes.Transparent,Child=new TextBlock{Text=d.ToString(),HorizontalAlignment=HorizontalAlignment.Center}});}}Draw();return panel;}
 void BuildMinimalFiles(DockPanel outer)
 {
     var section = new DockPanel { MaxWidth = 780, VerticalAlignment = VerticalAlignment.Center };
     var tabs = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
     DockPanel.SetDock(tabs, Dock.Top);
     section.Children.Add(tabs);
     Button all = null, folders = null;
     void Show(bool onlyFolders)
     {
         foldersOnly = onlyFolders;
         all.Opacity = onlyFolders ? .65 : 1;
         folders.Opacity = onlyFolders ? 1 : .65;
         ShowFiles();
     }
     all = Btn("桌面项目", () => Show(false));
     folders = Btn("文件夹", () => Show(true));
     tabs.Children.Add(all);
     tabs.Children.Add(folders);
     section.Children.Add(new ScrollViewer { Content = files, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
     outer.Children.Add(section);
     Activated += (s, e) => Show(foldersOnly);
     Show(false);
 }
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
         tiles.Children.Add(DesktopTile(target, () => OpenFiles(target), name, useSystemFolder: true));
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
 void Refresh(){location.Text=current??"此电脑";list.Children.Clear();if(current==null){foreach(var drive in DriveInfo.GetDrives()){var root=drive.Name;var button=Btn(root+"   "+drive.DriveType,()=>{current=root;Refresh();});list.Children.Add(button);}return;}try{foreach(var path in Directory.EnumerateFileSystemEntries(current).Where(p=>(File.GetAttributes(p)&(FileAttributes.Hidden|FileAttributes.System))==0 && Path.GetFileName(p).Contains(search.Text,StringComparison.OrdinalIgnoreCase)).OrderByDescending(Directory.Exists).ThenBy(Path.GetFileName)){bool folder=Directory.Exists(path);var button=Btn("",()=>{if(folder){current=path;Refresh();}else Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}); var row=new StackPanel{Orientation=Orientation.Horizontal};row.Children.Add(new Image{Width=24,Height=24,Source=(folder || AppIcons.FolderTarget(path)!=null) ? ModeDock.DefaultFolderIcon : Artwork(path),Margin=new Thickness(0,0,9,0)});row.Children.Add(new TextBlock{Text=Path.GetFileName(path),TextTrimming=TextTrimming.CharacterEllipsis,VerticalAlignment=VerticalAlignment.Center});button.Content=row;button.HorizontalAlignment=HorizontalAlignment.Stretch;button.ToolTip=path;list.Children.Add(button);}if(list.Children.Count==0)list.Children.Add(new TextBlock{Text="没有匹配的文件",Margin=new Thickness(8)});}catch(Exception ex){list.Children.Add(new TextBlock{Text=ex.Message,TextWrapping=TextWrapping.Wrap});}}
 nav.Children.Add(Btn("此电脑",()=>{current=null;Refresh();}));nav.Children.Add(Btn("上一级",()=>{if(current!=null)current=Directory.GetParent(current)?.FullName;Refresh();}));nav.Children.Add(Btn("文档",()=>{current=Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);Refresh();}));nav.Children.Add(Btn("选文件夹",()=>{var dialog=new Microsoft.Win32.OpenFolderDialog();if(dialog.ShowDialog(this)==true){current=dialog.FolderName;Refresh();}}));panel.Children.Add(nav);panel.Children.Add(location);panel.Children.Add(Field(search));panel.Children.Add(list);search.TextChanged+=(s,e)=>Refresh();Refresh();}
 void Tick(){clock.Text=DateTime.Now.ToString("HH:mm");day.Text=DateTime.Now.ToString("M月d日  dddd",new System.Globalization.CultureInfo("zh-CN"));focus.Content=focusWindow?.Summary??"专注与计时";}
 void ShowTasks(){tasks.Children.Clear();foreach(var t in state.Tasks){var b=new CheckBox{Content=t,Foreground=Brushes.White,Margin=new Thickness(4,8,4,4)};b.Checked+=(o,e)=>{state.Tasks.Remove(t);state.Save();ShowTasks();};tasks.Children.Add(b);}}
 ImageSource Artwork(string path){if(state.OriginalIcons.Contains(path))return ModeDock.LoadIcon(path);var key=state.Maps.GetValueOrDefault(path)??state.ShellMaps.GetValueOrDefault(path)??AppIcons.Resolve(path);if(key!=null){var file=Path.Combine(ThemeLibrary.Assets(state.Theme),Path.GetFileNameWithoutExtension(key)+".png");if(File.Exists(file))return new BitmapImage(new Uri(file));}return ModeDock.LoadIcon(path);} void ShowFiles(){files.Children.Clear();foreach(var path in DeskState.Files().Where(p=>(!foldersOnly || Directory.Exists(p)) && Path.GetFileName(p).Contains(query,StringComparison.OrdinalIgnoreCase)).OrderBy(p=>!Directory.Exists(p)).ThenBy(Path.GetFileName)){
 files.Children.Add(DesktopTile(path,()=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true})));} if (files.Children.Count == 0) files.Children.Add(new TextBlock{Text=foldersOnly?"桌面上暂无文件夹":"桌面上暂无项目",Margin=new Thickness(12)});}
 Button DesktopTile(string path, Action open, string label = null, WorkbenchLocation? location = null, bool useSystemFolder = false){var row=new StackPanel{Width=location.HasValue?double.NaN:80,HorizontalAlignment=HorizontalAlignment.Center};row.Children.Add(new Image{Width=50,Height=50,Source=useSystemFolder ? ModeDock.DefaultFolderIcon : location is { } kind ? WorkbenchArtwork.Get(state.Theme, kind) : Artwork(path)});row.Children.Add(new TextBlock{Text=label??Path.GetFileName(path),HorizontalAlignment=HorizontalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis,Margin=new Thickness(1,4,1,0)});var btn=Btn("",open);btn.Width=location.HasValue?double.NaN:94;btn.Height=location.HasValue?82:94;btn.Padding=new Thickness(4);btn.Background=Glass;btn.Foreground=Brushes.White;btn.BorderThickness=new Thickness(0);btn.ToolTip=path??label;btn.Content=row;return btn;}
}















