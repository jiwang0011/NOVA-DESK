using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace NovaDesk;
partial class Board
{
    void BuildClockHome(DockPanel outer, StackPanel header, StackPanel foot, bool night)
    {
        if(night)
        {
            foot.Children.Remove(focus);
            Background=new SolidColorBrush(Color.FromRgb(13,18,30));
            clock.Foreground=Brushes.LightSlateGray;
        }
        outer.Children.Remove(header);
        header.VerticalAlignment=VerticalAlignment.Center;
        outer.Children.Add(header);
    }
}