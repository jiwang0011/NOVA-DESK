using System.IO;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
namespace NovaDesk;

partial class Board
{
 void BuildMinimalFiles(DockPanel outer)
 {
     var section = new DockPanel { MaxWidth = 780, VerticalAlignment = VerticalAlignment.Center };
     var tabs = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 0, 0, 10) };
     DockPanel.SetDock(tabs, Dock.Top);
     section.Children.Add(tabs);
     Button all = null, folders = null;
     void Show(bool onlyFolders)
     {
         foldersOnly = onlyFolders;
         all.Opacity = onlyFolders ? .65 : 1;
         folders.Opacity = onlyFolders ? 1 : .65;
         ShowFiles();
     }
     all = Btn("桌面项目", () => Show(false));
     folders = Btn("文件夹", () => Show(true));
     tabs.Children.Add(all);
     tabs.Children.Add(folders);
     section.Children.Add(new ScrollViewer { Content = files, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
     outer.Children.Add(section);
     Activated += (s, e) => Show(foldersOnly);
     Show(false);
 }
}
