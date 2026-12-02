using System.Diagnostics;
using System.Runtime.InteropServices;
namespace NovaDesk;
static class RecycleBin{
 [StructLayout(LayoutKind.Sequential,Pack=1)] struct Info{public int Size;public long Bytes;public long Items;}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHQueryRecycleBinW(string root,ref Info info);
 public static string Icon(){var info=new Info{Size=Marshal.SizeOf<Info>()};return SHQueryRecycleBinW(null,ref info)==0&&info.Items>0?"RecycleFull":"RecycleEmpty";}
 public static void Open()=>Process.Start(new ProcessStartInfo("explorer.exe","shell:RecycleBinFolder"){UseShellExecute=true});
}
