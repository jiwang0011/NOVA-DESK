using System.IO;
using System.Runtime.InteropServices;
namespace NovaDesk;
static class AppIcons{
 internal static readonly string[] Names="Edge Chrome Firefox Brave Outlook Teams Zoom Discord Telegram WeChat QQ Word Excel PowerPoint OneNote Photoshop Illustrator Lightroom Figma Blender Krita Premiere Audacity VLC Spotify Steam Epic VSCode VisualStudio Notepad WhatsApp Slack OBS OneDrive WPS DingTalk Feishu BaiduNetdisk NetEaseMusic TencentMeeting CreativeCloud DevCpp Digital Godot LayersOfFear Overcooked PUBG QQMusic RedDead WallpaperEngine NeedForSpeed Quark LittleNightmares RedNote SodaMusic StockView Kingdom GLAccel Doubao DoubaoBrowser CreativeApp EA Nvidia Vivado Bilibili".Split();
 static readonly Dictionary<string,string> Alias=new(StringComparer.OrdinalIgnoreCase){
 {"DingtalkLauncher","DingTalk"},{"blender-launcher","Blender"},{"Creative Cloud","CreativeCloud"},{"Adobe Creative Cloud","CreativeCloud"},{"Dev-C++","DevCpp"},{"Layers of Fear","LayersOfFear"},{"Overcooked!","Overcooked"},{"Red Dead Redemption","RedDead"},{"Wallpaper Engine","WallpaperEngine"},{"极品飞车","NeedForSpeed"},{"小小梦魇","LittleNightmares"},{"小红书开发者工具","RedNote"},{"汽水音乐","SodaMusic"},{"沪深观盘","StockView"},{"王国：两位君主","Kingdom"},{"给梨加速器","GLAccel"},{"豆包浏览器","DoubaoBrowser"},{"豆包","Doubao"},{"Creative App","CreativeApp"},{"Creative.App","CreativeApp"},{"EALauncher","EA"},{"NVIDIA App","Nvidia"},{"哔哩哔哩","Bilibili"},{"QQ音乐","QQMusic"},{"夸克","Quark"},{"wpscloudsvr","WPS"},{"et","WPS"},{"wpp","WPS"},{"钉钉","DingTalk"},{"飞书","Feishu"},{"Lark","Feishu"},{"百度网盘","BaiduNetdisk"},{"cloudmusic","NetEaseMusic"},{"网易云音乐","NetEaseMusic"},{"wemeetapp","TencentMeeting"},{"腾讯会议","TencentMeeting"},{"obs64","OBS"},{"obs32","OBS"},{"msedge","Edge"},{"msedge_proxy","Edge"},{"winword","Word"},{"powerpnt","PowerPoint"},{"olk","Outlook"},{"ms-teams","Teams"},{"Weixin","WeChat"},{"微信","WeChat"},{"adobe premiere pro","Premiere"},{"EpicGamesLauncher","Epic"},{"Code","VSCode"},{"devenv","VisualStudio"},{"记事本","Notepad"},{"Visual Studio Code","VSCode"},{"Visual Studio","VisualStudio"},{"谷歌浏览器","Chrome"},{"火狐浏览器","Firefox"}};
 static string Match(string name)=>Alias.GetValueOrDefault(name)??Names.FirstOrDefault(n=>n.Equals(name,StringComparison.OrdinalIgnoreCase));
 public static bool IsThemeTarget(string path) =>
     IsShortcut(path) && FolderTarget(path) == null;
 public static string FolderTarget(string path)
 {
     if (Directory.Exists(path)) return path;
     if (!string.Equals(Path.GetExtension(path), ".lnk", StringComparison.OrdinalIgnoreCase)) return null;
     object shell = null, link = null;
     try
     {
         shell = Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell", true));
         link = ((dynamic)shell).CreateShortcut(path);
         string target = ((dynamic)link).TargetPath;
         return Directory.Exists(target) ? target : null;
     }
     catch (COMException) { return null; }
     finally
     {
         if (link != null) Marshal.FinalReleaseComObject(link);
         if (shell != null) Marshal.FinalReleaseComObject(shell);
     }
 }
 public static bool IsShortcut(string path)=>new[]{".url",".lnk"}.Contains(Path.GetExtension(path),StringComparer.OrdinalIgnoreCase); public static bool Writable(string path){if(Directory.Exists(path))return !Path.GetDirectoryName(path).Equals(Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory),StringComparison.OrdinalIgnoreCase);try{using var probe=File.Open(path,FileMode.Open,FileAccess.Write,FileShare.ReadWrite);return true;}catch(UnauthorizedAccessException){return false;}catch(IOException){return false;}} public static string Resolve(string path){
 if(Directory.Exists(path))return "Folder";
 if(!IsShortcut(path))return Path.GetExtension(path).Equals(".exe",StringComparison.OrdinalIgnoreCase)?Label(Path.GetFileNameWithoutExtension(path)):null;string label=Path.GetFileNameWithoutExtension(path);if(Path.GetExtension(path).Equals(".url",StringComparison.OrdinalIgnoreCase))return Label(label);
 dynamic shell=null,link=null;
 try{shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell",true));link=shell.CreateShortcut(path);string target=link.TargetPath;string exe=Path.GetFileNameWithoutExtension(target)??"";string byExe=Match(exe);if(byExe=="Doubao" && Label(label)=="DoubaoBrowser")return "DoubaoBrowser";if(byExe!=null)return byExe;string args=link.Arguments??"";foreach(System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(args,@"[\w.-]+\.exe\b",System.Text.RegularExpressions.RegexOptions.IgnoreCase)){string wrapped=Match(Path.GetFileNameWithoutExtension(m.Value));if(wrapped!=null)return wrapped;}var byLabel=Label(label);if(byLabel!=null)return byLabel;foreach(var segment in target.Split(Path.DirectorySeparatorChar).Reverse()){var id=Match(segment);if(id!=null)return id;}}catch(COMException){}finally{if(link!=null)Marshal.FinalReleaseComObject(link);if(shell!=null)Marshal.FinalReleaseComObject(shell);}
 return Label(label); } static string Label(string label){
 return Match(label)??Alias.Where(a=>a.Key.Length>=2 && a.Key.Any(c=>c>127) && label.Contains(a.Key,StringComparison.OrdinalIgnoreCase)).OrderByDescending(a=>a.Key.Length).Select(a=>a.Value).FirstOrDefault()??Names.Where(n=>n!="EA").Where(n=>n!="QQ" || !label.StartsWith("QQ音乐",StringComparison.OrdinalIgnoreCase)).OrderByDescending(n=>n.Length).FirstOrDefault(n=>label.Contains(n,StringComparison.OrdinalIgnoreCase));
 }
}






