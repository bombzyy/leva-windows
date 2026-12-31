using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Media.Animation;
using System.Windows.Controls.Primitives;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows.Threading;
using Brush=System.Windows.Media.Brush;

partial class Leva {
 TextBlock Symbol(string code,double size,Brush color){
  var t=Txt(code,size,color);t.FontFamily=new FontFamily("Segoe Fluent Icons");t.HorizontalAlignment=HorizontalAlignment.Center;return t;
 }
 Button Card(string glyph,string title,string detail,bool selected){
  var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center,Width=94};
  text.Children.Add(Txt(title,15));var sub=Txt(detail,12,muted);sub.Margin=new Thickness(0,3,0,0);text.Children.Add(sub);
  if(title=="Wi-Fi")controlPage.wifiDetail=sub;
  if(title=="Bluetooth")controlPage.btDetail=sub;
  if(title=="Sound")controlPage.soundDetail=sub;
  var row=new StackPanel{Orientation=Orientation.Horizontal};
  row.Children.Add(new Border{Child=Symbol(glyph,18,selected?Brushes.Black:Brushes.White),CornerRadius=new CornerRadius(21),Width=40,Height=40,Background=selected?Pink:rim,Margin=new Thickness(0,0,11,0)});
  row.Children.Add(text);row.Children.Add(Symbol("\uE76C",11,muted));
  Button b=null;b=Btn(row,()=>Detail(b,title));System.Windows.Automation.AutomationProperties.SetName(b,title);b.Padding=new Thickness(8,11,8,11);
  if(selected){
   var rose=selectedCard;b.Background=rose;
   b.MouseLeave+=delegate{b.Background=rose;};b.MouseEnter+=delegate{b.Background=hoverCard;};
  }
  return b;
 }
 Button Quick(string glyph,string title,Action action){
  var group=new StackPanel();group.Children.Add(Symbol(glyph,19,Brushes.White));
  var t=Txt(title,12,muted);t.Margin=new Thickness(0,7,0,0);t.HorizontalAlignment=HorizontalAlignment.Center;group.Children.Add(t);
  var b=Btn(group,action);b.Tag=title;System.Windows.Automation.AutomationProperties.SetName(b,title);b.Padding=new Thickness(3,9,3,9);return b;
 }
 void Range(StackPanel s,string label,double value,Action<int> set,int min,Func<double> readLevel=null){
  var slider=new Slider{Minimum=min,Maximum=100,Value=value,IsMoveToPointEnabled=false,Height=44,Opacity=.001,Cursor=Cursors.Hand,ToolTip=label};
  System.Windows.Automation.AutomationProperties.SetName(slider,label);
  var track=new Grid{Height=44,Margin=new Thickness(3,5,3,5)};
  track.Children.Add(new Border{Background=Solid("#38353A"),CornerRadius=new CornerRadius(23)});
  var fill=new Border{Background=Pink,CornerRadius=new CornerRadius(23),HorizontalAlignment=HorizontalAlignment.Left};
  track.Children.Add(fill);
  var icon=Symbol(label=="Brightness"?"\uE706":label=="Microphone level"?"\uE720":"\uE767",19,Brushes.Black);
  icon.HorizontalAlignment=HorizontalAlignment.Left;icon.Margin=new Thickness(15,0,0,0);
  var read=Txt("",13);read.HorizontalAlignment=HorizontalAlignment.Right;read.Margin=new Thickness(0,0,16,0);
  track.Children.Add(icon);track.Children.Add(read);
  var debounce=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(label=="Brightness"?100:42)};
  long lastEdit=0;bool external=false;
  var sync=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(label=="Brightness"?1550:450)};
  bool polling=false;
  sync.Tick+=async delegate{
   long start=clock.ElapsedMilliseconds;
   if(polling||track.IsMouseCaptured||start-lastEdit<750||debounce.IsEnabled||!track.IsVisible||!track.IsEnabled)return;
   polling=true;
   try{
    double result=label=="Brightness"?await System.Threading.Tasks.Task.Run(readLevel):readLevel();
    if(track.IsLoaded&&!track.IsMouseCaptured&&lastEdit<start&&Math.Abs(result-slider.Value)>.5){
     external=true;slider.Value=Math.Round(result);
    }
   }catch{}finally{external=false;polling=false;}
  };
  track.Loaded+=delegate{if(!testing&&readLevel!=null)sync.Start();};
  track.Unloaded+=delegate{sync.Stop();};
  debounce.Tick+=delegate{debounce.Stop();try{set((int)Math.Round(slider.Value));}catch{read.Text="Unavailable";}};
  Action update=delegate{
   var v=slider.Value;read.Text=Math.Round(v)+"%";
   icon.Foreground=v>=11?Brushes.Black:Brushes.White;read.Foreground=v>89?Brushes.Black:Brushes.White;
   double width=Math.Round(track.ActualWidth*v/100);
   if(fill.ActualWidth>0&&SystemParameters.ClientAreaAnimation)fill.BeginAnimation(WidthProperty,new DoubleAnimation(width,TimeSpan.FromMilliseconds(95)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}});
   else fill.Width=width;
  };
  track.SizeChanged+=delegate{update();};
  slider.ValueChanged+=delegate{update();if(!external){lastEdit=clock.ElapsedMilliseconds;if(!debounce.IsEnabled)debounce.Start();}};
  Action<MouseEventArgs> drag=e=>{
   if(track.ActualWidth>0)slider.Value=Math.Max(min,Math.Min(100,Math.Round(100*e.GetPosition(track).X/track.ActualWidth)));
  };
  track.PreviewMouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
   e.Handled=true;slider.Focus();track.CaptureMouse();drag(e);
  };
  track.PreviewMouseMove+=delegate(object o,MouseEventArgs e){
   if(track.IsMouseCaptured&&e.LeftButton==MouseButtonState.Pressed){drag(e);e.Handled=true;}
  };
  track.PreviewMouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
   if(track.IsMouseCaptured){drag(e);track.ReleaseMouseCapture();e.Handled=true;}
  };
  track.Unloaded+=delegate{if(track.IsMouseCaptured)track.ReleaseMouseCapture();};
  track.Children.Add(slider);track.Children.Add(new Border{Background=Brushes.Transparent,Cursor=Cursors.Hand,ToolTip=label});s.Children.Add(track);
 }
 void Controls(StackPanel s,Window w){
  var grid=new UniformGrid{Columns=2,Margin=new Thickness(0,0,0,7)};s.Children.Add(grid);
  bool online=false;
  try{online=NetworkInterface.GetAllNetworkInterfaces().Any(n=>n.NetworkInterfaceType==NetworkInterfaceType.Wireless80211&&n.OperationalStatus==OperationalStatus.Up);}catch{}
  var power=System.Windows.Forms.SystemInformation.PowerStatus;
  var battery=power.BatteryLifePercent<=1?Math.Round(power.BatteryLifePercent*100)+"%":"AC";
  Volume audio=null;float vol=0;
  try{
   audio=Endpoint();audio.Get(out vol);
  }catch{audio=null;}
  grid.Children.Add(Card("\uE701","Wi-Fi",online?"Connected":"Networks",online));
  grid.Children.Add(Card("\uE702","Bluetooth","Devices",false));
  grid.Children.Add(Card("\uE7F6","Sound",audio!=null?"Audio output":"Audio devices",audio!=null));
  grid.Children.Add(Card("\uE945","Power",power.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online?"Plugged in":"On battery",false));
  var display=new StackPanel{Height=54};s.Children.Add(display);
  display.Children.Add(Btn("Display settings",()=>Run("ms-settings:display")));
  Action getBrightness=delegate{
   try{
    using(var q=new ManagementObjectSearcher(@"root\wmi","select * from WmiMonitorBrightness where Active=true"))
    foreach(ManagementObject m in q.Get()){
     double level=Convert.ToDouble(m["CurrentBrightness"]);
     Action apply=delegate{
      if(fly!=w)return;
      display.Children.Clear();
      Range(display,"Brightness",level,v=>{
       using(var methods=new ManagementObjectSearcher(@"root\wmi","select * from WmiMonitorBrightnessMethods where Active=true"))
       foreach(ManagementObject b in methods.Get())b.InvokeMethod("WmiSetBrightness",new object[]{(uint)0,(byte)v});
      },1,delegate{
       using(var query=new ManagementObjectSearcher(@"root\wmi","select * from WmiMonitorBrightness where Active=true"))
       foreach(ManagementObject b in query.Get())return Convert.ToDouble(b["CurrentBrightness"]);
       return level;
      });
     };if(testing)apply();else Dispatcher.InvokeAsync(apply);break;
    }
   }catch(Exception e){Log("Brightness: "+e.Message);}
  };
  if(testing)getBrightness();else System.Threading.ThreadPool.QueueUserWorkItem(delegate{getBrightness();});
  if(audio!=null)Range(s,"Volume",vol*100,v=>{var ctx=Guid.Empty;Endpoint().Set(v/100f,ref ctx);},0,delegate{float current;Endpoint().Get(out current);return current*100;});
  else s.Children.Add(Btn("Open mixer",()=>Run("ms-settings:apps-volume")));
  var more=new UniformGrid{Columns=4,Margin=new Thickness(0,7,0,0)};s.Children.Add(more);
  more.Children.Add(Quick("\uEA8F","Quiet",()=>Run("ms-settings:notifications")));
  more.Children.Add(Quick("\uE916","Focus",()=>Run("ms-settings:quiethours")));
  more.Children.Add(Quick("\uE790","Themes",()=>Run("ms-settings:themes")));
  more.Children.Add(Quick("\uE722","Screenshot",TakeSnip));
  more.Children.Add(Quick("\uE7F4","Notices",()=>OpenPanel("Notifications",HomeX)));
  more.Children.Add(Quick("\uE708","Night light",()=>Run("ms-settings:nightlight")));
  more.Children.Add(Quick("\uE772","Cast",delegate{FinishPanel();Keys(75);}));
  more.Children.Add(Quick("\uE776","Access",()=>Run("ms-settings:easeofaccess")));
  more.Children.Add(Quick("\uE77F","Clips",()=>OpenPanel("Clips",HomeX)));
  more.Children.Add(Quick("\uE9D9","Performance",()=>OpenPanel("Performance",HomeX)));
  more.Children.Add(Quick("\uE737","Windows",()=>ShowWindows(HomeX)));
  more.Children.Add(Quick("\uE80F","Home",()=>OpenPanel("Home",HomeX)));
  more.Children.Add(Quick("\uE7F4","Displays",()=>OpenPanel("Displays",SystemX)));
  more.Children.Add(Quick("\uE9CA","Color picker",PickColor));
  more.Children.Add(Quick("\uE7AD","Drives",()=>OpenPanel("Drives",SystemX)));
  more.Children.Add(Quick("\uEBC6","Project",delegate{FinishPanel();Keys(80);}));
  more.Children.Add(Quick("\uE720","Mic mute",delegate{
   var mic=AudioRoutes.DefaultService<Volume>(1);bool before;mic.GetMute(out before);Guid ctx=Guid.Empty;mic.SetMute(!before,ref ctx);bool after;mic.GetMute(out after);
   NotifyLeva(after?"Microphone muted":"Microphone unmuted");
  }));
  OrderQuick(more);
  var utilities=new UniformGrid{Columns=3};
  utilities.Children.Add(Btn("Tray",()=>OpenPanel("Tray",SystemX)));
  utilities.Children.Add(Btn("Weather",()=>OpenPanel("Weather",SystemX)));
  utilities.Children.Add(Btn("More",()=>OpenPanel("More",SystemX)));s.Children.Add(utilities);
  var tasks=new UniformGrid{Columns=2,Margin=new Thickness(0,6,0,0)};
  s.Children.Add(tasks);
  var appRow=new WrapPanel{Orientation=Orientation.Horizontal};
  foreach(var t in running.Where(a=>a.windows.Count>0&&a.icon!=null)){
   var item=t;var b=Btn(new Image{Source=t.icon,Width=25,Height=25},delegate{
    FinishPanel();var h=item.windows[0];if(IsIconic(h))ShowWindow(h,9);SetForegroundWindow(h);
   });
   b.ToolTip=t.name+"   ·   Right-click for actions";b.Padding=new Thickness(9);
   System.Windows.Automation.AutomationProperties.SetName(b,"Running app "+item.name);
   WindowMenu(b,item.windows[0],item);appRow.Children.Add(b);
  }
  if(appRow.Children.Count==0)appRow.Children.Add(Txt("No open apps",13,muted));
  var visibleApps=new ScrollViewer{Content=appRow,Height=54,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
  new WheelMotion(visibleApps);
  var background=new StackPanel{Visibility=Visibility.Collapsed};BackgroundIcons(background);
  Button front=null,behind=null;
  Action<bool> select=delegate(bool back){
   visibleApps.Visibility=back?Visibility.Collapsed:Visibility.Visible;
   background.Visibility=back?Visibility.Visible:Visibility.Collapsed;
   front.Foreground=back?muted:Pale;behind.Foreground=back?Pale:muted;
  };
  front=Btn("Running apps",()=>select(false));behind=Btn("Background apps",()=>select(true));
  front.Padding=behind.Padding=new Thickness(4,6,4,6);
  tasks.Children.Add(front);tasks.Children.Add(behind);s.Children.Add(visibleApps);s.Children.Add(background);select(false);
  var actions=new StackPanel{Orientation=Orientation.Horizontal};
  actions.Children.Add(Btn(Symbol("\uE713",18,Brushes.White),()=>Run("ms-settings:")));
  actions.Children.Add(Btn(Symbol("\uE7E8",18,Pale),()=>Detail((Button)grid.Children[3],"Power")));
  var foot=Pair(Txt("  Battery   "+battery,14,muted),actions);foot.Margin=new Thickness(0,9,0,0);s.Children.Add(foot);
 }
}

