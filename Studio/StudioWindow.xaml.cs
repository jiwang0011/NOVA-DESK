using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;
record Art(string Name,string Image,string Icon){public string Label=>Name switch{"Vivado"=>"逻辑工坊","GLAccel"=>"疾速梨","StockView"=>"行情观察","DevCpp"=>"代码终端","Digital"=>"数字电路","CreativeApp"=>"声音控制台","RedNote"=>"红色手记","LittleNightmares"=>"雨衣旅人","LayersOfFear"=>"画中迷境","Kingdom"=>"双冠王国","WallpaperEngine"=>"风景放映机",_=>Name};}
class StudioModel:INotifyPropertyChanged{
    public event PropertyChangedEventHandler PropertyChanged;
    public string Theme{get;set;}="PLUSH WORLD"; public string Assets=>ThemeLibrary.Assets(Theme);
    public string Wallpaper=>Path.Combine(Assets,"Wallpaper.jpg");
    public Art[] Icons=>Directory.GetFiles(Assets,"*.ico").Where(p=>AppIcons.Names.Contains(Path.GetFileNameWithoutExtension(p)) || Path.GetFileNameWithoutExtension(p) == "Folder" || Path.GetFileNameWithoutExtension(p).StartsWith("Recycle") || (Theme=="PLUSH WORLD" && "Downloads RecycleEmpty RecycleFull Browser Computer Music Controller Pictures Cloud Mail Video".Split().Contains(Path.GetFileNameWithoutExtension(p)))).OrderBy(p=>Array.IndexOf(AppIcons.Names,Path.GetFileNameWithoutExtension(p))<0?1:0).ThenBy(p=>p).Select(p=>new Art(Path.GetFileNameWithoutExtension(p),Path.ChangeExtension(p,".png"),p)).ToArray();    public Art Selected{get;set;}
    string status="应用整套主题会更换壁纸和应用快捷方式图标。文件夹可通过「替换桌面图标」单独设置。";
    public string Status{get=>status;set{status=value;PropertyChanged?.Invoke(this,new(nameof(Status)));}}
    public StudioModel(){Selected=Icons[0];}
}
public partial class StudioWindow:Window{
    readonly StudioModel model=new();
    readonly IconStore store=new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nova Desk","IconStore"));
    readonly DeskState desk=DeskState.Load(); public StudioWindow(){InitializeComponent();Closed+=(s,e)=>taskbarTrim?.Close();Loaded+=async(s,e)=>{AppliedTheme.Text="当前已应用 · "+desk.Theme;try{StartupRegistration.MigrateSiblingRelease();}catch(UnauthorizedAccessException){}modeIndex=Math.Clamp(desk.Mode,0,4);Modes.Content=new[]{"极简桌面","效率工作台","学习专注","星环监控","夜间时钟"}[modeIndex]+"  ⌄";if(desk.NativeTaskbar!=NativeTaskbarStyle.System) await ApplyTaskbar(desk.NativeTaskbar);};DataContext=model;Packs.ItemsSource=AllThemes.Where(ThemeLibrary.Installed).ToArray();Scenery.Source=Pic("CYBER TECH","Monitor.png");Packs.SelectedItem=ThemeLibrary.Installed(desk.Theme)?desk.Theme:AllThemes[0]; if(store.Pending)model.Status="已有一批图标备份可恢复。";} void Switch(object o,SelectionChangedEventArgs e){if(Packs.SelectedItem is not string name)return;model.Theme=name;DrawCards();model.Selected=model.Icons[0];DataContext=null;DataContext=model;DesktopIcons.Children.Clear();var bin=RecycleBin.Icon();foreach(var a in model.Icons.Where(a=>a.Name==bin || a.Name=="Folder").Concat(model.Icons.Where(a=>a.Name!=bin && a.Name!="Folder").Take(10)))DesktopIcons.Children.Add(new Image{Source=new BitmapImage(new Uri(a.Image)),Margin=new Thickness(3),ToolTip=a.Name==bin?"回收站":a.Name});if(store.Pending)model.Status="已有一批图标备份可恢复。";}
    static string[] AllThemes=>ThemeLibrary.Catalog.Select(x=>x.Id).ToArray();
    void Minimize(object s,RoutedEventArgs e)=>WindowState=WindowState.Minimized; void Maximize(object s,RoutedEventArgs e)=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;void CloseApp(object s,RoutedEventArgs e)=>Close();void DragHeader(object s,System.Windows.Input.MouseButtonEventArgs e){if(e.Handled)return;if(e.ClickCount==2)Maximize(s,e);else DragMove();}
    static BitmapImage Pic(string pack,string file)
    {
        var local=Path.Combine(ThemeLibrary.Assets(pack),file);
        if(!File.Exists(local)) local=Path.Combine(AppContext.BaseDirectory,"Themes",pack,file);
        return new BitmapImage(File.Exists(local)?new Uri(local):new Uri("https://raw.githubusercontent.com/jiwang0011/NOVA-DESK/main/Themes/"+Uri.EscapeDataString(pack)+"/"+file));
    }
    void LocalPage(object sender,RoutedEventArgs e)
    {
        bool open = Market.Visibility == Visibility.Visible || sender != LibraryTab;
        Market.Visibility=open?Visibility.Collapsed:Visibility.Visible;
        StorePage.Visibility=LocalTools.Visibility=open?Visibility.Visible:Visibility.Collapsed;
        StudioPage.Visibility=Visibility.Collapsed;
        LibraryTab.Content=open?"主题下载":"本地";
        DrawCards();
    }
    void IconsPage(object sender,RoutedEventArgs e)
    {
        StudioPage.Visibility=Visibility.Visible;
        StorePage.Visibility=Visibility.Collapsed;
    }

