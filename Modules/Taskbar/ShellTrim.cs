using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
namespace NovaDesk;
sealed class ShellTrim:Window{
 [StructLayout(LayoutKind.Sequential)]struct RectI{public int Left,Top,Right,Bottom;}
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string c,string t);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out RectI r);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int GetStyle(IntPtr h,int n);
 [DllImport("user32.dll",EntryPoint="SetWindowLongW")]static extern int SetStyle(IntPtr h,int n,int v);
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr z,int x,int y,int w,int height,uint flags);
 readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(800)};
 public ShellTrim(NativeTaskbarStyle style){WindowStyle=WindowStyle.None;ResizeMode=ResizeMode.NoResize;AllowsTransparency=true;Background=Brushes.Transparent;ShowActivated=false;ShowInTaskbar=false;Topmost=true;IsHitTestVisible=false;
 var satin = style == NativeTaskbarStyle.Satin;
 var surface = new Grid { IsHitTestVisible = false };
 var top = satin ? Color.FromArgb(56,236,225,208) : Color.FromArgb(40,177,187,198);
 var bottom = satin ? Color.FromArgb(18,121,109,95) : Color.FromArgb(95,12,16,22);
 var edge = satin ? Color.FromArgb(160,230,220,205) : Color.FromArgb(100,154,167,179);
 var shape = new Border
 {
     Margin = satin ? new Thickness(9,3,9,2) : new Thickness(1,1,1,0),
     CornerRadius = satin ? new CornerRadius(19) : new CornerRadius(5,5,0,0),
     Background = new LinearGradientBrush(top,bottom,90),
     BorderBrush = new SolidColorBrush(edge),
     BorderThickness = satin ? new Thickness(1) : new Thickness(0,1,0,0)
 };
 surface.Children.Add(shape);
 if (satin)
 {
     var light = new LinearGradientBrush(Colors.Transparent, Colors.Transparent, 0);
     light.GradientStops.Add(new GradientStop(Color.FromArgb(170,255,242,220), .37));
     light.GradientStops.Add(new GradientStop(Color.FromArgb(60,255,242,220), .71));
     surface.Children.Add(new Border { Margin=new Thickness(34,4,34,0), Height=1,
         VerticalAlignment=VerticalAlignment.Top, Background=light });
 }
 else
 {
     var graphite = new LinearGradientBrush(Color.FromArgb(0,29,35,44),Color.FromArgb(170,29,35,44),90);
     surface.Children.Add(new Border { Height=5, Background=graphite, VerticalAlignment=VerticalAlignment.Bottom });
 }
 Content=surface;
 SourceInitialized+=(s,e)=>{var h=new WindowInteropHelper(this).Handle;SetStyle(h,-20,GetStyle(h,-20)|0x20|0x08000000|0x80);};Loaded+=(s,e)=>{Place();timer.Start();};Closed+=(s,e)=>timer.Stop();timer.Tick+=(s,e)=>Place();}
 void Place(){var bar=FindWindow("Shell_TrayWnd",null);if(!IsWindowVisible(bar)||!GetWindowRect(bar,out var r)){Opacity=0;return;}Opacity=1;SetWindowPos(new WindowInteropHelper(this).Handle,IntPtr.Zero,r.Left,r.Top,r.Right-r.Left,r.Bottom-r.Top,0x14);}
}

