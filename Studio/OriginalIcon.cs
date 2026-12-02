using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;
namespace NovaDesk;
static class OriginalIcon{
 [DllImport("kernel32",CharSet=CharSet.Unicode)] static extern int GetPrivateProfileString(string section,string key,string fallback,StringBuilder value,int size,string file);
 [DllImport("kernel32",CharSet=CharSet.Unicode)] static extern bool WritePrivateProfileString(string section,string key,string value,string file);
 [DllImport("shell32")] static extern void SHChangeNotify(int evt,uint flags,[MarshalAs(UnmanagedType.LPWStr)]string path,IntPtr unused);
 static string Read(string path,string key){var b=new StringBuilder(4096);GetPrivateProfileString("InternetShortcut",key,"",b,b.Capacity,path);return b.ToString();}
 static bool Owned(string icon)=>icon.TrimStart('"').StartsWith(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nova Desk","IconStore")+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase);
 public static void Repair(string path){
 if(!File.Exists(path)||!AppIcons.IsShortcut(path))return;
 if(path.EndsWith(".url",StringComparison.OrdinalIgnoreCase)){if(!Owned(Read(path,"IconFile")))return;string icon=null;var match=System.Text.RegularExpressions.Regex.Match(Read(path,"URL"),@"^steam://(?:rungameid|run)/(\d+)");
 if(match.Success){foreach(var view in new[]{RegistryView.Registry64,RegistryView.Registry32}){using var hive=RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,view);using var key=hive.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\Steam App "+match.Groups[1].Value);var candidate=(key?.GetValue("DisplayIcon") as string)?.Split(',')[0].Trim('"');if(File.Exists(candidate)){icon=candidate;break;}}}
 if(!WritePrivateProfileString("InternetShortcut","IconFile",icon,path)||!WritePrivateProfileString("InternetShortcut","IconIndex",icon==null?null:"0",path))throw new IOException("无法恢复 "+path);
 }else{dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));dynamic link=shell.CreateShortcut(path);try{if(!Owned((string)link.IconLocation))return;string target=link.TargetPath;if(!File.Exists(target))throw new IOException("找不到原程序："+path);link.IconLocation=target+",0";link.Save();}finally{Marshal.FinalReleaseComObject(link);Marshal.FinalReleaseComObject(shell);}}
 SHChangeNotify(0x2000,0x2005,path,IntPtr.Zero);}
}
