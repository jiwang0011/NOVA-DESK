using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;

namespace NovaDesk;

static class ThemeLibrary
{
    static readonly HttpClient Client = new();
    internal record Entry(string Id,string Title,string Url,string Hash,string Preview=null);
    internal static Entry[] Catalog=System.Text.Json.JsonSerializer.Deserialize<Entry[]>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"theme-catalog.json")))!;
    static readonly Dictionary<string,Entry> Downloads=Catalog.Where(x=>x.Url!=null).ToDictionary(x=>x.Id);    static string Cache
    {
        get
        {
            var app = new FileInfo(Environment.ProcessPath!).Directory!;
            var root = app.Parent?.Name == "versions" ? app.Parent.Parent! : app;
            return Path.Combine(root.FullName, "Themes");
        }
    }
    static readonly string FeedCache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Nova Desk","catalog-cache.json");
    static ThemeLibrary()
    {
        try { if(File.Exists(FeedCache)) Merge(File.ReadAllText(FeedCache)); }
        catch(IOException) {} catch(System.Text.Json.JsonException) {} catch(UnauthorizedAccessException) {}
    }
    static void Merge(string json)
    {
        var all=Catalog.ToDictionary(x=>x.Id);
        foreach(var item in System.Text.Json.JsonSerializer.Deserialize<Entry[]>(json) ?? Array.Empty<Entry>())
        {
            if(item?.Id==null || item.Hash==null || string.IsNullOrWhiteSpace(item.Title) ||
               !System.Text.RegularExpressions.Regex.IsMatch(item.Id,@"\A[A-Z0-9][A-Z0-9 _-]{0,63}\z") ||
               !System.Text.RegularExpressions.Regex.IsMatch(item.Hash,@"\A[0-9A-F]{64}\z") ||
               item.Url?.StartsWith("https://github.com/jiwang0011/NOVA-DESK/releases/download/",StringComparison.Ordinal)!=true ||
               (all.TryGetValue(item.Id,out var prior) && prior.Url==null)) continue;
            // A cached feed may still point to the retired standalone theme releases.
            if (item.Url.Contains("/theme-orbit-bloom-2/",StringComparison.Ordinal) ||
                item.Url.Contains("/theme-feel-the-wind/",StringComparison.Ordinal)) continue;
            all[item.Id]=Downloads[item.Id]=item;
        }
        Catalog=all.Values.ToArray();
    }
    public static async Task Refresh()
    {
        var json=await Client.GetStringAsync("https://raw.githubusercontent.com/jiwang0011/NOVA-DESK/main/Studio/theme-catalog.json");
        Merge(json);
        Directory.CreateDirectory(Path.GetDirectoryName(FeedCache)!);
        var temp=FeedCache+Guid.NewGuid();
        File.WriteAllText(temp,json);
        File.Move(temp,FeedCache,true);
    }
    static string ThemeRoot(string theme) => Path.Combine(Cache, theme);
    static string Removed(string theme) => Path.Combine(ThemeRoot(theme), ".uninstalled");
    static string DownloadPath(Entry entry) => Path.Combine(ThemeRoot(entry.Id),entry.Hash);
    static bool HasFiles(string directory) => File.Exists(Path.Combine(directory,"Folder.ico"));
    public static string Assets(string theme)
    {
        var bundled=Path.Combine(AppContext.BaseDirectory,"Themes",theme);
        if(!Downloads.TryGetValue(theme,out var entry)) return bundled;
        var downloaded=DownloadPath(entry);
        if(File.Exists(Removed(theme)) || HasFiles(downloaded)) return downloaded;
        return HasFiles(bundled) ? bundled : downloaded;
    }
    public static bool Installed(string theme) => !File.Exists(Removed(theme)) && HasFiles(Assets(theme));
    public static void Uninstall(string theme)
    {
        var entry=Downloads[theme];
        var root=Directory.CreateDirectory(ThemeRoot(entry.Id));
        if(root.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new IOException("主题路径指向其他目录。");
        File.WriteAllText(Removed(theme),"");
        foreach(var version in root.EnumerateDirectories())
        {
            if(System.Text.RegularExpressions.Regex.IsMatch(version.Name,@"\A[A-Fa-f0-9]{64}\z") &&
                !version.Attributes.HasFlag(FileAttributes.ReparsePoint))
                Directory.Delete(version.FullName,true);
        }
    }
    public static async Task Download(string theme)
    {
        if (Installed(theme)) return;
        var entry = Downloads[theme];
        Directory.CreateDirectory(Cache);
        var stage = Directory.CreateDirectory(Path.Combine(Cache, Guid.NewGuid().ToString())).FullName;
        try
        {
            var zip = Path.Combine(stage, "theme.zip");
            using (var input = await Client.GetStreamAsync(entry.Url))
            using (var output = File.Create(zip)) await input.CopyToAsync(output);
            using (var input = File.OpenRead(zip))
                if (Convert.ToHexString(await SHA256.HashDataAsync(input)) != entry.Hash)
                    throw new InvalidDataException("主题文件校验失败，请重新下载。");
            var extracted = Path.Combine(stage, "files");
            await Task.Run(() => ZipFile.ExtractToDirectory(zip, extracted));
            if (!HasFiles(extracted)) throw new InvalidDataException("主题缺少图标。");
            var target=DownloadPath(entry);
            Directory.CreateDirectory(ThemeRoot(theme));
            try { Directory.Move(extracted, target); }
            catch (IOException) when (HasFiles(target)) { }
            File.Delete(Removed(theme));
        }
        finally { Directory.Delete(stage, true); }
    }
}




