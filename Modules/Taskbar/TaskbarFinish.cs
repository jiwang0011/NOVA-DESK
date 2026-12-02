using System.Runtime.InteropServices;
namespace NovaDesk;
static class TaskbarFinish{
 [StructLayout(LayoutKind.Sequential)]struct Accent{public int State,Flags,Color,Animation;}
 [StructLayout(LayoutKind.Sequential)]struct Data{public int Attribute;public IntPtr Buffer;public nuint Size;}
 [DllImport("user32.dll")]static extern bool SetWindowCompositionAttribute(IntPtr window,ref Data data);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindow(string cls,string name);
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string name);
 static readonly Dictionary<IntPtr,Accent> saved=new();
 [DllImport("user32.dll")]static extern bool GetWindowCompositionAttribute(IntPtr window,ref Data data);
 public static bool Set(int mode){var windows=new List<IntPtr>();var main=FindWindow("Shell_TrayWnd",null);if(main!=IntPtr.Zero)windows.Add(main);IntPtr h=IntPtr.Zero;while((h=FindWindowEx(IntPtr.Zero,h,"Shell_SecondaryTrayWnd",null))!=IntPtr.Zero)windows.Add(h);
 bool ok=windows.Count>0;int size=Marshal.SizeOf<Accent>();IntPtr buf=Marshal.AllocHGlobal(size);try{foreach(var w in windows){var d=new Data{Attribute=19,Buffer=buf,Size=(nuint)size};if(mode==0&&!saved.ContainsKey(w))continue;if(!saved.ContainsKey(w)){saved[w]=GetWindowCompositionAttribute(w,ref d)?Marshal.PtrToStructure<Accent>(buf):new Accent{State=0};}var a=mode==0?saved[w]:new Accent{State=mode==1?2:mode==2?3:2,Color=mode==3?unchecked((int)0xCD322417):0,Flags=2};Marshal.StructureToPtr(a,buf,false);if(!SetWindowCompositionAttribute(w,ref d))ok=false;else if(mode==0)saved.Remove(w);}}finally{Marshal.FreeHGlobal(buf);}return ok;}
}

