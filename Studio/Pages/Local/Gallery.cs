using System.IO;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
namespace NovaDesk;

public partial class StudioWindow
{
    void LocalPage(object sender,RoutedEventArgs e)
    {
        bool open = Market.Visibility == Visibility.Visible || sender != LibraryTab;
        Market.Visibility=open?Visibility.Collapsed:Visibility.Visible;
        StorePage.Visibility=LocalTools.Visibility=open?Visibility.Visible:Visibility.Collapsed;
        StudioPage.Visibility=Visibility.Collapsed;
        LibraryTab.Content=open?"主题下载":"本地";
        DrawCards();
    }
    void IconsPage(object sender,RoutedEventArgs e)
    {
        StudioPage.Visibility=Visibility.Visible;
        StorePage.Visibility=Visibility.Collapsed;
    }

    int first;
    void Prev(object o,RoutedEventArgs e){if(Packs.Items.Count==0)return;first=(first+Packs.Items.Count-1)%Packs.Items.Count;DrawCards();}
    void Next(object o,RoutedEventArgs e){if(Packs.Items.Count==0)return;first=(first+1)%Packs.Items.Count;DrawCards();}
    void DrawCards(bool refreshMarket=false){
      var packs=Packs.ItemsSource?.Cast<string>().Where(ThemeLibrary.Installed).ToArray()??Array.Empty<string>();if(refreshMarket || MarketRows.Children.Count==0){MarketRows.Children.Clear(); foreach(var entry in ThemeLibrary.Catalog.OrderByDescending(x=>x.Url!=null)) MarketRows.Children.Add(ThemeRow(entry));}Gallery.Children.Clear();if(packs.Length==0)return;for(int i=0;i<3;i++){string pack=packs[(first+i)%packs.Length];var card=GalleryCard.Create(pack,ThemeLibrary.Catalog.First(x=>x.Id==pack).Title,i,file=>Pic(pack,file));card.Click+=(s,e)=>{Packs.SelectedItem=pack;IconsPage(s,e);};Grid.SetColumn(card,i==0?0:1);Grid.SetRow(card,i==2?1:0);Grid.SetRowSpan(card,i==0?2:1);Gallery.Children.Add(card);}
    }
}
