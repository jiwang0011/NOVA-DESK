using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using NovaDesk;
class Program
{
    [STAThread] static void Main(string[] args)
    {
        var app=new Application();
        var studio=new StudioWindow();
        if(studio.FindName("Scenery") is not Image { Source: System.Windows.Media.Imaging.BitmapSource })
            throw new Exception("Main window background missing");
        if(studio.FindResource("Glass") is not Style) throw new Exception("Layout resource missing");
        var gallery=(Grid)studio.FindName("Gallery");
        if(gallery.Children.Count!=0) throw new Exception("Gallery failed");
        if(((Panel)studio.FindName("MarketRows")).Children.Count==0) throw new Exception("Downloads failed");
        var market=(Panel)studio.FindName("MarketRows");
        var orbit=market.Children.Cast<Border>().Single(b=>((DockPanel)b.Child).Children.OfType<TextBlock>().Any(t=>t.Text=="星轨花园"));
        var preview=((DockPanel)orbit.Child).Children.OfType<Grid>().First();
        var wallpaper=(System.Windows.Media.Imaging.BitmapSource)preview.Children.OfType<Image>().First().Source;
        if(wallpaper==null || wallpaper.PixelWidth>720) throw new Exception("Offline Orbit thumbnail missing or oversized");
        Console.WriteLine($"Offline Orbit preview {wallpaper.PixelWidth}x{wallpaper.PixelHeight}");
        var asm=typeof(StudioWindow).Assembly;
        var state=Activator.CreateInstance(asm.GetType("NovaDesk.DeskState",true)!);
        for(int mode=0;mode<5;mode++){
            var board=(Window)Activator.CreateInstance(asm.GetType("NovaDesk.Board",true)!, state,mode)!;
            if(board.Content is not DockPanel) throw new Exception("Mode "+mode);
            board.Close();
        }
        foreach(var themeId in new[]{"PLUSH WORLD","CARTOON WORLD","CYBER TECH","LUXURY SILVER","ALPINE LAKE","AURORA NIGHT","LILAC SKY"}){
            state.GetType().GetProperty("Theme")!.SetValue(state,themeId);
            var board=(Window)Activator.CreateInstance(asm.GetType("NovaDesk.Board",true)!,state,3)!;
            if(board.Background is not System.Windows.Media.ImageBrush { ImageSource: System.Windows.Media.Imaging.BitmapSource })
                throw new Exception("Monitor background missing for "+themeId);
            board.Close();
        }
        Console.WriteLine("Verified main window and all seven shared monitor backgrounds.");
        if(args.Length>0){
            // Exercise the same download, cache and uninstall code used by the window.
            var library=Assembly.Load("NovaDesk.Themes").GetType("NovaDesk.ThemeLibrary",true)!;
            string theme=System.IO.Path.GetFileNameWithoutExtension(args[0]).Replace("-"," ");
            bool Installed()=>(bool)library.GetMethod("Installed")!.Invoke(null,new object[]{theme})!;
            var entries=(System.Collections.IDictionary)library.GetField("Downloads",BindingFlags.Static|BindingFlags.NonPublic)!.GetValue(null)!;
            var original=entries[theme]!;
            var server=new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback,0);
            server.Start();
            try {
                var port=((System.Net.IPEndPoint)server.LocalEndpoint).Port;
                var data=System.IO.File.ReadAllBytes(args[0]);
                var entry=Activator.CreateInstance(original.GetType(),theme,theme,$"http://127.0.0.1:{port}/theme.zip",Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(data)),null)!;
                entries[theme]=entry;
                var serving=Task.Run(async ()=>{
                    using var client=await server.AcceptTcpClientAsync();
                    using var stream=client.GetStream();
                    using var reader=new System.IO.StreamReader(stream,leaveOpen:true);
                    while(!string.IsNullOrEmpty(await reader.ReadLineAsync())){}
                    await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes($"HTTP/1.1 200 OK\r\nContent-Length: {data.Length}\r\nConnection: close\r\n\r\n"));
                    await stream.WriteAsync(data);
                });
                library.GetMethod("Uninstall")!.Invoke(null,new object[]{theme});
                if(Installed())throw new Exception("Uninstall failed");
                Task.Run(async()=>await (Task)library.GetMethod("Download")!.Invoke(null,new object[]{theme})!).GetAwaiter().GetResult();
                serving.GetAwaiter().GetResult();
                if(!Installed())throw new Exception("Reinstall failed");
                var assets=(string)library.GetMethod("Assets")!.Invoke(null,new object[]{theme})!;
                state.GetType().GetProperty("Theme")!.SetValue(state,theme);
                for(int mode=0;mode<5;mode++){
                    var themed=(Window)Activator.CreateInstance(asm.GetType("NovaDesk.Board",true)!,state,mode)!;
                    themed.Close();
                }
                var diskBytes=new System.IO.DirectoryInfo(assets).EnumerateFiles("*",System.IO.SearchOption.AllDirectories).Sum(f=>f.Length);
                library.GetMethod("Uninstall")!.Invoke(null,new object[]{theme});
                if(Installed() || System.IO.Directory.Exists(assets))throw new Exception("Downloaded copy remained installed");
                Console.WriteLine($"Removed downloaded directory containing {diskBytes:N0} bytes");
                Console.WriteLine("PASS bundled uninstall, verified re-download and downloaded copy removal.");
            } finally {server.Stop();}
        }
        studio.Close();
        Console.WriteLine("Verified gallery, downloads, layout and five mode constructors.");
    }
}
