using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Net.NetworkInformation;
using System.IO;
namespace NovaDesk;
sealed class PerformancePanel:Grid{
 [DllImport("kernel32")] static extern bool GetSystemTimes(out long idle,out long kernel,out long user);
 [StructLayout(LayoutKind.Sequential)] struct Memory{public uint Size,Load;public ulong Total,Available,Page,FreePage,Virtual,FreeVirtual,Extended;}
 [DllImport("kernel32",EntryPoint="GlobalMemoryStatusEx")]static extern bool MemoryStatus(ref Memory value);
 readonly Dictionary<string,TextBlock> values=new();
 readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromSeconds(2)};
 long previousIdle,previousTotal; double previousTime;
 readonly StackPanel volumes=new(); readonly WrapPanel activeApps=new(); readonly TextBlock networkDetail=new(){Foreground=Brushes.LightBlue,FontSize=13};long previousRx,previousTx; long lastApps; bool busy;
 readonly System.Windows.Shapes.Polyline history=new(){Stroke=Brushes.DeepSkyBlue,StrokeThickness=2};
 readonly Queue<double> cpuHistory=new();
 readonly Dictionary<string,System.Windows.Shapes.Ellipse> gauges=new();
 readonly bool lunar,rose;
 Brush Accent => rose ? Brushes.PaleVioletRed : lunar ? Brushes.Thistle : Brushes.DeepSkyBlue;
 Brush Label => rose ? Brushes.Black : lunar ? Brushes.Lavender : Brushes.LightCyan;
 public PerformancePanel(bool lunar=false,bool rose=false){this.rose=rose;this.lunar=lunar||rose;history.Stroke=Accent;if(this.lunar)networkDetail.Foreground=Label;ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});ColumnDefinitions.Add(new(){Width=new GridLength(1.2,GridUnitType.Star)});ColumnDefinitions.Add(new(){Width=new GridLength(1,GridUnitType.Star)});
 var left=new StackPanel{VerticalAlignment=VerticalAlignment.Center};var right=new StackPanel{VerticalAlignment=VerticalAlignment.Center};Children.Add(left);Grid.SetColumn(right,2);Children.Add(right);if(this.lunar)BuildOrbitPanel(left,right);else{left.Children.Add(new TextBlock{Text="星环监控",FontSize=32,FontWeight=FontWeights.SemiBold});
 foreach(var key in new[]{"CPU","GPU · 最忙引擎","RAM","网络收发"}){var row=new DockPanel();var gauge=new Grid{Width=62,Height=62,Margin=new Thickness(0,0,15,0)};gauge.Children.Add(new System.Windows.Shapes.Ellipse{Stroke=Brushes.DarkSlateGray,StrokeThickness=4});var arc=new System.Windows.Shapes.Ellipse{Stroke=Brushes.DeepSkyBlue,StrokeThickness=4,StrokeDashArray=new DoubleCollection{0,100}};gauge.Children.Add(arc);arc.RenderTransformOrigin=new Point(.5,.5);arc.RenderTransform=new RotateTransform(-90);gauges[key]=arc;gauge.Children.Add(new TextBlock{Text=key switch{"CPU"=>"▦","RAM"=>"▥","网络收发"=>"⇅","系统盘可用"=>"▤",_=>"⚙"},FontSize=24,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});row.Children.Add(gauge);var info=new StackPanel();info.Children.Add(new TextBlock{Text=key,Foreground=lunar ? Brushes.Lavender : Brushes.LightSkyBlue});var value=new TextBlock{Text="采样中",FontSize=26};values[key]=value;info.Children.Add(value);if(key=="网络收发")info.Children.Add(networkDetail);row.Children.Add(info);(key=="网络收发"?right:left).Children.Add(Frame(row));}right.Children.Add(Frame(new TextBlock{Text="CPU 负载趋势",Foreground=lunar ? Brushes.Lavender : Brushes.LightSkyBlue}));right.Children.Add(new Viewbox{Child= new System.Windows.Controls.Canvas{Width=240,Height=84,Children={history}},Stretch=Stretch.Uniform}); left.Children.Add(Frame(new ScrollViewer{Content=volumes,MaxHeight=140,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}));var apps=new Expander{Header="正在运行的软件",Foreground=Label,Content=new ScrollViewer{Content=activeApps,MaxHeight=160,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};right.Children.Add(Frame(apps));} Loaded+=(s,e)=>{Sample();timer.Start();};Unloaded+=(s,e)=>timer.Stop();timer.Tick+=(s,e)=>Sample();}
 readonly Dictionary<string,ProgressBar> bars = new();

 void BuildOrbitPanel(StackPanel left, StackPanel right)
 {
     var assets = ThemeLibrary.Assets(rose?"FEEL THE WIND":"ORBIT BLOOM");
     Image Icon(string file, double size) => new() {
         Width=size, Height=size, Margin=new Thickness(2,0,12,0),
         Source=new System.Windows.Media.Imaging.BitmapImage(new Uri(Path.Combine(assets,file)))
     };
     var title=new StackPanel { Orientation=Orientation.Horizontal, Margin=new Thickness(0,0,0,10) };
     title.Children.Add(Icon("Browser.png",54));
     title.Children.Add(new TextBlock { Text="星环监控", Foreground=rose?Brushes.Black:Brushes.White, FontSize=24, VerticalAlignment=VerticalAlignment.Center });
     left.Children.Add(title);
     foreach(var (key,art) in new[]{("CPU","Cpu"),("GPU · 最忙引擎","Gpu"),("RAM","Ram"),("网络收发","Network")})
     {
         var row=new DockPanel { Margin=new Thickness(0,5,0,5) };
         row.Children.Add(Icon(Path.Combine("Monitor",art+".png"),48));
         var info=new StackPanel { VerticalAlignment=VerticalAlignment.Center };
         var line=new DockPanel();
         var value=new TextBlock { Text="采样中", Foreground=rose?Brushes.Black:Brushes.AntiqueWhite };
         values[key]=value;
         DockPanel.SetDock(value,Dock.Right);
         line.Children.Add(value);
         line.Children.Add(new TextBlock { Text=key,Foreground=Label });
         info.Children.Add(line);
         if(key=="网络收发") info.Children.Add(networkDetail);
         else {
             var bar=new ProgressBar { Height=5,Margin=new Thickness(0,8,0,0),Foreground=Accent,Background=rose?Brushes.MistyRose:Brushes.DarkSlateBlue };
             bars[key]=bar;
             info.Children.Add(bar);
         }
         row.Children.Add(info);
         (key=="网络收发" ? right : left).Children.Add(Frame(row));
     }
     left.Children.Add(Frame(new ScrollViewer { Content=volumes, MaxHeight=140,VerticalScrollBarVisibility=ScrollBarVisibility.Auto }));
     var trend=new StackPanel();
     trend.Children.Add(new TextBlock { Text="CPU 负载趋势",Foreground=Label });
     trend.Children.Add(new Viewbox { MaxHeight=85,Child=new Canvas { Width=240,Height=84,Children={history} } });
     right.Children.Add(Frame(trend));
     right.Children.Add(Frame(new Expander { Header="正在运行的软件",Foreground=Label,IsExpanded=true,
         Content=new ScrollViewer { Content=activeApps,MaxHeight=140,VerticalScrollBarVisibility=ScrollBarVisibility.Auto } }));
 }
 Border Frame(UIElement child)=>new(){Child=child,Background=new SolidColorBrush(rose ? Color.FromArgb(195,255,226,239) : lunar ? Color.FromArgb(215,44,37,59) : Color.FromArgb(168,8,27,51)),BorderBrush=new SolidColorBrush(rose ? Color.FromArgb(200,255,248,251) : lunar ? Color.FromArgb(115,204,189,221) : Color.FromArgb(150,65,158,214)),BorderThickness=new Thickness(1),CornerRadius=lunar ? new CornerRadius(14) : new CornerRadius(14,3,14,3),Margin=new Thickness(0,3,0,3),Padding=new Thickness(12,6,12,6)};
 async void Sample(){if(busy)return;busy=true;try{
 if(GetSystemTimes(out long idle,out long kernel,out long user)){long total=kernel+user;if(previousTotal!=0&&total>previousTotal)values["CPU"].Text=$"{100*(1-(idle-previousIdle)/(double)(total-previousTotal)):0}%";previousIdle=idle;previousTotal=total;}
 var memory=new Memory{Size=(uint)Marshal.SizeOf<Memory>()};if(MemoryStatus(ref memory))values["RAM"].Text=$"{memory.Load}%";
 volumes.Children.Clear();
 foreach(var drive in DriveInfo.GetDrives()){
 try{if(!drive.IsReady||drive.TotalSize<=0)continue;long total=drive.TotalSize,used=total-drive.TotalFreeSpace;double percent=100d*used/total;
 volumes.Children.Add(new TextBlock{Text=$"{drive.Name}    {percent:0}%    ·    {used/1073741824d:0.#} / {total/1073741824d:0.#} GB",Foreground=Label,Margin=new Thickness(2,4,2,2)});
 volumes.Children.Add(new ProgressBar{Value=percent,Height=3,Foreground=Accent,Background=rose?Brushes.MistyRose:Brushes.DarkSlateGray,BorderThickness=new Thickness(0)});
 }catch(IOException){}catch(UnauthorizedAccessException){}} long rx=0,tx=0;foreach(var n in NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType!=NetworkInterfaceType.Loopback)){var ip=n.GetIPStatistics();rx+=ip.BytesReceived;tx+=ip.BytesSent;}double now=Environment.TickCount64/1000d;if(previousTime>0&&now>previousTime){double scale=8d/(now-previousTime)/1000000;var down=Math.Max(0,rx-previousRx)*scale;var up=Math.Max(0,tx-previousTx)*scale;values["网络收发"].Text=$"{down+up:0.0} Mbps";networkDetail.Text=$"↓ {down:0.00}     ↑ {up:0.00} Mbps";}previousRx=rx;previousTx=tx;previousTime=now; if(Environment.TickCount64-lastApps>6000 || lastApps==0){lastApps=Environment.TickCount64;var active=new List<string>();foreach(var p in System.Diagnostics.Process.GetProcesses()){using(p){try{if(p.MainWindowHandle!=IntPtr.Zero)active.Add(p.ProcessName);}catch(InvalidOperationException){}}}activeApps.Children.Clear();foreach(var name in active.Distinct().Order()){var text=new TextBlock{Text="●   "+name,FontSize=12,Foreground=Label,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=150};UIElement content=text;if(rose){var row=new StackPanel{Orientation=Orientation.Horizontal};var iconKey=AppIcons.Resolve(name+".exe");var file=Path.Combine(ThemeLibrary.Assets("FEEL THE WIND"),(iconKey??"Computer")+".png");if(File.Exists(file))row.Children.Add(new Image{Width=22,Height=22,Margin=new Thickness(0,0,5,0),Source=new System.Windows.Media.Imaging.BitmapImage(new Uri(file))});row.Children.Add(text);content=row;}activeApps.Children.Add(new Border{Child=content,ToolTip=name,Margin=new Thickness(3),Padding=new Thickness(9,4,9,4),CornerRadius=new CornerRadius(9),Background=new SolidColorBrush(rose ? Color.FromArgb(150,255,218,233) : Color.FromArgb(175,28,65,88))});}} values["GPU · 最忙引擎"].Text=await Task.Run(Gpu);
 foreach(var pair in values){if(double.TryParse(pair.Value.Text.TrimEnd('%'),out var v)&&pair.Value.Text.EndsWith("%")){if(lunar)bars[pair.Key].Value=v;else gauges[pair.Key].StrokeDashArray=new DoubleCollection{Math.Clamp(v,0,100)*.455,100};}}
 if(double.TryParse(values["CPU"].Text.TrimEnd('%'),out var cpu)){cpuHistory.Enqueue(cpu);if(cpuHistory.Count>60)cpuHistory.Dequeue();history.Points=new PointCollection(cpuHistory.Select((v,i)=>new Point(i*4,82-v*.8)));}
 }catch(Exception){ }finally{busy=false;}}
 static string Gpu(){dynamic locator=null,service=null,rows=null;try{locator=Activator.CreateInstance(Type.GetTypeFromProgID("WbemScripting.SWbemLocator",true));service=locator.ConnectServer(".",@"root\cimv2");rows=service.ExecQuery("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine");var engines=new Dictionary<string,double>();foreach(dynamic row in rows){try{string name=row.Name;int i=name.IndexOf("luid_",StringComparison.OrdinalIgnoreCase);string key=i<0?name:name.Substring(i);engines[key]=engines.GetValueOrDefault(key)+Convert.ToDouble(row.UtilizationPercentage);}finally{Marshal.FinalReleaseComObject(row);}}return engines.Count==0?"不可用":$"{Math.Min(100,engines.Values.Max()):0}%";}catch{return "不可用";}finally{if(rows!=null)Marshal.FinalReleaseComObject(rows);if(service!=null)Marshal.FinalReleaseComObject(service);if(locator!=null)Marshal.FinalReleaseComObject(locator);}}
}





