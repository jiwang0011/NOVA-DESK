using System.IO;
using System.Windows.Media.Imaging;

namespace NovaDesk;

internal static class Thumbnail
{
    internal static BitmapImage Read(string file,int width)
    {
        try
        {
            using var stream=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
            var image=new BitmapImage();
            image.BeginInit();
            image.CacheOption=BitmapCacheOption.OnLoad;
            image.DecodePixelWidth=width;
            image.StreamSource=stream;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch(IOException){return null;}
        catch(UnauthorizedAccessException){return null;}
        catch(NotSupportedException){return null;}
    }
}
