using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;

record Art(string Name,string Image,string Icon){public BitmapImage Preview=>Thumbnail.Read(Image,80);public string Label=>Name switch{"Vivado"=>"逻辑工坊","GLAccel"=>"疾速梨","StockView"=>"行情观察","DevCpp"=>"代码终端","Digital"=>"数字电路","CreativeApp"=>"声音控制台","RedNote"=>"红色手记","LittleNightmares"=>"雨衣旅人","LayersOfFear"=>"画中迷境","Kingdom"=>"双冠王国","WallpaperEngine"=>"风景放映机",_=>Name};}
class StudioModel:INotifyPropertyChanged{
    public event PropertyChangedEventHandler PropertyChanged;
    public string Theme{get;set;}="PLUSH WORLD"; public string Assets=>ThemeLibrary.Assets(Theme);
    public string Wallpaper=>Path.Combine(Assets,"Wallpaper.jpg");
    public BitmapImage WallpaperPreview=>Thumbnail.Read(Wallpaper,720);
    public Art[] Icons=>(Directory.Exists(Assets)?Directory.GetFiles(Assets,"*.ico"):Array.Empty<string>()).Where(p=>Theme is "ORBIT BLOOM" or "FEEL THE WIND" || AppIcons.Names.Contains(Path.GetFileNameWithoutExtension(p)) || Path.GetFileNameWithoutExtension(p) == "Folder" || Path.GetFileNameWithoutExtension(p).StartsWith("Recycle") || (Theme=="PLUSH WORLD" && "Downloads RecycleEmpty RecycleFull Browser Computer Music Controller Pictures Cloud Mail Video".Split().Contains(Path.GetFileNameWithoutExtension(p)))).OrderBy(p=>Array.IndexOf(AppIcons.Names,Path.GetFileNameWithoutExtension(p))<0?1:0).ThenBy(p=>p).Select(p=>new Art(Path.GetFileNameWithoutExtension(p),Path.ChangeExtension(p,".png"),p)).ToArray();    public Art Selected{get;set;}
    string status="应用整套主题会更换壁纸和应用快捷方式图标。文件夹可通过「替换桌面图标」单独设置。";
    public string Status{get=>status;set{status=value;PropertyChanged?.Invoke(this,new(nameof(Status)));}}
    public StudioModel(){Theme=(ThemeLibrary.Catalog.FirstOrDefault(e=>ThemeLibrary.Installed(e.Id))?.Id??"");Selected=Icons.FirstOrDefault();}
}
