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
 static readonly System.Globalization.ChineseLunisolarCalendar Lunar = new();
 static string DateCaption(DateTime date)
 {
     string holiday = (date.Month,date.Day) switch {
         (1,1)=> "元旦", (5,1)=> "劳动节", (10,1)=> "国庆节", _=>null
     };
     if(holiday != null) return holiday;
     if(date < Lunar.MinSupportedDateTime || date > Lunar.MaxSupportedDateTime) return "";
     int year=Lunar.GetYear(date), month=Lunar.GetMonth(date), day=Lunar.GetDayOfMonth(date);
     int leap=Lunar.GetLeapMonth(year);
     bool intercalary=month==leap;
     if(leap>0 && month>=leap) month--;
     if(!intercalary){
         holiday=(month,day) switch {
             (1,1)=> "春节",(1,15)=> "元宵",(5,5)=> "端午",(7,7)=> "七夕",
             (8,15)=> "中秋",(9,9)=> "重阳",(12,8)=> "腊八",_=>null
         };
         if(holiday!=null) return holiday;
     }
     if(month==12 && day>=29 && date.AddDays(1)<=Lunar.MaxSupportedDateTime && Lunar.GetYear(date.AddDays(1))!=year) return "除夕";
     if(day==1) return (intercalary?"闰":"")+"正二三四五六七八九十冬腊"[month-1]+"月";
     if(day%10==0) return day switch {10=>"初十",20=>"二十",_=>"三十"};
     return (day<10?"初":day<20?"十":"廿")+"一二三四五六七八九"[day%10-1];
 }
 FrameworkElement Month()
 {
     var panel=new StackPanel{Margin=new Thickness(0,16,0,0)};
     var month=DateTime.Today.AddDays(1-DateTime.Today.Day);
     void Edit(DateTime date,string key)
     {
         var dialog=new Window{Title=date.ToString("yyyy年M月d日")+" · 日期备注",Owner=this,
             WindowStartupLocation=WindowStartupLocation.CenterOwner,Width=380,Height=290,
             ResizeMode=ResizeMode.NoResize,Background=new SolidColorBrush(Color.FromRgb(40,43,57)),Foreground=Brushes.White};
         var body=new DockPanel{Margin=new Thickness(20)};
         dialog.Content=body;
         var heading=new TextBlock{Text=date.ToString("M月d日")+"   "+DateCaption(date),FontSize=20,Margin=new Thickness(0,0,0,14)};
         DockPanel.SetDock(heading,Dock.Top);body.Children.Add(heading);
         var editor=new TextBox{Text=state.DateNotes.GetValueOrDefault(key,""),AcceptsReturn=true,TextWrapping=TextWrapping.Wrap,Padding=new Thickness(8),VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
         var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right};
         DockPanel.SetDock(actions,Dock.Bottom);body.Children.Add(actions);
         var cancel=Btn("取消",()=>dialog.Close());cancel.IsCancel=true;actions.Children.Add(cancel);
         actions.Children.Add(Btn("保存",()=>{
             var previous=state.DateNotes;
             state.DateNotes=new(previous);
             if(string.IsNullOrWhiteSpace(editor.Text)) state.DateNotes.Remove(key);
             else state.DateNotes[key]=editor.Text.Trim();
             try{state.Save();}catch{state.DateNotes=previous;throw;}
             dialog.Close();Draw();
         }));
         body.Children.Add(editor);dialog.Loaded+=(_,_)=>editor.Focus();dialog.ShowDialog();
     }
     void Draw()
     {
         panel.Children.Clear();
         var nav=new DockPanel();panel.Children.Add(nav);
         var prev=Btn("‹",()=>{month=month.AddMonths(-1);Draw();});
         prev.IsEnabled=month>DateTime.MinValue;nav.Children.Add(prev);
         var next=Btn("›",()=>{month=month.AddMonths(1);Draw();});
         next.IsEnabled=month.Year<9999 || month.Month<12;DockPanel.SetDock(next,Dock.Right);nav.Children.Add(next);
         nav.Children.Add(new TextBlock{Text=month.ToString("yyyy年 M月"),FontSize=17,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
         var days=new System.Windows.Controls.Primitives.UniformGrid{Columns=7};
         panel.Children.Add(days);
         foreach(char c in "一二三四五六日") days.Children.Add(new TextBlock{Text=c.ToString(),HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center,Opacity=.72});
         int skip=((int)month.DayOfWeek+6)%7;
         for(int i=0;i<skip;i++) days.Children.Add(new Border());
         for(int d=1;d<=DateTime.DaysInMonth(month.Year,month.Month);d++){
             var date=month.AddDays(d-1);
             string key=date.ToString("yyyy-MM-dd",System.Globalization.CultureInfo.InvariantCulture);
             bool marked=state.DateNotes.TryGetValue(key,out var memo);
             var labels=new StackPanel{HorizontalAlignment=HorizontalAlignment.Center};
             labels.Children.Add(new TextBlock{Text=d.ToString(),FontSize=15,TextAlignment=TextAlignment.Center});
             labels.Children.Add(new TextBlock{Text=DateCaption(date),FontSize=10,TextAlignment=TextAlignment.Center,Opacity=.85});
             labels.Children.Add(new Border{Width=12,Height=2,Margin=new Thickness(0,2,0,0),Background=marked?Brushes.Gold:Brushes.Transparent});
             var cell=new Button{Style=(Style)FindResource("CalendarDay"),Content=labels,Padding=new Thickness(0,3,0,3),Margin=new Thickness(1),BorderThickness=new Thickness(0),Foreground=Brushes.White,
                 Background=date==DateTime.Today?Brushes.SteelBlue:Brushes.Transparent,
                 ToolTip=marked?memo:"添加备注"};
             cell.Click+=(_,_)=>Edit(date,key);days.Children.Add(cell);
         }
     }
     Draw();return panel;
 }
}
