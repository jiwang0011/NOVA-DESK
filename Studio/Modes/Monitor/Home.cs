using System.IO;
using System.Windows.Media.Imaging;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace NovaDesk;
partial class Board
{
    void BuildMonitorHome(DockPanel outer, StackPanel header, string assets)
    {
        bool hasIcons = new[]{"Cpu","Gpu","Ram","Network"}.All(key => File.Exists(Path.Combine(assets,"Monitor",key+".png")));
        bool orbit = state.Theme == "ORBIT BLOOM" && hasIcons;
        bool rose = Rose && hasIcons && File.Exists(Path.Combine(assets,"Monitor.jpg"));
        if (!orbit)
        {
            var image = rose ? Path.Combine(assets,"Monitor.jpg") : Path.Combine(AppContext.BaseDirectory,"Themes","CYBER TECH","Monitor.png");
            Background = new ImageBrush(new BitmapImage(new Uri(image))) { Stretch=Stretch.UniformToFill };
        }
        clock.FontSize=64;
        header.HorizontalAlignment=HorizontalAlignment.Right;
        outer.Children.Add(new PerformancePanel(orbit,rose));
    }
}