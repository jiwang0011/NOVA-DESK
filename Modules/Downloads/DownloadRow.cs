using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace NovaDesk;

internal static class DownloadRow
{
    internal static FrameworkElement Create(string title, bool installed, ImageSource wallpaper, Func<string,ImageSource> icon, Style style, RoutedEventHandler clicked, RoutedEventHandler uninstall)
    {
        var row=new DockPanel();
        var preview=new Grid {Width=236,Height=124,ClipToBounds=true};
        preview.Children.Add(new Image {Source=wallpaper,Stretch=System.Windows.Media.Stretch.UniformToFill});
        var icons=new System.Windows.Controls.Primitives.UniformGrid {Rows=2,Columns=2,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(8)};
        foreach(var id in new[]{"RecycleEmpty","WPS","Chrome","Feishu"})
            icons.Children.Add(new Image {Width=28,Height=28,Margin=new Thickness(2),Source=icon(id)});
        preview.Children.Add(icons);
        DockPanel.SetDock(preview,Dock.Left);
        row.Children.Add(preview);
        
        var action=new Button {Content=installed?"在本地查看":"下载主题",Style=style,VerticalAlignment=VerticalAlignment.Center};
        System.Windows.Automation.AutomationProperties.SetName(action,(installed?"查看主题 ":"下载主题 ")+title);
        action.Click += clicked;
        DockPanel.SetDock(action,Dock.Right);
        row.Children.Add(action);
        if(installed && uninstall!=null){
            var remove=new Button{Content="卸载主题",Style=style,VerticalAlignment=VerticalAlignment.Center};
            System.Windows.Automation.AutomationProperties.SetName(remove,"卸载主题 "+title);
            remove.Click+=uninstall;
            DockPanel.SetDock(remove,Dock.Right);
            row.Children.Add(remove);
        }
        row.Children.Add(new TextBlock {Text=title,FontSize=22,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(20,0,0,0)});
        return new Border {Child=row,Background=new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromArgb(212,24,48,69)),CornerRadius=new CornerRadius(14),Padding=new Thickness(12),Margin=new Thickness(0,0,0,12)};
    }
}