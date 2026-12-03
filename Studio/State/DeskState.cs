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
 public Dictionary<string,string> DateNotes{get;set;}=new();
 public List<string> Tasks{get;set;}=new();
 public Dictionary<string,string> ShellMaps{get;set;}=new(StringComparer.OrdinalIgnoreCase); public List<string> PinnedApps{get;set;}=new(); public string Note{get;set;}="";
 public static DeskState Load()=>File.Exists(Config)?JsonSerializer.Deserialize<DeskState>(File.ReadAllText(Config)):new();
 public void Save(){Directory.CreateDirectory(Root);File.WriteAllText(Config+".tmp",JsonSerializer.Serialize(this));File.Move(Config+".tmp",Config,true);}
 [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool GetWall(int action,int len,StringBuilder path,int flags);
 [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool PutWall(int action,int len,string path,int flags);
 public void SetWall(string source,string theme=null){
 var picture=ThemeLibrary.LoadImage(new Uri(source));Directory.CreateDirectory(Root);
 string path=Path.Combine(Root,Guid.NewGuid()+".bmp");var bmp=new BmpBitmapEncoder();bmp.Frames.Add(BitmapFrame.Create(picture));using(var stream=File.Create(path))bmp.Save(stream);
 if(Original==null){var buffer=new StringBuilder(32768);if(!GetWall(115,buffer.Capacity,buffer,0))throw new IOException("无法读取原壁纸");Original=buffer.ToString();PreviousTheme=Theme;Save();}
 if(!PutWall(20,0,path,3))throw new IOException("Windows 未接受壁纸设置");Wall=path;if(theme!=null)Theme=theme;Save();}
 public void UndoWall(){if(Original==null)return;if(!PutWall(20,0,Original,3))throw new IOException("无法恢复壁纸");Wall=Original;Theme=PreviousTheme!=null && ThemeLibrary.Installed(PreviousTheme)?PreviousTheme:Theme;Original=null;Save();}
 public static IEnumerable<string> Files()=>new[]{Environment.SpecialFolder.DesktopDirectory,Environment.SpecialFolder.CommonDesktopDirectory}.Select(Environment.GetFolderPath).Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).SelectMany(p => new DirectoryInfo(p).EnumerateFileSystemInfos("*", new EnumerationOptions
 {
     IgnoreInaccessible = true,
     AttributesToSkip = FileAttributes.Hidden
 })).Where(item => item is DirectoryInfo || (item.Attributes & FileAttributes.System) == 0)
 .Select(item => item.FullName).Distinct(StringComparer.OrdinalIgnoreCase);
}
