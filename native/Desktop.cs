using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Linq;
using System.Collections.Generic;
using Screen=System.Windows.Forms.Screen;
partial class Leva {
 Screen[] displays;
 Screen monitor;
 double Usable{get{return Math.Max(220,Top-monitor.Bounds.Top/scale);}}
 delegate void VisibleEvent(IntPtr hook,uint code,IntPtr window,int obj,int child,uint thread,uint at);
 [DllImport(u)]static extern IntPtr SetWinEventHook(uint first,uint last,IntPtr module,VisibleEvent callback,int process,uint thread,uint flags);
 [DllImport(u)]static extern bool UnhookWinEvent(IntPtr hook);
 IntPtr trayHook,observedTray;
 VisibleEvent visibility;
 void ObserveTray(){
  var current=Tray;
  if(current==observedTray)return;
  if(trayHook!=IntPtr.Zero)UnhookWinEvent(trayHook);
  trayHook=IntPtr.Zero;observedTray=current;
  if(current==IntPtr.Zero)return;
  int pid;GetWindowThreadProcessId(current,out pid);if(pid<=0)return;
  if(visibility==null)visibility=delegate(IntPtr h,uint code,IntPtr window,int obj,int child,uint thread,uint at){
   if(window!=observedTray||obj!=0||trayMode||shuttingDown)return;
   Dispatcher.BeginInvoke(new Action(delegate{
    if(!shuttingDown&&!trayMode&&window==Tray&&IsWindowVisible(window)){
     trayCheck=0;CheckTray(clock.ElapsedMilliseconds);
    }
   }),System.Windows.Threading.DispatcherPriority.Send);
  };
  trayHook=SetWinEventHook(0x8002,0x8002,IntPtr.Zero,visibility,pid,0,0);
 }
 bool smart,edgeOnly,switchKey;
 long nextEdgeCheck,showTrayUntil;
 bool trayMode;
 [DllImport(u)]static extern bool RegisterShellHookWindow(IntPtr handle);
 [DllImport(u,CharSet=CharSet.Unicode)]static extern int RegisterWindowMessage(string name);
 readonly HashSet<IntPtr> attention=new HashSet<IntPtr>();
 void PlaceBar(Screen target){
  monitor=target;
  var rect=target.Bounds;
  Width=rect.Width/scale;Height=102;Left=rect.X/scale;Top=rect.Bottom/scale-Height;
  heights=new double[(int)(Width/7)+1];speeds=new double[heights.Length];dirty=true;
  for(int i=0;i<tiles.Count;i++)tiles[i].x=OffsetX+ClusterStart+i*Pitch;
  refresh=-9999;nextEdgeCheck=0;edgeArmed=false;strength=0;
 }
 void ActiveScreen(Pos pt,long now){
  if(fly!=null||displays==null)return;
  if(displays.Length>1&&!monitor.Bounds.Contains(pt.x,pt.y)){
   foreach(var d in displays){
    if(d.Bounds.Width/scale<900||!d.Bounds.Contains(pt.x,pt.y)||d.Bounds.Bottom-pt.y>15*scale)continue;
    PlaceBar(d);break;
   }
  }
  if(!smart||now<nextEdgeCheck)return;
  nextEdgeCheck=now+450;edgeOnly=false;
  var rect=monitor.Bounds;
  EnumWindows(delegate(IntPtr h,IntPtr data){
   Box box;
   if(h==hwnd||!IsWindowVisible(h)||IsIconic(h)||(GetWindowLong(h,-20)&128)!=0||GetWindowTextLength(h)==0||!GetWindowRect(h,out box))return true;
   if(box.b<rect.Bottom-56*scale||box.y>=rect.Bottom||box.r<=rect.Left||box.x>=rect.Right)return true;
   int cloaked;if(DwmGetWindowAttribute(h,14,out cloaked,4)==0&&cloaked!=0)return true;
   var cls=new System.Text.StringBuilder(128);GetClassName(h,cls,128);
   if(cls.ToString()=="Progman"||cls.ToString()=="WorkerW")return true;
   edgeOnly=true;return false;
  },IntPtr.Zero);
 }
 bool HideEnabled{get{return auto&&(!smart||edgeOnly);}}
 void TrayAccess(){
  FinishPanel();
  if(Tray==IntPtr.Zero)return;
  trayMode=true;showTrayUntil=clock.ElapsedMilliseconds+9000;
  ShowWindow(Tray,8);Keys(66);
 }
 void WorkspaceKeys(StackPanel s){
  s.Children.Add(Btn("Windows tray   ·   9 seconds",TrayAccess));
  var hint=Txt(switchKey?"Window switcher    Ctrl + Alt + Space":"Window shortcut unavailable",12,muted);
  hint.Margin=new Thickness(6,6,0,0);s.Children.Add(hint);
 }
 readonly System.Diagnostics.Stopwatch stopwatch=new System.Diagnostics.Stopwatch();
 readonly List<TimeSpan> laps=new List<TimeSpan>();
 void StopwatchView(StackPanel s,Window w){
  var time=Txt("",38,Pale);time.HorizontalAlignment=HorizontalAlignment.Center;
  s.Children.Add(Boxed(time));
  var row=new System.Windows.Controls.Primitives.UniformGrid{Columns=3};s.Children.Add(row);
  var lapList=new StackPanel();
  var scroll=new ScrollViewer{Height=210,Content=lapList,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(scroll);s.Children.Add(scroll);
  Action update=delegate{time.Text=stopwatch.Elapsed.ToString(@"hh\:mm\:ss\.f");};
  Action redraw=delegate{
   lapList.Children.Clear();
   for(int i=laps.Count-1;i>=0;i--){
    var interval=laps[i]-(i>0?laps[i-1]:TimeSpan.Zero);
    lapList.Children.Add(Boxed(Pair(Txt("Lap "+(i+1),14),Txt(interval.ToString(@"mm\:ss\.ff")+"     "+laps[i].ToString(@"hh\:mm\:ss\.ff"),14,Pale)),8));
   }
   scroll.ScrollToTop();
  };
  Button go=null;
  go=Btn(stopwatch.IsRunning?"Pause":"Start",delegate{
   if(stopwatch.IsRunning)stopwatch.Stop();else stopwatch.Start();
   go.Content=stopwatch.IsRunning?"Pause":"Start";update();
  },true);
  row.Children.Add(go);row.Children.Add(Btn("Lap",delegate{if(stopwatch.IsRunning&&laps.Count<200){laps.Add(stopwatch.Elapsed);redraw();}}));
  row.Children.Add(Btn("Reset",delegate{stopwatch.Reset();laps.Clear();redraw();go.Content="Start";update();}));
  update();redraw();Later(w,update,100);
 }
}
