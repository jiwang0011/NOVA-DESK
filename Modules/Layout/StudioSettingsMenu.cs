using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace NovaDesk;

internal static class StudioSettingsMenu
{
    internal static void Open(Window owner,Button anchor,Style buttonStyle,bool autoStart,
        Action<bool> setAutoStart,string currentStyle,Func<string,Task> setStyle)
    {
        var panel=new StackPanel();
        var popup=new Popup{PlacementTarget=anchor,Placement=PlacementMode.Bottom,StaysOpen=false,
            AllowsTransparency=true,Child=new Border{Child=panel,Padding=new Thickness(10),
            CornerRadius=new CornerRadius(14),Background=Brushes.DarkSlateGray}};
        var start=new CheckBox{Content="登录 Windows 时启动",Foreground=Brushes.White,Margin=new Thickness(8),IsChecked=autoStart};
        start.Click+=(_,_)=>setAutoStart(start.IsChecked==true);
        panel.Children.Add(start);
        panel.Children.Add(new TextBlock{Text="普通桌面任务栏",Foreground=Brushes.LightBlue,Margin=new Thickness(8,12,8,5)});
        foreach(var (style,label) in new[]{("System","系统原貌"),("Clear","清透"),("Satin","暖银缎面"),("Graphite","石墨磨砂")})
        {
            var button=new Button{Content=(currentStyle==style?"✓  ":"")+label,Style=buttonStyle,Margin=new Thickness(0,3,0,0)};
            button.Click+=async (_,_)=>{
                popup.IsOpen=false;
                try{await setStyle(style);}catch(Exception ex){MessageBox.Show(owner,ex.Message);}
            };
            panel.Children.Add(button);
        }
        popup.IsOpen=true;
    }
}
