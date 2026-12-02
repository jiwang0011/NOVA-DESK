using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
namespace NovaDesk;
partial class Board
{
 void BuildWorkbenchHome(DockPanel outer, DeskState s)
 {
 var cols=new Grid();outer.Children.Add(cols);foreach(int weight in new[]{3,5,3})cols.ColumnDefinitions.Add(new(){Width=new GridLength(weight,GridUnitType.Star)});
 StackPanel Card(int col,string title){var panel=new StackPanel();panel.Children.Add(new TextBlock{Text=title,FontSize=20,Margin=new Thickness(0,0,0,16)});var border=new Border{CornerRadius=new CornerRadius(18),Background=Glass,Padding=new Thickness(18),Margin=new Thickness(7),Child=new ScrollViewer{Content=panel,VerticalScrollBarVisibility=ScrollBarVisibility.Auto}};Grid.SetColumn(border,col);cols.Children.Add(border);return panel;}
 var left=Card(0,"今日待办");var input=new TextBox{Height=32};left.Children.Add(Field(input));left.Children.Add(Btn("添加待办",()=>{if(string.IsNullOrWhiteSpace(input.Text))return;s.Tasks.Add(input.Text.Trim());s.Save();input.Clear();ShowTasks();}));left.Children.Add(tasks);left.Children.Add(Month());ShowTasks();
 var mid=Card(1,"文件管理");BuildWorkbench(mid); var right=Card(2,"快速备忘");var note=new TextBox{Text=s.Note,AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,MinHeight=160};note.Background=Brushes.Transparent;note.Foreground=Brushes.White;note.BorderThickness=new Thickness(0);note.Padding=new Thickness(12);right.Children.Add(new Border{CornerRadius=new CornerRadius(14),Background=Glass,Child=note});right.Children.Add(Btn("保存备忘",()=>{s.Note=note.Text;s.Save();}));
 }
}