using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Collections.Generic;

partial class Leva {
 void Preferences(StackPanel s,Window w){
  var hide=Btn("Auto-hide",delegate{if(!auto){auto=true;smart=false;}else if(smart){auto=false;smart=false;}else smart=true;dirty=true;SavePreferences();Fold();});
  hide.Content="Auto-hide     "+(smart?"Smart":auto?"On":"Off");s.Children.Add(hide);
  var edge=Btn("Resting edge",delegate{hidden=hidden==0?2:hidden==2?9:0;dirty=true;SavePreferences();Fold();});
  edge.Content="Resting edge    "+(hidden==0?"Invisible":hidden+" px");s.Children.Add(edge);
  s.Children.Add(Btn(glass?"Use deep black":"Use dark glass",delegate{glass=!glass;dirty=true;SavePreferences();Fold();}));
  s.Children.Add(Btn("Personalize",()=>OpenPanel("Personalize",HomeX)));
  Section(s,"Open");
  var grid=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  grid.Children.Add(Btn("Controls",()=>OpenPanel("Controls",SystemX)));
  grid.Children.Add(Btn("Home",()=>OpenPanel("Home",HomeX)));
  grid.Children.Add(Btn("Windows",()=>ShowWindows(HomeX)));
  grid.Children.Add(Btn("Performance",()=>OpenPanel("Performance",HomeX)));
  s.Children.Add(grid);
  grid.Children.Add(Btn("Notifications",()=>OpenPanel("Notifications",HomeX)));
  grid.Children.Add(Btn("Tray",()=>OpenPanel("Tray",SystemX)));
  s.Children.Add(Btn("More",()=>OpenPanel("More",HomeX)));
  WorkspaceKeys(s);
  Section(s,"Session");
  s.Children.Add(Btn("Exit Leva     Ctrl + Alt + F12",Close,true));
 }
 void SavePreferences(){
  try{
   System.IO.Directory.CreateDirectory(dataDir);
   System.IO.File.WriteAllLines(System.IO.Path.Combine(dataDir,"appearance.txt"),new[]{auto.ToString(),hidden.ToString(),glass.ToString(),smart.ToString()});
  }catch(Exception ex){Log("Preferences: "+ex.GetType().Name);}
 }
 void LoadPreferences(){
  try{
   var path=System.IO.Path.Combine(dataDir,"appearance.txt");
   if(!System.IO.File.Exists(path))return;
   var data=System.IO.File.ReadAllLines(path);int edge;bool hide,tint;
   if(data.Length>=3&&bool.TryParse(data[0],out hide)&&int.TryParse(data[1],out edge)&&(edge==0||edge==2||edge==9)&&bool.TryParse(data[2],out tint)){
    auto=hide;glass=tint;hidden=edge;smart=hide&&data.Length>=4&&data[3]=="True";
   }
  }catch(Exception ex){Log("Preferences: "+ex.GetType().Name);}
 }
 const double Pitch=48;
 double ClusterStart{get{return Width>=1020?766:625;}}
 double OffsetX{get{return Math.Max(0,(Width-ClusterStart-Pitch*(tiles.Count-1)-55)*.5);}}
 double pullX, pullY, pullVelocity, pointerY;
 bool MagnetTick(double dt){
  double target=aim;
  double before=pullX,oldY=pullY;
  if(paceIndex==3||!SystemParameters.ClientAreaAnimation||Math.Abs(target-pullX)>160) {pullX=target;pullVelocity=0;}
  for(int i=0;i<5;i++){
   pullVelocity+=((target-pullX)*960-pullVelocity*49)*dt/5;
   pullX+=pullVelocity*dt/5;
  }
  pullY+=(pointerY-pullY)*(1-Math.Exp(-26*dt));
  return Math.Abs(before-pullX)>.025||Math.Abs(oldY-pullY)>.025;
 }
 void Magnet(Button b,FrameworkElementFactory presenter){
  presenter.Name="MagneticContent";
  var shift=new TranslateTransform();
  b.Loaded+=delegate{
   var child=b.Template.FindName("MagneticContent",b) as ContentPresenter;
   if(child!=null)child.RenderTransform=shift;
  };
  Action<double,double,int> move=(x,y,ms)=>{
   if(paceIndex==3||!SystemParameters.ClientAreaAnimation)return;
   var ease=new QuadraticEase{EasingMode=EasingMode.EaseOut};
   shift.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(x,TimeSpan.FromMilliseconds(ms)){EasingFunction=ease});
   shift.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(y,TimeSpan.FromMilliseconds(ms)){EasingFunction=ease});
  };
  b.MouseMove+=delegate(object o,MouseEventArgs e){
   if(!b.IsMouseOver||e.LeftButton==MouseButtonState.Pressed)return;
   var p=e.GetPosition(b);
   move(Math.Max(-3,Math.Min(3,(p.X-b.ActualWidth/2)*.075)),
        Math.Max(-2.4,Math.Min(2.4,(p.Y-b.ActualHeight/2)*.105)),85);
  };
  b.MouseLeave+=delegate{move(0,0,165);};
  b.PreviewMouseLeftButtonDown+=delegate{move(0,0,80);};
 }
 // Animate the scroll offset, preserving native keyboard navigation and hit testing.
 // Only translate the content when the spring travels beyond the first or last item.
 class WheelMotion{
  readonly ScrollViewer view;
  readonly TranslateTransform edge=new TranslateTransform();
  double target,position,speed;
  long time;
  bool playing;
  public WheelMotion(ScrollViewer v){
   view=v;
   var content=v.Content as FrameworkElement;
   if(content==null)return;
   content.RenderTransform=edge;
   v.ClipToBounds=true;
   v.PreviewMouseWheel+=Wheel;
   v.Unloaded+=delegate{Stop();};
  }
  public void Stop(){
   CompositionTarget.Rendering-=Step;playing=false;speed=0;edge.Y=0;
  }
  void Wheel(object o,MouseWheelEventArgs e){
   if(!SystemParameters.ClientAreaAnimation||view.ScrollableHeight<1)return;
   var source=e.OriginalSource as DependencyObject;
   while(source is Visual&&source!=view){
    var inner=source as ScrollViewer;
    if(inner!=null&&inner.ScrollableHeight>0)return;
    source=VisualTreeHelper.GetParent(source);
   }
   e.Handled=true;
   if(!playing){
    playing=true;position=target=view.VerticalOffset;
    time=System.Diagnostics.Stopwatch.GetTimestamp();
    CompositionTarget.Rendering+=Step;
   }
   double amount=-e.Delta*.85;
   target=Math.Max(0,Math.Min(view.ScrollableHeight,target+amount));
   speed=Math.Max(-2400,Math.Min(2400,speed+amount*3.8));
  }
  void Step(object o,EventArgs e){
   long now=System.Diagnostics.Stopwatch.GetTimestamp();
   double dt=Math.Min(.04,(double)(now-time)/System.Diagnostics.Stopwatch.Frequency);time=now;
   target=Math.Min(view.ScrollableHeight,target);
   for(int i=0;i<5;i++){
    speed+=((target-position)*470-speed*32)*dt/5;position+=speed*dt/5;
   }
   double bounded=Math.Max(0,Math.Min(view.ScrollableHeight,position));
   edge.Y=16*Math.Tanh((bounded-position)/16);
   view.ScrollToVerticalOffset(bounded);
   if(Math.Abs(target-position)<.2&&Math.Abs(speed)<4){view.ScrollToVerticalOffset(target);Stop();}
  }
 }
}

