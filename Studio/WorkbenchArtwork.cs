using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace NovaDesk;

enum WorkbenchLocation { Desktop, Documents, Pictures, Video, Computer }

static class WorkbenchArtwork
{
    static readonly Dictionary<(string, WorkbenchLocation), ImageSource> Cache = new();

    public static ImageSource Get(string theme, WorkbenchLocation location)
    {
        var key = (theme, location);
        if (Cache.TryGetValue(key, out var icon)) return icon;

        var file = Path.Combine(AppContext.BaseDirectory, "Themes", theme, "Workbench", location + ".png");
        if (!File.Exists(file))
            file = Path.Combine(AppContext.BaseDirectory, "Themes", "PLUSH WORLD", "Workbench", location + ".png");

        var bitmap = new BitmapImage(new Uri(file));
        bitmap.Freeze();
        Cache.Add(key, bitmap);
        return bitmap;
    }
}
