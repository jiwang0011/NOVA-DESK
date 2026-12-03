using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;
public partial class StudioWindow:Window{
    readonly StudioModel model=new();
    readonly IconStore store=new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nova Desk","IconStore"));
    readonly DeskState desk=DeskState.Load(); public StudioWindow(){InitializeComponent();Closed+=(s,e)=>taskbarTrim?.Close();Loaded+=async(s,e)=>{AppliedTheme.Text="当前已应用 · "+desk.Theme;try{StartupRegistration.MigrateSiblingRelease();}catch(UnauthorizedAccessException){}modeIndex=Math.Clamp(desk.Mode,0,4);Modes.Content=new[]{"极简桌面","效率工作台","学习专注","星环监控","夜间时钟"}[modeIndex]+"  ⌄";if(desk.NativeTaskbar!=NativeTaskbarStyle.System) await ApplyTaskbar(desk.NativeTaskbar);};DataContext=model;Packs.ItemsSource=AllThemes.Where(ThemeLibrary.Installed).ToArray();Scenery.Source=Thumbnail.Read(Board.SharedMonitorBackground,1440);Packs.SelectedItem=ThemeLibrary.Installed(desk.Theme)?desk.Theme:AllThemes.FirstOrDefault(ThemeLibrary.Installed); if(Packs.SelectedItem==null){Market.Visibility=Visibility.Visible;StorePage.Visibility=LocalTools.Visibility=StudioPage.Visibility=Visibility.Collapsed;LibraryTab.Content="本地";DrawCards(true);}if(store.Pending)model.Status="已有一批图标备份可恢复。";} void Switch(object o,SelectionChangedEventArgs e){if(Packs.SelectedItem is not string name)return;model.Theme=name;DrawCards();model.Selected=model.Icons.FirstOrDefault();DataContext=null;DataContext=model;DesktopIcons.Children.Clear();var bin=RecycleBin.Icon();foreach(var a in model.Icons.Where(a=>a.Name==bin || a.Name=="Folder").Concat(model.Icons.Where(a=>a.Name!=bin && a.Name!="Folder").Take(10)))DesktopIcons.Children.Add(new Image{Source=a.Preview,Margin=new Thickness(3),ToolTip=a.Name==bin?"回收站":a.Name});if(store.Pending)model.Status="已有一批图标备份可恢复。";}
    static string[] AllThemes=>ThemeLibrary.Catalog.Select(x=>x.Id).ToArray();
    void Minimize(object s,RoutedEventArgs e)=>WindowState=WindowState.Minimized; void Maximize(object s,RoutedEventArgs e)=>WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;void CloseApp(object s,RoutedEventArgs e)=>Close();void DragHeader(object s,System.Windows.Input.MouseButtonEventArgs e){if(e.Handled)return;if(e.ClickCount==2)Maximize(s,e);else DragMove();}
    static BitmapImage Pic(string pack,string file)
    {
        var local=Path.Combine(ThemeLibrary.Assets(pack),file);
        if(!File.Exists(local)) local=Path.Combine(AppContext.BaseDirectory,"Themes",pack,file);
        if(!File.Exists(local)){
            var entry=ThemeLibrary.Catalog.FirstOrDefault(e=>e.Id==pack);
            if(entry?.Hash!=null)local=Path.Combine(AppContext.BaseDirectory,"Previews",entry.Hash,file);
        }
        if(File.Exists(local))return Thumbnail.Read(local,file=="Wallpaper.jpg"?720:file=="Monitor.png"?1440:80);
        return null;
    }
void Run(Action action){try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message);}}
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
                try { window.store.MigrateFolderAttributes(); }
                catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
                { System.Diagnostics.Trace.WriteLine(ex); }
                InstalledLauncher.Migrate();
                InstalledLauncher.CleanUpPreviousVersions();
            });
            try {
                await ThemeLibrary.Refresh();
                var selection=window.Packs.SelectedItem;
                window.Packs.ItemsSource=AllThemes.Where(ThemeLibrary.Installed).ToArray();
                window.Packs.SelectedItem=window.Packs.Items.Contains(selection)?selection:AllThemes.FirstOrDefault(ThemeLibrary.Installed);
                window.DrawCards(true);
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
    internal static void RunApplication(string[] args){if(args.SequenceEqual(new[]{"--update-startup-path"})){Environment.ExitCode=StartupRegistration.MigrateSiblingRelease()?0:1;return;}if(args.SequenceEqual(new[]{"--refresh-desktop-icons"})){Environment.ExitCode=DesktopIconRefresh.Refresh()?0:1;return;}if(args.SequenceEqual(new[]{"--recover-desktop"})){var state=DeskState.Load();var store=new IconStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nova Desk","IconStore"));var paths=DeskState.Files().Where(AppIcons.IsShortcut).ToHashSet(StringComparer.OrdinalIgnoreCase);foreach(var path in paths){try{if(store.Targets.Contains(path,StringComparer.OrdinalIgnoreCase))store.Restore(new HashSet<string>{path});}catch(UnauthorizedAccessException){}try{OriginalIcon.Repair(path);}catch(Exception ex){Console.Error.WriteLine(path+" "+ex.Message);continue;}state.OriginalIcons.Add(path);state.Maps.Remove(path);state.ShellMaps.Remove(path);}state.Save();return;}if(args.Length==2 && args[0]=="--taskbar-guard"){ModeDock.Guard(long.Parse(args[1]));return;}if(args.Length==2 && args[0] is "--preview" or "--preview-workbench"){new Application();Window win=args[0]=="--preview-workbench"?new Board(DeskState.Load(),1):new StudioWindow();var view=(FrameworkElement)win.Content;view.Measure(new Size(1220,790));view.Arrange(new Rect(0,0,1220,790));view.UpdateLayout();var bitmap=new RenderTargetBitmap(1220,790,96,96,System.Windows.Media.PixelFormats.Pbgra32);bitmap.Render((System.Windows.Media.Visual)win.Content);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var output=File.Create(args[1]);encoder.Save(output);return;}if(args.Length==2 && args[0]=="--self-check"){ShellCheck.Run(Path.Combine(args[1],Guid.NewGuid().ToString()));return;}RunWithTray();}
}







































