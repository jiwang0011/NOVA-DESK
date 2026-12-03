using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NovaDesk;

enum WorkbenchLocation { Desktop, Documents, Pictures, Video, Computer }

static class WorkbenchArtwork
{
    static readonly Dictionary<(string, WorkbenchLocation), ImageSource> Cache = new();

    public static void Release(string theme)
    {
        foreach(var location in Enum.GetValues<WorkbenchLocation>()) Cache.Remove((theme,location));
    }

    public static ImageSource Get(string theme, WorkbenchLocation location)
    {
        var key = (theme, location);
        if (Cache.TryGetValue(key, out var icon)) return icon;

        var file = Path.Combine(ThemeLibrary.Assets(theme), "Workbench", location + ".png");
        if (!File.Exists(file))
            file = Path.Combine(AppContext.BaseDirectory, "Themes", "PLUSH WORLD", "Workbench", location + ".png");

        if(!File.Exists(file)) return null;
        using var stream=File.OpenRead(file);
        var bitmap=new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption=BitmapCacheOption.OnLoad;
        bitmap.DecodePixelWidth=128;
        bitmap.StreamSource=stream;
        bitmap.EndInit();
        bitmap.Freeze();
        Cache.Add(key, bitmap);
        return bitmap;
    }
}

