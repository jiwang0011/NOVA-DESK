using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace NovaDesk;

internal static class GalleryCard
{
    internal static Button Create(string pack,string title,int i,Func<string,ImageSource> pic)
    {
var surface=new Grid{ClipToBounds=true};
surface.Background=new System.Windows.Media.ImageBrush(pic("Wallpaper.jpg")){Stretch=System.Windows.Media.Stretch.UniformToFill,AlignmentX=System.Windows.Media.AlignmentX.Right};
var symbols=new System.Windows.Controls.Primitives.UniformGrid{Columns=2,Width=i==0?98:66,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(14)};foreach(var symbol in new[]{"RecycleEmpty","WPS","Chrome","Feishu"})symbols.Children.Add(new Image{Source=pic(symbol+".png"),Height=i==0?43:28,Margin=new Thickness(2)});surface.Children.Add(symbols);var labels=new StackPanel{VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(i==0?30:18,0,12,i==0?30:16)};

labels.Children.Add(new TextBlock{Text=pack,FontSize=i==0?15:11,FontFamily=new System.Windows.Media.FontFamily("Bahnschrift"),Foreground=System.Windows.Media.Brushes.LightCyan});
labels.Children.Add(new TextBlock{Text=title,FontSize=i==0?42:24,FontWeight=FontWeights.Light,Foreground=System.Windows.Media.Brushes.White});
surface.Children.Add(new Border{Background=new System.Windows.Media.LinearGradientBrush(System.Windows.Media.Colors.Transparent,System.Windows.Media.Color.FromArgb(220,10,23,40),90),Height=i==0?165:90,VerticalAlignment=VerticalAlignment.Bottom});surface.Children.Add(labels);
var card=new Button{Content=surface,Padding=new Thickness(0),Margin=new Thickness(5),ToolTip="查看"+title,Cursor=System.Windows.Input.Cursors.Hand};
var frame=new FrameworkElementFactory(typeof(ContentPresenter));frame.SetValue(FrameworkElement.HorizontalAlignmentProperty,HorizontalAlignment.Stretch);frame.SetValue(FrameworkElement.VerticalAlignmentProperty,VerticalAlignment.Stretch);card.Template=new ControlTemplate(typeof(Button)){VisualTree=frame};
surface.SizeChanged+=(s,e)=>surface.Clip=new System.Windows.Media.RectangleGeometry(new Rect(e.NewSize),16,16);
        return card;
    }
}