    int first;
    void Prev(object o,RoutedEventArgs e){first=(first+Packs.Items.Count-1)%Packs.Items.Count;DrawCards();}
    void Next(object o,RoutedEventArgs e){first=(first+1)%Packs.Items.Count;DrawCards();}
    void DrawCards(){
      var packs=Packs.ItemsSource.Cast<string>().ToArray();MarketRows.Children.Clear(); foreach(var entry in ThemeLibrary.Catalog.OrderByDescending(x=>x.Url!=null)) MarketRows.Children.Add(ThemeRow(entry));Gallery.Children.Clear();for(int i=0;i<3;i++){string pack=packs[(first+i)%packs.Length];var surface=new Grid{ClipToBounds=true};
surface.Background=new System.Windows.Media.ImageBrush(Pic(pack,"Wallpaper.jpg")){Stretch=System.Windows.Media.Stretch.UniformToFill,AlignmentX=System.Windows.Media.AlignmentX.Right};
var symbols=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Width=i==0?98:66,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(14)};foreach(var symbol in new[]{"RecycleEmpty","WPS","Chrome","Feishu"})symbols.Children.Add(new Image{Source=Pic(pack,symbol+".png"),Height=i==0?43:28,Margin=new Thickness(2)});surface.Children.Add(symbols);var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(i==0?30:18,0,12,i==0?30:16)};
var title=ThemeLibrary.Catalog.First(x=>x.Id==pack).Title;
labels.Children.Add(new TextBlock{Text=pack,FontSize=i==0?15:11,FontFamily=new System.Windows.Media.FontFamily("Bahnschrift"),Foreground=System.Windows.Media.Brushes.LightCyan});
labels.Children.Add(new TextBlock{Text=title,FontSize=i==0?42:24,FontWeight=FontWeights.Light,Foreground=System.Windows.Media.Brushes.White});
surface.Children.Add(new Border{Background=new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Colors.Transparent,System.Windows.Media.Color.FromArgb(220,10,23,40),90),Height=i==0?165:90,VerticalAlignment=VerticalAlignment.Bottom});surface.Children.Add(labels);
var card=new Button{Content=surface,Padding=new Thickness(0),Margin=new Thickness(5),ToolTip="查看"+title,Cursor=System.Windows.Input.Cursors.Hand};
var frame=new FrameworkElementFactory(typeof(ContentPresenter));frame.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Stretch);frame.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Stretch);card.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};
surface.SizeChanged+=(s,e)=>surface.Clip=new System.Windows.Media.RectangleGeometry(new Rect(e.NewSize),16,16);
card.Click+=(s,e)=>{Packs.SelectedItem=pack;IconsPage(s,e);};Grid.SetColumn(card,i==0?0:1);Grid.SetRow(card,i==2?1:0);Grid.SetRowSpan(card,i==0?2:1);Gallery.Children.Add(card);}
    }    FrameworkElement ThemeRow(ThemeLibrary.Entry entry)
    {
        var row=new DockPanel();
        var preview=new Grid {Width=236,Height=124,ClipToBounds=true};
        preview.Children.Add(new Image {Source=Pic(entry.Id,"Wallpaper.jpg"),Stretch=System.Windows.Media.Stretch.UniformToFill});
        var icons=new System.Windows.Controls.Primitives.UniformGrid {Rows=2,Columns=2,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(8)};
        foreach(var id in new[]{"RecycleEmpty","WPS","Chrome","Feishu"})
            icons.Children.Add(new Image {Width=28,Height=28,Margin=new Thickness(2),Source=Pic(entry.Id,id+".png")});
        preview.Children.Add(icons);
        DockPanel.SetDock(preview,Dock.Left);
        row.Children.Add(preview);
        bool installed=ThemeLibrary.Installed(entry.Id);
        var action=new Button {Content=installed?"在本地查看":"下载主题",Style=(Style)FindResource("Glass"),VerticalAlignment=VerticalAlignment.Center};
        action.Click+=async (sender,args)=>{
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
        };
        DockPanel.SetDock(action,Dock.Right);
        row.Children.Add(action);
        row.Children.Add(new TextBlock {Text=entry.Title,FontSize=22,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(20,0,0,0)});
        return new Border {Child=row,Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(212,24,48,69)),CornerRadius=new CornerRadius(14),Padding=new Thickness(12),Margin=new Thickness(0,0,0,12)};
    }void Run(Action action){try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message);}}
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
    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr window,int attribute,ref int value,int size);
    [System.Runtime.InteropServices.DllImport("gdi32")]static extern IntPtr CreateRoundRectRgn(int l,int t,int r,int b,int rx,int ry);
    [System.Runtime.InteropServices.DllImport("gdi32")]static extern bool DeleteObject(IntPtr obj);
    [System.Runtime.InteropServices.DllImport("user32")]static extern int SetWindowRgn(IntPtr hwnd,IntPtr region,bool paint);
    void RoundFrame(){var h=new System.Windows.Interop.WindowInteropHelper(this).Handle;if(h==IntPtr.Zero||ActualWidth<=0)return;var dpi=System.Windows.Media.VisualTreeHelper.GetDpi(this);IntPtr shape=WindowState==WindowState.Maximized?IntPtr.Zero:CreateRoundRectRgn(0,0,(int)Math.Ceiling(ActualWidth*dpi.DpiScaleX)+1,(int)Math.Ceiling(ActualHeight*dpi.DpiScaleY)+1,(int)(50*dpi.DpiScaleX),(int)(50*dpi.DpiScaleY));if(SetWindowRgn(h,shape,true)==0&&shape!=IntPtr.Zero)DeleteObject(shape);}    protected override void OnSourceInitialized(EventArgs e){base.OnSourceInitialized(e);SizeChanged+=(s,a)=>RoundFrame();Loaded+=(s,a)=>RoundFrame();if(OperatingSystem.IsWindowsVersionAtLeast(10,0,22000)){int rounded=2;DwmSetWindowAttribute(new System.Windows.Interop.WindowInteropHelper(this).Handle,33,ref rounded,4);}}
    int modeIndex; void ChooseMode(object sender,RoutedEventArgs e){var list=new StackPanel();var popup=new System.Windows.Controls.Primitives.Popup{PlacementTarget=Modes,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom,StaysOpen=false,AllowsTransparency=true,VerticalOffset=5,Child=new Border{Child=list,Padding=new Thickness(6),CornerRadius=new CornerRadius(16),Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(28,49,70))}};foreach(var (name,index) in new[]{"极简桌面","效率工作台","学习专注","星环监控","夜间时钟"}.Select((n,i)=>(n,i))){var b=new Button{Content=(index==modeIndex?"✓   ":"     ")+name,Margin=new Thickness(2),Foreground=System.Windows.Media.Brushes.White,Background=System.Windows.Media.Brushes.Transparent};b.Click+=(s,args)=>{modeIndex=index;desk.Mode=index;desk.Save();Modes.Content="◇   "+name+"  ⌄";popup.IsOpen=false;};list.Children.Add(b);}popup.IsOpen=true;}
    Board board;void Dashboard(object o,RoutedEventArgs e){Run(()=>{if(board!=null){board.Activate();return;}board=new Board(desk,modeIndex);RefreshTaskbarTrim();board.Closed+=(s,args)=>{board=null;if(IsLoaded) RefreshTaskbarTrim();};board.Show();});} void Folder(object o,RoutedEventArgs e){var d=new OpenFolderDialog{Multiselect=true};if(d.ShowDialog(this)==true)Change(d.FolderNames);}
    void Links(object o,RoutedEventArgs e){var d=new OpenFileDialog{Filter="快捷方式|*.lnk;*.url",Multiselect=true,DereferenceLinks=false};if(d.ShowDialog(this)==true)Change(d.FileNames);}
    void PickDesktop(object sender,RoutedEventArgs e){Run(()=>{var art=model.Selected;if(art==null)return;var root=new DockPanel{Margin=new Thickness(18)};var dialog=new Window{Owner=this,Title="替换桌面图标 · "+art.Label,Width=470,Height=510,Content=root,WindowStartupLocation=WindowStartupLocation.CenterOwner,Background=System.Windows.Media.Brushes.WhiteSmoke};var selected=new List<string>();var apply=new Button{Content="使用「"+art.Label+"」替换",IsEnabled=false,Margin=new Thickness(0,12,0,0),Padding=new Thickness(8)};DockPanel.SetDock(apply,Dock.Bottom);root.Children.Add(apply);var list=new StackPanel();root.Children.Add(new ScrollViewer{Content=list});foreach(var p in DeskState.Files().OrderBy(Path.GetFileName)){bool shell=Directory.Exists(p)||AppIcons.IsShortcut(p);var check=new CheckBox{Content=Path.GetFileName(p)+(shell?"":"   ·   NOVA 桌面显示"),ToolTip=p,Margin=new Thickness(4,6,4,6)};check.Click+=(s,a)=>{if(check.IsChecked==true)selected.Add(p);else selected.Remove(p);apply.IsEnabled=selected.Count>0;};list.Children.Add(check);}apply.Click+=(s,a)=>dialog.DialogResult=true;if(dialog.ShowDialog()!=true)return;var allowed=DeskState.Files().ToHashSet(StringComparer.OrdinalIgnoreCase);if(selected.Any(p=>!allowed.Contains(p)))throw new IOException("桌面项目已变化，请重新选择。");var native=selected.Where(p=>(Directory.Exists(p)||AppIcons.IsShortcut(p))&&AppIcons.Writable(p)).ToArray();if(native.Length>0)store.Apply(native,art.Icon);foreach(var p in selected){desk.OriginalIcons.Remove(p);desk.Maps[p]=Path.GetFileName(art.Image);if(native.Contains(p))desk.ShellMaps[p]=art.Name;}desk.Save();model.Status=$"NOVA 桌面已更新 {selected.Count} 项，Windows 桌面已写入 {native.Length} 项。";});}    void Change(string[] paths){if(model.Selected==null)return;if(MessageBox.Show(this,"将以下对象换为「"+model.Selected.Name+"」，原配置将备份。\n"+string.Join("\n",paths),"确认替换",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;try{store.Apply(paths,model.Selected.Icon);foreach(var p in paths)desk.ShellMaps[p]=Path.GetFileNameWithoutExtension(model.Selected.Icon);desk.Save();model.Status="已写入 "+paths.Length+" 个对象，已通知资源管理器刷新。";}catch(Exception ex){MessageBox.Show(this,ex.Message);}}
    void Undo(object sender,RoutedEventArgs e){Run(()=>{
      var paths=store.Targets.Concat(desk.Maps.Keys).Concat(desk.ShellMaps.Keys).Concat(DeskState.Files()).Distinct(StringComparer.OrdinalIgnoreCase).OrderBy(Path.GetFileName).ToArray();
      var dialog=new Window{Title="重置图标",Owner=this,Width=460,Height=510,WindowStartupLocation=WindowStartupLocation.CenterOwner};var panel=new DockPanel{Margin=new Thickness(16)};dialog.Content=panel;
      var chosen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);var buttons=new WrapPanel();DockPanel.SetDock(buttons,Dock.Bottom);panel.Children.Add(buttons);
      var part=new Button{Content="重置所选",IsEnabled=false,Padding=new Thickness(12,6,12,6)};var all=new Button{Content="全部重置",Padding=new Thickness(12,6,12,6),Margin=new Thickness(8,0,0,0)};buttons.Children.Add(part);buttons.Children.Add(all);part.Click+=(s,a)=>dialog.DialogResult=true;all.Click+=(s,a)=>{chosen.UnionWith(paths);dialog.DialogResult=true;};
      var list=new StackPanel();panel.Children.Add(new ScrollViewer{Content=list});foreach(var p in paths){var cb=new CheckBox{Content=Path.GetFileName(p),ToolTip=p,Margin=new Thickness(4,6,4,6)};cb.Click+=(s,a)=>{if(cb.IsChecked==true)chosen.Add(p);else chosen.Remove(p);part.IsEnabled=chosen.Count>0;};list.Children.Add(cb);}
      if(dialog.ShowDialog()!=true)return;var failed=new List<string>();foreach(var p in chosen){try{if(store.Targets.Contains(p,StringComparer.OrdinalIgnoreCase))store.Restore(new HashSet<string>{p});OriginalIcon.Repair(p);}catch(Exception ex){failed.Add(Path.GetFileName(p)+" · "+ex.Message);continue;}desk.Maps.Remove(p);desk.ShellMaps.Remove(p);desk.OriginalIcons.Add(p);}desk.Save();model.Status=$"已恢复 {chosen.Count-failed.Count} 项的原图标。";if(failed.Count>0)MessageBox.Show(this,string.Join("\n",failed),"未能恢复的项目");});}
    static void RunWithTray()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
        var window = new StudioWindow();
        window.ContentRendered += async (s,e) => {
            await Task.Run(() =>
            {
                InstalledLauncher.Migrate();
                InstalledLauncher.CleanUpPreviousVersions();
            });
            try {
                await ThemeLibrary.Refresh();
                var selection=window.Packs.SelectedItem;
                window.Packs.ItemsSource=AllThemes.Where(ThemeLibrary.Installed).ToArray();
                window.Packs.SelectedItem=window.Packs.Items.Contains(selection)?selection:AllThemes[0];
                window.DrawCards();
            } catch(System.Net.Http.HttpRequestException) {} catch(TaskCanceledException) {} catch(IOException) {} catch(UnauthorizedAccessException) {} catch(System.Text.Json.JsonException) {}
        };
        app.MainWindow = window;
        using var stream = Application.GetResourceStream(new Uri("pack://application:,,,/NovaDesk.ico")).Stream;
        using var icon = new System.Drawing.Icon(stream, 32, 32);
        using var menu = new System.Windows.Forms.ContextMenuStrip();
        using var tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = icon,
            Text = "NOVA DESK",
            ContextMenuStrip = menu
        };
        void ShowWindow()
        {
            window.Show();
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
        }
        menu.Items.Add("打开 NOVA DESK", null, (s,e) => ShowWindow());
        menu.Items.Add("退出 NOVA DESK", null, (s,e) => window.Close());
        tray.DoubleClick += (s,e) => ShowWindow();
        tray.Visible = true;
        try { app.Run(window); }
        finally { tray.Visible = false; }
    }
    [STAThread]public static void Main(string[] args){if(args.SequenceEqual(new[]{"--update-startup-path"})){Environment.ExitCode=StartupRegistration.MigrateSiblingRelease()?0:1;return;}if(args.SequenceEqual(new[]{"--refresh-desktop-icons"})){Environment.ExitCode=DesktopIconRefresh.Refresh()?0:1;return;}if(args.SequenceEqual(new[]{"--recover-desktop"})){var state=DeskState.Load();var store=new IconStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nova Desk","IconStore"));var paths=DeskState.Files().Where(AppIcons.IsShortcut).ToHashSet(StringComparer.OrdinalIgnoreCase);foreach(var path in paths){try{if(store.Targets.Contains(path,StringComparer.OrdinalIgnoreCase))store.Restore(new HashSet<string>{path});}catch(UnauthorizedAccessException){}try{OriginalIcon.Repair(path);}catch(Exception ex){Console.Error.WriteLine(path+" "+ex.Message);continue;}state.OriginalIcons.Add(path);state.Maps.Remove(path);state.ShellMaps.Remove(path);}state.Save();return;}if(args.Length==2 && args[0]=="--taskbar-guard"){ModeDock.Guard(long.Parse(args[1]));return;}if(args.Length==2 && args[0] is "--preview" or "--preview-workbench"){new Application();Window win=args[0]=="--preview-workbench"?new Board(DeskState.Load(),1):new StudioWindow();var view=(FrameworkElement)win.Content;view.Measure(new Size(1220,790));view.Arrange(new Rect(0,0,1220,790));view.UpdateLayout();var bitmap=new RenderTargetBitmap(1220,790,96,96,System.Windows.Media.PixelFormats.Pbgra32);bitmap.Render((System.Windows.Media.Visual)win.Content);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var output=File.Create(args[1]);encoder.Save(output);return;}if(args.Length==2 && args[0]=="--self-check"){ShellCheck.Run(Path.Combine(args[1],Guid.NewGuid().ToString()));return;}RunWithTray();}
}







































