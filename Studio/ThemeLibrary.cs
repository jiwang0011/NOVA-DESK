using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;

namespace NovaDesk;

static class ThemeLibrary
{
    static readonly HttpClient Client = new();
    internal record Entry(string Id,string Title,string Url,string Hash);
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
    static string DownloadAssets(Entry entry) => Path.Combine(Cache, entry.Id, entry.Hash);
    public static string Assets(string theme)
    {
        if (!Downloads.TryGetValue(theme, out var entry))
            return Path.Combine(AppContext.BaseDirectory, "Themes", theme);
        var desired = DownloadAssets(entry);
        if (File.Exists(Path.Combine(desired, "Folder.ico"))) return desired;
        var versions = Path.GetDirectoryName(desired)!;
        if (Directory.Exists(versions))
            foreach (var old in Directory.EnumerateDirectories(versions))
                if (File.Exists(Path.Combine(old, "Folder.ico"))) return old;
        return desired;
    }
    public static bool Installed(string theme) => File.Exists(Path.Combine(
        Downloads.TryGetValue(theme, out var entry) ? DownloadAssets(entry) : Assets(theme), "Folder.ico"));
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
            Directory.CreateDirectory(Path.GetDirectoryName(DownloadAssets(entry))!);
            try { Directory.Move(extracted, DownloadAssets(entry)); }
            catch (IOException) when (Installed(theme)) { }
        }
        finally { Directory.Delete(stage, true); }
    }
}




