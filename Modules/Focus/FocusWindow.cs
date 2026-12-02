using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
namespace NovaDesk;
sealed class FocusWindow:Border{
 readonly ComboBox mode=new(){ItemsSource=new[]{"番茄钟","倒计时"},SelectedIndex=0};
 readonly TextBox minutes=new(){Text="25"},rest=new(){Text="5"};
 readonly TextBlock display=new(){FontSize=58,HorizontalAlignment=HorizontalAlignment.Center};
 readonly TextBlock stage=new(){HorizontalAlignment=HorizontalAlignment.Center};
 readonly Button start=new();readonly DispatcherTimer timer=new(){Interval=TimeSpan.FromMilliseconds(250)};
 TimeSpan remaining;DateTime end;bool running,started,onBreak;int completed,workMinutes,breakMinutes;
 public string Summary=>started?(onBreak?"休息 ":"计时 ")+display.Text:"专注与计时";
 public FocusWindow(Func<string,Action,Button> makeButton){
 CornerRadius=new CornerRadius(26);Background=new SolidColorBrush(Color.FromArgb(242,19,34,53));BorderBrush=new SolidColorBrush(Color.FromRgb(94,137,163));BorderThickness=new Thickness(1);Padding=new Thickness(20,12,20,14);HorizontalAlignment=HorizontalAlignment.Center;
 var panel=new StackPanel();Child=panel;
 var top=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};panel.Children.Add(top);
 var tomato=makeButton("番茄钟",()=>{if(!started){mode.SelectedIndex=0;Reset();}});var countdown=makeButton("倒计时",()=>{if(!started){mode.SelectedIndex=1;Reset();}});top.Children.Add(tomato);top.Children.Add(countdown);
 var middle=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};panel.Children.Add(middle);display.FontFamily=new FontFamily("Bahnschrift");display.Foreground=Brushes.LightCyan;middle.Children.Add(display);panel.Children.Add(stage);
 var settings=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};panel.Children.Add(settings);
 void Step(string label,TextBox box,int limit){settings.Children.Add(new TextBlock{Text=label,Margin=new Thickness(9),VerticalAlignment=VerticalAlignment.Center});void Adjust(int n){if(started)return;box.Text=Math.Clamp(int.Parse(box.Text)+n,1,limit).ToString();Reset();}settings.Children.Add(makeButton("−",()=>Adjust(-1)));box.BorderThickness=new Thickness(0);box.IsReadOnly=true;box.Background=Brushes.Transparent;box.Foreground=Brushes.White;box.VerticalContentAlignment=VerticalAlignment.Center;settings.Children.Add(box);settings.Children.Add(makeButton("＋",()=>Adjust(1)));}
 Step("时长",minutes,1440);Step("休息",rest,180);
 var actions=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Center};panel.Children.Add(actions);start=makeButton("开始",Toggle);actions.Children.Add(start);actions.Children.Add(makeButton("重置",Reset));
 timer.Tick+=(s,e)=>Update();Unloaded+=(s,e)=>timer.Stop();Reset();} void Reset(){timer.Stop();started=running=onBreak=false;remaining=TimeSpan.Zero;display.Text=minutes.Text.PadLeft(2,'0')+":00";stage.Text=mode.SelectedIndex==0?"番茄专注  ·  已完成 "+completed+" 轮":"自定义倒计时";start.Content="开始";mode.IsEnabled=minutes.IsEnabled=true;rest.IsEnabled=mode.SelectedIndex==0;}
 void Toggle(){if(running){Update();if(!running)return;running=false;timer.Stop();start.Content="继续";return;}
 if(!started){if(!int.TryParse(minutes.Text,out workMinutes)||workMinutes<1||workMinutes>1440||(mode.SelectedIndex==0&&(!int.TryParse(rest.Text,out breakMinutes)||breakMinutes<1||breakMinutes>180))){MessageBox.Show("计时可设 1–1440 分钟，休息可设 1–180 分钟。");return;}remaining=TimeSpan.FromMinutes(workMinutes);started=true;mode.IsEnabled=minutes.IsEnabled=rest.IsEnabled=false;}
 running=true;start.Content="暂停";end=DateTime.UtcNow+remaining;timer.Start();Update();}
 void Update(){remaining=end-DateTime.UtcNow;if(remaining<=TimeSpan.Zero){System.Media.SystemSounds.Asterisk.Play();if(mode.SelectedIndex==1){Reset();display.Text="00:00";stage.Text="倒计时结束";return;}if(!onBreak)completed++;onBreak=!onBreak;remaining=TimeSpan.FromMinutes(onBreak?breakMinutes:workMinutes);end=DateTime.UtcNow+remaining;}
 var seconds=(int)Math.Ceiling(remaining.TotalSeconds);display.Text=$"{seconds/60:00}:{seconds%60:00}";stage.Text=(mode.SelectedIndex==1?"倒计时":onBreak?"休息":"专注")+"   ·   已完成番茄 "+completed;}
}

