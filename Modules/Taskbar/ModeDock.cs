using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace NovaDesk;
sealed class ModeDock:Window{
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string title);
 [DllImport("user32.dll")]static extern bool IsWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool ShowWindow(IntPtr h,int cmd);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,uint cmd);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int size);
 delegate bool Visitor(IntPtr h,IntPtr data);
 [DllImport("user32.dll")]static extern bool EnumWindows(Visitor visit,IntPtr data);
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]struct FileInfoNative{public IntPtr Icon;public int Index; public uint Attr;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=260)]public string Name;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=80)]public string Type;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern IntPtr SHGetFileInfo(string path,uint attr,out FileInfoNative info,uint size,uint flags);
 [DllImport("user32.dll")]static extern bool DestroyIcon(IntPtr icon);
 readonly StackPanel items=new(){Orientation=Orientation.Horizontal};
 static readonly Dictionary<string,ImageSource> icons=new(StringComparer.OrdinalIgnoreCase);
 readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(1)};
 readonly Window board;
 readonly bool Rose, modeDesktop;
 readonly Dictionary<string,ImageSource> roseIcons=new(StringComparer.OrdinalIgnoreCase);
 ImageSource RoseIcon(string name){
     if(!roseIcons.TryGetValue(name,out var image)){
         var file=Path.Combine(ThemeLibrary.Assets("FEEL THE WIND"),name+".png");
         if(File.Exists(file)){image=ThemeLibrary.LoadImage(new Uri(file));image.Freeze();}
         roseIcons[name]=image;
     }
     return image;
 }
 ImageSource DockIcon(string path){
     if(!Rose || string.IsNullOrEmpty(path))return LoadIcon(path);
     if(!roseIcons.TryGetValue(path,out var image)){
         var name=AppIcons.Resolve(path);
         image=(name==null?null:RoseIcon(Path.GetFileNameWithoutExtension(name)))??LoadIcon(path);
         roseIcons[path]=image;
     }
     return image;
 }
 public ModeDock(Window board,bool modeDesktop=false,bool rose=false){this.board=board;this.modeDesktop=modeDesktop;Rose=rose;if(modeDesktop)Owner=board;else board.Closed+=(s,e)=>{if(IsLoaded)Close();};ShowInTaskbar=false;ShowActivated=false;WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;Topmost=true;SizeToContent=SizeToContent.WidthAndHeight;MaxWidth=SystemParameters.PrimaryScreenWidth-24;
 var scroll=new ScrollViewer{Content=items,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};scroll.PreviewMouseWheel+=(s,e)=>{scroll.ScrollToHorizontalOffset(scroll.HorizontalOffset-Math.Sign(e.Delta)*60);e.Handled=true;};
 Content=new Border{CornerRadius=new CornerRadius(22),Padding=new Thickness(10,4,10,4),BorderThickness=new Thickness(1),BorderBrush=new SolidColorBrush(Color.FromArgb(150,175,218,242)),Background=new SolidColorBrush(Color.FromArgb(modeDesktop?(byte)185:(byte)92,21,39,58)),Child=scroll};
 if(Rose){var frame=(Border)Content;frame.Background=new LinearGradientBrush(Color.FromArgb(225,255,227,239),Color.FromArgb(215,221,144,174),90);frame.BorderBrush=Brushes.LavenderBlush;frame.CornerRadius=new CornerRadius(32);frame.Padding=new Thickness(16,5,16,5);}
 Loaded+=(s,e)=>{Refresh();Position();var executable=Environment.ProcessPath;Process.Start(new ProcessStartInfo(executable,"--taskbar-guard "+new WindowInteropHelper(this).Handle.ToInt64()){UseShellExecute=false,CreateNoWindow=true})?.Dispose();timer.Start();};
 SizeChanged+=(s,e)=>Position();timer.Tick+=(s,e)=>Refresh();Closed+=(s,e)=>timer.Stop();}
 public void Finish(int style){if(modeDesktop)return;var frame=(Border)Content;var colors=style switch{1=>new[]{Color.FromArgb(156,188,214,228),Color.FromArgb(118,61,84,106)},2=>new[]{Color.FromArgb(164,14,87,108),Color.FromArgb(152,85,46,123)},3=>new[]{Color.FromArgb(156,102,51,79),Color.FromArgb(135,170,107,112)},_=>new[]{Color.FromArgb(92,21,39,58),Color.FromArgb(92,21,39,58)}};frame.Background=new LinearGradientBrush(colors[0],colors[1],18);frame.CornerRadius=new CornerRadius(style==2?12:26);frame.Padding=new Thickness(style==1?20:10,style==3?7:4,style==1?20:10,style==3?7:4);frame.BorderThickness=new Thickness(1,style==2?3:1,1,1);}
 void Position(){Left=Math.Max(0,(SystemParameters.PrimaryScreenWidth-ActualWidth)/2);Top=Math.Max(0,SystemParameters.PrimaryScreenHeight-ActualHeight-8);}
 public static void Guard(long dock){IntPtr handle=new(dock);using var gate=new Mutex(false,@"Local\NovaDeskTaskbarGuard");try{if(!gate.WaitOne(1200))return;}catch(AbandonedMutexException){}
 using var peek=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\NovaDeskTrayPeek");long until=0;var hidden=new HashSet<IntPtr>();try{while(IsWindow(handle)){if(peek.WaitOne(0)){until=Environment.TickCount64+15000;foreach(var previous in hidden)if(IsWindow(previous))ShowWindow(previous,8);}if(Environment.TickCount64<until){Thread.Sleep(220);continue;}if(!IsWindowVisible(handle)){foreach(var previous in hidden)if(IsWindow(previous))ShowWindow(previous,8);hidden.Clear();Thread.Sleep(220);continue;}var bar=FindWindow("Shell_TrayWnd",null);if(bar!=IntPtr.Zero&&IsWindowVisible(bar)){hidden.Add(bar);ShowWindow(bar,0);}Thread.Sleep(220);}}finally{foreach(var bar in hidden)if(IsWindow(bar))ShowWindow(bar,8);gate.ReleaseMutex();}}
 internal static ImageSource LoadIcon(string path) => LoadShellIcon(path, 0, 0x100);
 static readonly Lazy<ImageSource> FolderIcon = new(() => LoadShellIcon("Folder", 0x10, 0x110));
 internal static ImageSource DefaultFolderIcon => FolderIcon.Value;

 static ImageSource LoadShellIcon(string path, uint attributes, uint flags)
 {
     if (string.IsNullOrEmpty(path) ||
         SHGetFileInfo(path, attributes, out var info, (uint)Marshal.SizeOf<FileInfoNative>(), flags) == IntPtr.Zero ||
         info.Icon == IntPtr.Zero) return null;
     try
     {
         var image = Imaging.CreateBitmapSourceFromHIcon(info.Icon, Int32Rect.Empty, BitmapSizeOptions.FromEmptyOptions());
         image.Freeze();
         return image;
     }
     finally { DestroyIcon(info.Icon); }
 }
 [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra); static void StartMenu(){keybd_event(0x5B,0,0,UIntPtr.Zero);keybd_event(0x5B,0,2,UIntPtr.Zero);} static ImageSource WindowsMark(){var g=new GeometryDrawing(new LinearGradientBrush(Color.FromRgb(222,250,255),Color.FromRgb(47,159,230),48),null,new GeometryGroup{Children={new RectangleGeometry(new Rect(0,0,9,9),2,2),new RectangleGeometry(new Rect(11,0,9,9),2,2),new RectangleGeometry(new Rect(0,11,9,9),2,2),new RectangleGeometry(new Rect(11,11,9,9),2,2)}});g.Freeze();return new DrawingImage(g);} void Refresh(){items.Children.Clear();Add("Windows 开始菜单",Rose?RoseIcon("Workbench/Desktop"):WindowsMark(),"",StartMenu,false);Add(modeDesktop?"返回模式桌面":"打开 NOVA DESK",Rose?RoseIcon("Folder"):null,"✦",()=>{if(board.WindowState==WindowState.Minimized)board.WindowState=WindowState.Normal;board.Activate();},GetForegroundWindow()==new WindowInteropHelper(board).Handle);
 if(!modeDesktop){var pins=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),@"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");if(Directory.Exists(pins))foreach(var p in Directory.GetFiles(pins,"*.lnk"))Add(Path.GetFileNameWithoutExtension(p),DockIcon(p),"◆",()=>Process.Start(new ProcessStartInfo(p){UseShellExecute=true}),false);}
 var groups=new Dictionary<uint,List<(IntPtr h,string title)>>();EnumWindows((h,p)=>{if(!IsWindowVisible(h)||GetWindow(h,4)!=IntPtr.Zero)return true;GetWindowThreadProcessId(h,out uint id);if(id==Environment.ProcessId)return true;var name=new StringBuilder(512);if(GetWindowText(h,name,512)==0||name.ToString()=="Program Manager")return true;if(!groups.TryGetValue(id,out var list))groups[id]=list=new();list.Add((h,name.ToString()));return true;},IntPtr.Zero);
 foreach(var pair in groups.OrderBy(g=>g.Key)){string path=null,name=pair.Value[0].title;try{using var process=Process.GetProcessById((int)pair.Key);name=process.ProcessName;path=process.MainModule?.FileName;}catch(System.ComponentModel.Win32Exception){}catch(ArgumentException){}catch(InvalidOperationException){}
 var windows=pair.Value;void ActivateWindow(IntPtr h){if(IsIconic(h))ShowWindow(h,9);SetForegroundWindow(h);}
 Add(name+" · "+windows[0].title,DockIcon(path),name[..1].ToUpperInvariant(),()=>{if(windows.Count==1){ActivateWindow(windows[0].h);return;}var menu=new ContextMenu();foreach(var entry in windows){var mi=new MenuItem{Header=entry.title};mi.Click+=(s,e)=>ActivateWindow(entry.h);menu.Items.Add(mi);}menu.IsOpen=true;},windows.Any(x=>x.h==GetForegroundWindow()));}if(!modeDesktop){Add("系统任务栏与通知区（显示 15 秒）",null,"⌃",()=>{using var signal=new EventWaitHandle(false,EventResetMode.AutoReset,@"Local\NovaDeskTrayPeek");signal.Set();},false);Add("输入法切换",null,System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName,()=>{keybd_event(0x5B,0,0,UIntPtr.Zero);keybd_event(0x20,0,0,UIntPtr.Zero);keybd_event(0x20,0,2,UIntPtr.Zero);keybd_event(0x5B,0,2,UIntPtr.Zero);},false);Add("声音设置",null,"♫",()=>Process.Start(new ProcessStartInfo("ms-settings:sound"){UseShellExecute=true}),false);Add("电源与电池",null,"ϟ",()=>Process.Start(new ProcessStartInfo("ms-settings:powersleep"){UseShellExecute=true}),false);Add("网络设置",null,"⌁",()=>Process.Start(new ProcessStartInfo("ms-settings:network-status"){UseShellExecute=true}),false);items.Children.Add(new TextBlock{Text=DateTime.Now.ToString("HH:mm"),ToolTip=DateTime.Now.ToLongDateString(),Foreground=Brushes.White,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(7)});}}
 void Add(string title,ImageSource icon,string fallback,Action click,bool active){var grid=new StackPanel{Width=44,Margin=new Thickness(2),Cursor=System.Windows.Input.Cursors.Hand,ToolTip=title,Background=Brushes.Transparent};if(icon!=null)grid.Children.Add(new Image{Source=icon,Height=title=="Windows 开始菜单"?21:30,Width=title=="Windows 开始菜单"?21:30,Margin=title=="Windows 开始菜单"?new Thickness(0,4,0,5):new Thickness(0)});else grid.Children.Add(new TextBlock{Text=fallback,FontSize=22,Height=30,TextAlignment=TextAlignment.Center,Foreground=Brushes.LightCyan});grid.Children.Add(new Border{Width=active?18:4,Height=3,CornerRadius=new CornerRadius(2),Margin=new Thickness(0,4,0,0),Background=Rose?(active?Brushes.MediumVioletRed:Brushes.RosyBrown):(active?Brushes.DeepSkyBlue:Brushes.SlateGray)});grid.MouseLeftButtonUp+=(s,e)=>click();items.Children.Add(grid);}
}










