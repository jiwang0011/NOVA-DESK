using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;

namespace NovaDesk;

static class ThemeLibrary
{
    static readonly HttpClient Client = new();
    internal record Entry(string Id,string Title,string Url,string Hash);
    internal static readonly Entry[] Catalog=System.Text.Json.JsonSerializer.Deserialize<Entry[]>(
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
    public static string Assets(string theme) => Downloads.TryGetValue(theme, out var hash)
        ? Path.Combine(Cache, theme, hash.Hash) : Path.Combine(AppContext.BaseDirectory, "Themes", theme);
    public static bool Installed(string theme) => File.Exists(Path.Combine(Assets(theme), "Folder.ico"));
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
            Directory.CreateDirectory(Path.GetDirectoryName(Assets(theme))!);
            try { Directory.Move(extracted, Assets(theme)); }
            catch (IOException) when (Installed(theme)) { }
        }
        finally { Directory.Delete(stage, true); }
    }
}



