using System;
using System.IO;
using System.Text;
using System.Diagnostics;
using System.Collections.Generic;
using System.Threading;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Path=System.IO.Path;
using Brush=System.Windows.Media.Brush;

partial class Leva:Window {
 const string u="user32.dll";
 [DllImport(u)] static extern IntPtr FindWindow(string cls,string title);
 [DllImport(u)] static extern bool ShowWindow(IntPtr w,int mode);
 [DllImport(u)] static extern bool IsWindowVisible(IntPtr w);
 [DllImport(u)] static extern bool IsZoomed(IntPtr w);
 [DllImport(u)] static extern bool IsIconic(IntPtr w);
 [DllImport(u)] static extern bool SetForegroundWindow(IntPtr w);
 [DllImport(u)] static extern IntPtr GetForegroundWindow();
 [DllImport(u)] static extern int GetWindowThreadProcessId(IntPtr w,out int pid);
 [DllImport(u)] static extern IntPtr GetWindow(IntPtr w,int code);
 [DllImport(u)] static extern int GetWindowLong(IntPtr w,int n);
 [DllImport(u)] static extern int SetWindowLong(IntPtr w,int n,int value);
 [DllImport(u)] static extern int GetWindowTextLength(IntPtr w);
 [DllImport(u)] static extern int GetClassName(IntPtr w,StringBuilder text,int n);
 [DllImport(u)] static extern bool GetWindowRect(IntPtr w,out Box b);
 [DllImport("dwmapi.dll")] static extern int DwmGetWindowAttribute(IntPtr w,int a,out int value,int size);
 [DllImport(u)] static extern bool GetCursorPos(out Pos p);
 [DllImport(u)] static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
 [DllImport(u)] static extern bool RegisterHotKey(IntPtr w,int id,uint flags,int key);
 [DllImport(u)] static extern bool PostMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
 [DllImport(u)] static extern bool EnumWindows(Visitor v,IntPtr data);
 delegate bool Visitor(IntPtr w,IntPtr data);
 [StructLayout(LayoutKind.Sequential)]
 struct AppBar {public int size;public IntPtr hwnd;public uint message,edge;public Box rect;public IntPtr state;}
 [DllImport("shell32.dll")] static extern UIntPtr SHAppBarMessage(uint id,ref AppBar data);
 static AppBar barData;
 static uint original;
 static bool changedState;
 static void ExpandWorkArea(){
  barData.size=Marshal.SizeOf(typeof(AppBar));barData.hwnd=Tray;
  original=SHAppBarMessage(4,ref barData).ToUInt32();
  if((original&1)==0){
   barData.state=new IntPtr(original|1);
   changedState=true;SHAppBarMessage(10,ref barData);
   Thread.Sleep(550);
  }
  Log("Explorer mode "+original+" to "+SHAppBarMessage(4,ref barData));
 }
 static void RestoreWorkArea(){
  if(!changedState)return;
  barData.hwnd=Tray;barData.state=new IntPtr(original);
  SHAppBarMessage(10,ref barData);
  Log("Explorer mode restored="+SHAppBarMessage(4,ref barData));
 }
 struct Pos{public int x,y;}
 struct Box{public int x,y,r,b;}
 static readonly string self=Process.GetCurrentProcess().MainModule.FileName;
 static readonly string home=Path.GetDirectoryName(self);
 static string smooth=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),@"Downloads\smooth.exe");
 static IntPtr Tray{get{return FindWindow("Shell_TrayWnd",null);}}
 static bool HasSmooth(){
  foreach(var p in Process.GetProcessesByName("smooth"))using(p)try{
   if(String.Equals(p.MainModule.FileName,smooth,StringComparison.OrdinalIgnoreCase))return true;
  }catch{}
  return false;
 }
 static void Log(string text){try{File.AppendAllText(Path.Combine(home,"session.log"),DateTime.Now+" "+text+Environment.NewLine);}catch{}}
 [STAThread] static void Main(string[] args){
  try{
   LoadQrAssembly();
   string mode=args.Length==0?"":args[0];
   if(mode=="--panel"&&args.Length==2){
    int page=Array.FindIndex(panelNames,n=>n.Equals(args[1],StringComparison.OrdinalIgnoreCase));
    var target=FindWindow(null,"Leva Flow Desktop");
    if(page<0||target==IntPtr.Zero){Environment.ExitCode=2;return;}
    PostMessage(target,0x8041,new IntPtr(page),IntPtr.Zero);return;
   }
   if(mode=="--exit"){
    var w=FindWindow(null,"Leva Flow Desktop");
    if(w!=IntPtr.Zero)PostMessage(w,16,IntPtr.Zero,IntPtr.Zero);
    return;
   }
   if(mode=="--bar"||mode=="--test"){
    var app=new Application();
    var bar=new Leva();
    if(mode=="--test"){bar.Snapshot();return;}
    app.Run(bar);return;
   }
   var installed=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\Smooth\smooth.exe");
   if(!HasSmooth()&&File.Exists(installed))smooth=installed;
   bool owner;
   using(var mutex=new Mutex(true,"Local\\LevaFlowDesktop",out owner)){
    if(!owner)return;
    bool resume=HasSmooth(),changed=false;
    try{
     if(resume){
      Process.Start(smooth,"--quit").WaitForExit(4000);
      for(int n=0;n<60&&HasSmooth();n++)Thread.Sleep(100);
      if(HasSmooth())throw new Exception("Smooth is still active");
      Thread.Sleep(500);
     }
     var tray=Tray;
     if(tray==IntPtr.Zero||!IsWindowVisible(tray))throw new Exception("Explorer tray unavailable");
     using(var process=Process.Start(self,"--bar")){
      for(int i=0;i<80&&FindWindow(null,"Leva Flow Desktop")==IntPtr.Zero&&!process.HasExited;i++)Thread.Sleep(100);
      if(!process.HasExited&&FindWindow(null,"Leva Flow Desktop")!=IntPtr.Zero){
       changed=true;ExpandWorkArea();ShowWindow(tray,0);Log("Leva active. Explorer visible="+IsWindowVisible(tray));
      }
      process.WaitForExit();
     }
    }finally{
     if(changed){ShowWindow(Tray,8);RestoreWorkArea();Thread.Sleep(450);}
     if(resume&&!HasSmooth()&&File.Exists(smooth))Process.Start(smooth);
     Log("Session ended. Restore Smooth="+resume);
    }
   }
  }catch(Exception e){Log(e.ToString());Environment.ExitCode=1;}
 }
 class Tile{
  public string name,path;
  public ImageSource icon;
  public List<IntPtr> windows=new List<IntPtr>();
  public double x;
 }
 readonly List<Tile> tiles=new List<Tile>();
 readonly Dictionary<string,ImageSource> icons=new Dictionary<string,ImageSource>(StringComparer.OrdinalIgnoreCase);
 static string program=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
 string chrome=Path.Combine(program,@"Google\Chrome\Application\chrome.exe");
 string explorer=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows),"explorer.exe");
 Tile Add(string name,string path){
  var t=tiles.Find(v=>String.Equals(v.path,path,StringComparison.OrdinalIgnoreCase));
  if(t!=null)return t;
  t=new Tile{name=name,path=path};
  if(!String.IsNullOrEmpty(path)){
   if(!icons.TryGetValue(path,out t.icon)){
    try{using(var ic=System.Drawing.Icon.ExtractAssociatedIcon(path)){
     t.icon=Imaging.CreateBitmapSourceFromHIcon(ic.Handle,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());t.icon.Freeze();
    }}catch{}
    icons[path]=t.icon;
   }
  }
  tiles.Add(t);return t;
 }
 void RefreshApps(){
  tiles.Clear();
  Add("Start","");
  initialPins.Clear();
  if(dockOrder!=null){
   foreach(var file in dockOrder)if(File.Exists(file))Add(Path.GetFileNameWithoutExtension(file),file);
  }else{
  if(File.Exists(chrome))initialPins.Add(chrome);initialPins.Add(explorer);
  if(File.Exists(chrome))Add("Chrome",chrome);
  Add("Explorer",explorer);
  }
  EnumWindows(delegate(IntPtr w,IntPtr data){
   if(w==hwnd||!IsWindowVisible(w)||GetWindow(w,4)!=IntPtr.Zero||(GetWindowLong(w,-20)&128)!=0||GetWindowTextLength(w)==0)return true;
   int cloaked,pid;
   if(DwmGetWindowAttribute(w,14,out cloaked,4)==0&&cloaked!=0)return true;
   GetWindowThreadProcessId(w,out pid);
   try{using(var p=Process.GetProcessById(pid)){
    string file=p.MainModule.FileName;
    if(file==self||p.ProcessName=="SearchHost"||p.ProcessName=="StartMenuExperienceHost"||p.ProcessName=="ShellExperienceHost")return true;
    if(file.Equals(explorer,StringComparison.OrdinalIgnoreCase)){
     var cls=new StringBuilder(128);GetClassName(w,cls,128);if(cls.ToString()!="CabinetWClass")return true;
    }
    Add(p.ProcessName,file).windows.Add(w);
   }}catch{}
   return true;
  },IntPtr.Zero);
  if(dockOrder==null)foreach(var pin in new[]{@"Glassnote\glassnote-desktop.exe",@"Programs\OhMyGame\OhMyGame.exe",@"Programs\antigravity\Antigravity.exe"}){
   string path=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),pin);
   if(File.Exists(path)){initialPins.Add(path);Add(Path.GetFileNameWithoutExtension(path),path);}
  }
  int limit=Math.Min(12,Math.Max(3,(int)((Width-ClusterStart-7)/Pitch)));
  running.Clear();running.AddRange(tiles.FindAll(t=>t.windows.Count>0));
  if(tiles.Count>limit)tiles.RemoveRange(limit,tiles.Count-limit);
  for(int i=0;i<tiles.Count;i++)tiles[i].x=OffsetX+ClusterStart+i*Pitch;
 }
 static void Keys(byte key){
  keybd_event(91,0,0,UIntPtr.Zero);
  if(key!=0){keybd_event(key,0,0,UIntPtr.Zero);keybd_event(key,0,2,UIntPtr.Zero);}
  keybd_event(91,0,2,UIntPtr.Zero);
 }
 void ActivateAt(double x){
  if(tiles.Count==0)return;
  if(Math.Abs(x-TrayX)<48){OpenTrayAt(x,false);return;}
  if(Math.Abs(x-OffsetX-100)<70){OpenPanel("Memory",x);return;}
  if(Math.Abs(x-OffsetX-227)<57&&Width>=1020){OpenPanel("Processor",x);return;}
  if(Math.Abs(x-SystemX)<119){OpenPanel("Controls",x);return;}
  if(tiles.Count>0&&x<tiles[0].x-29&&Math.Abs(x-HomeX)<90){OpenPanel("Home",x);return;}
  foreach(var t in tiles)if(Math.Abs(t.x-x)<=Pitch/2){
   if(t.path==""){OpenPanel("Start",x);return;}

   if(fly!=null)Fold();
   if(t.windows.Count==0){try{Process.Start(t.path);}catch{}return;}
   var w=t.windows[0];
   if(t.windows.Contains(GetForegroundWindow())){
    if(t.windows.Count==1){ShowWindow(w,6);return;}
    w=t.windows[1];
   }
   if(IsIconic(w))ShowWindow(w,9);
   SetForegroundWindow(w);return;
  }
 }
 IntPtr hwnd,foreground;
 double[] heights,speeds;
 double aim,strength,scale=1;
 bool firstFrame=true; bool auto=true,glass=false,dirty=true;
 int hidden=0;
 long refresh=-2000,last,exitAt;
 Stopwatch clock=Stopwatch.StartNew();
 DispatcherTimer timer=new DispatcherTimer();
 long trayCheck,trayWindow;
 int trayRetries;
 void CheckTray(long now){
  if(trayMode){
   if(now<showTrayUntil&&GetAsyncKeyState(27)>=0)return;
   trayMode=false;ShowWindow(Tray,0);trayRetries=0;return;
  }
  if(now<3000||now<trayCheck)return;
  trayCheck=now+480;ObserveTray();
  var tray=Tray;
  if(tray==IntPtr.Zero||!IsWindowVisible(tray))return;
  var data=new AppBar{size=Marshal.SizeOf(typeof(AppBar)),hwnd=tray};
  if(now-trayWindow>3500){trayWindow=now;trayRetries=0;}
  if((SHAppBarMessage(4,ref data).ToUInt32()&1)==0||++trayRetries>4||Process.GetProcessesByName("smooth").Length>0){
   Log("Explorer taskbar conflict; restoring previous shell");Close();return;
  }
  ShowWindow(tray,0);Log("Recovered transient Explorer taskbar");
 }
 void LayoutBar(){
  if(fly!=null)FinishPanel();
  displays=System.Windows.Forms.Screen.AllScreens;PlaceBar(System.Windows.Forms.Screen.PrimaryScreen);
 }
 static readonly string[] panelNames={"Start","Home","Controls","Tray","Weather","Notifications","Windows","Clips","Performance","Planner","Personalize","Displays","Screen time","Stopwatch","Leva","Memory","Processor","Pocket","GitHub","Feeds","Limits","Drives","Wallpaper","More"};
 Leva(){
  Title="Leva Flow Desktop";WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=null;
  Topmost=true;ShowInTaskbar=false;ShowActivated=false;ResizeMode=ResizeMode.NoResize;
  LayoutBar();
  RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.HighQuality);
  MouseRightButtonUp+=delegate(object o,MouseButtonEventArgs e){
   double x=e.GetPosition(this).X;
   if(Math.Abs(x-TrayX)<48){OpenTrayAt(x,true);return;}
   var tile=tiles.Find(t=>t.windows.Count>0&&Math.Abs(t.x-x)<=Pitch/2);
   if(tile!=null)ShowWindows(x,tile.path);else OpenPanel("Leva",x);
  };
  double down=-1;
  MouseLeftButtonDown+=delegate(object o,MouseButtonEventArgs e){
   down=e.GetPosition(this).X;
  };
  MouseLeftButtonUp+=delegate(object o,MouseButtonEventArgs e){
   double x=e.GetPosition(this).X;
   if(down>=0&&Math.Abs(down-x)<15&&H(x)>31)ActivateAt(x);
   down=-1;
  };
  SourceInitialized+=delegate{
   hwnd=new WindowInteropHelper(this).Handle;
   SetWindowLong(hwnd,-20,GetWindowLong(hwnd,-20)|0x08000080);
   var source=HwndSource.FromHwnd(hwnd);
   scale=source.CompositionTarget.TransformToDevice.M11;
   LayoutBar();
   int shellEvent=RegisterWindowMessage("SHELLHOOK");RegisterShellHookWindow(hwnd);
   switchKey=RegisterHotKey(hwnd,92,0x4003,32);
   source.AddHook(delegate(IntPtr w,int msg,IntPtr wp,IntPtr lp,ref bool handled){
    if(msg==0x8041&&wp.ToInt64()>=0&&wp.ToInt64()<panelNames.Length){
     string page=panelNames[wp.ToInt32()];
     Dispatcher.BeginInvoke(new Action(delegate{
      if(choosing||snipping||shuttingDown)return;
      if(page=="Windows"){RefreshApps();selectedApp=null;}
      OpenPanel(page,page=="Start"&&tiles.Count>0?tiles[0].x:page=="Controls"||page=="Tray"?SystemX:HomeX);
      if(fly!=null)SetForegroundWindow(new WindowInteropHelper(fly).Handle);
     }));
    }
    if(msg==shellEvent&&shellEvent!=0){
     if(wp.ToInt32()==0x8006){attention.Add(lp);dirty=true;}
     if(wp.ToInt32()==2||wp.ToInt32()==4||wp.ToInt32()==0x8004){attention.Remove(lp);dirty=true;}
    }
    if(msg==0x312&&wp.ToInt32()==92)Dispatcher.BeginInvoke(new Action(delegate{RefreshApps();ShowWindows(HomeX);}));
    if(msg==0x312&&wp.ToInt32()==91)Dispatcher.BeginInvoke(new Action(Close));
    if(msg==0x7e)Dispatcher.BeginInvoke(new Action(LayoutBar));
    return IntPtr.Zero;
   });
   Log("Emergency key registered="+RegisterHotKey(hwnd,91,3,123)+" width="+Width+" dpi="+scale);
  };
  Loaded+=delegate{InstallShortcut();InitPanels();timer.Tick+=Tick;timer.Interval=TimeSpan.FromMilliseconds(10);timer.Start();};
  Closing+=delegate{shuttingDown=true;if(shortcutHandle!=IntPtr.Zero)UnhookWindowsHookEx(shortcutHandle);if(trayHook!=IntPtr.Zero)UnhookWinEvent(trayHook);timer.Stop();FinishPanel();};
 }
 static double Smooth(double t){t=Math.Max(0,Math.Min(1,t));return t*t*(3-2*t);}
 bool Full(){
  Box box;
  if(IsZoomed(foreground)||!GetWindowRect(foreground,out box)||box.x>monitor.Bounds.Left||box.y>monitor.Bounds.Top||box.r<monitor.Bounds.Right-1||box.b<monitor.Bounds.Bottom-1)return false;
  var name=new StringBuilder(128);GetClassName(foreground,name,128);
  return name.ToString()!="Progman"&&name.ToString()!="WorkerW"&&(GetWindowLong(foreground,-16)&0xc40000)==0;
 }
 void Tick(object sender,EventArgs e){
  long now=clock.ElapsedMilliseconds;
  double dt=Math.Min(.042,(now-last)*.001);last=now;
  Pos pt;GetCursorPos(out pt);
  ActiveScreen(pt,now);
  double gap=(monitor.Bounds.Bottom-pt.y)/scale;
  foreground=GetForegroundWindow();
  bool full=snipping||fly==null&&Full();
  if(shortcutHandle==IntPtr.Zero)CheckShell();
  {
   if(morphWindow!=null)FollowPanel(pt.x/scale,pt.y/scale,now);
   else TrackEdge(pt.x/scale-Left,gap,now,full||trayMode);
  }

  if(now-refresh>1200&&(strength>0||!HideEnabled||tiles.Count==0)&&!collapsing){
   Sample();if(fly==null)RefreshApps();dirty=true;refresh=now;
  }
  if(clockSeconds&&(strength>0||!HideEnabled)&&DateTime.Now.Second!=lastClockSecond){lastClockSecond=DateTime.Now.Second;dirty=true;}
  CheckTray(now);if(shuttingDown)return;
  pointerY=fly==null?Math.Max(-20,Math.Min(20,41-gap)):0;
  if(MagnetTick(dt))dirty=true;
  bool moving=Advance(dt*rates[paceIndex],full||trayMode?0:!HideEnabled?51:hidden);
  if(moving||dirty){InvalidateVisual();dirty=false;}
  var pace=TimeSpan.FromMilliseconds(moving?10:strength>0?16:25);if(timer.Interval!=pace)timer.Interval=pace;
 }
 bool Advance(double dt,double rest){
  bool moving=false;
  for(int i=0;i<heights.Length;i++){
   if(strength==0&&heights[i]==rest&&speeds[i]==0)continue;
   double x=Width*i/(heights.Length-1),d=Math.Abs(x-aim)/Math.Min(365,Width*.30);
   double goal=rest+(67-rest)*strength*Math.Exp(-1.05*Math.Pow(d,3.2));
   double h=heights[i],v=speeds[i];
   if(paceIndex==3||!SystemParameters.ClientAreaAnimation){h=goal;v=0;}
   for(int j=0;j<6;j++){
    v+=((goal-h)*625-v*(goal<h&&goal<15?47:37))*dt/6;
    h+=v*dt/6;
   }
   if(Math.Abs(goal-h)<.025&&Math.Abs(v)<.5){h=goal;v=0;}
   else moving=true;
   if(heights[i]!=h)dirty=true;
   heights[i]=h;speeds[i]=v;
  }
  return moving;
 }
 double H(double x){return heights[Math.Min(heights.Length-1,Math.Max(0,(int)Math.Round(x/Width*(heights.Length-1))))];}
 static Brush Pink=new SolidColorBrush(Color.FromRgb(255,109,144));
 static Brush Pale=new SolidColorBrush(Color.FromRgb(255,190,204));
 static Brush Glow=new RadialGradientBrush(Color.FromArgb(110,252,145,165),Colors.Transparent);
 static Pen Stroke=new Pen(Brushes.White,2.4);
 const double bottom=94;
 void Label(DrawingContext dc,string s,double x,double y,double size,Brush color){
  var f=new FormattedText(s,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI Semibold"),size,color,scale);
  dc.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
 }
 protected override void OnRender(DrawingContext dc){
  base.OnRender(dc); DrawBar(dc); if(firstFrame&&tiles.Count>0){Log("Rendered "+tiles.Count+" tiles");firstFrame=false;} } void DrawBar(DrawingContext dc){
  if(heights==null||Array.TrueForAll(heights,v=>v<.05))return;
  double l=13,r=Width-13,a=Math.Max(.001,H(l)/2),b=Math.Max(.001,H(r)/2);
  var g=new StreamGeometry();
  using(var c=g.Open()){
   c.BeginFigure(new Point(l+a,bottom),true,true);
   c.ArcTo(new Point(l+a,bottom-2*a),new Size(a,a),0,false,SweepDirection.Clockwise,true,true);
   for(int i=0;i<heights.Length;i++){
    double x=Width*i/(heights.Length-1);
    if(x>l+a&&x<r-b)c.LineTo(new Point(x,bottom-Math.Max(0,heights[i])),true,true);
   }
   c.LineTo(new Point(r-b,bottom-2*b),true,true);
   c.ArcTo(new Point(r-b,bottom),new Size(b,b),0,false,SweepDirection.Clockwise,true,true);
  }
  g.Freeze();
  var fill=new LinearGradientBrush(Color.FromArgb((byte)(glass?170:255),25,21,25),Color.FromArgb((byte)(glass?221:255),0,0,0),90);
  dc.DrawGeometry(fill,null,g);
  dc.PushClip(g);
  foreach(var t in tiles){
   double x=t.x,h=H(x),y=bottom-h/2-1;
   if(h<33)continue;
   double hot=strength*Math.Exp(-Math.Pow((pullX-x)/33,2));
   if(SystemParameters.ClientAreaAnimation){x+=(pullX-x)*hot*.21;y+=hot*(pullY*.11-2.3);}
   double s=27+4*hot+2*Smooth((h-49)/15);
   bool active=t.windows.Contains(foreground);
   dc.PushOpacity(Smooth((h-33)/14));
   if(hot>.02||active){
    dc.PushOpacity(Math.Min(1,hot+.32));dc.DrawEllipse(Glow,null,new Point(x,y),48,45);dc.Pop();
   }
   if(t.path==""){
    Logo(dc,x,y,s);
   }else if(t.icon!=null){
    if(t.name.Equals("ChatGPT",StringComparison.OrdinalIgnoreCase)){
     dc.DrawRoundedRectangle(Brushes.White,null,new Rect(x-s/2,y-s/2,s,s),s*.31,s*.31);
    }
    dc.DrawImage(t.icon,new Rect(x-s/2,y-s/2,s,s));
   }
   else Label(dc,t.name.Substring(0,1),x,y,19,Brushes.White);
   if(t.windows.Exists(attention.Contains))dc.DrawEllipse(Brushes.Orange,null,new Point(x-15,y-13),4,4);
   if(t.windows.Count>1){
    dc.DrawEllipse(Pink,null,new Point(x+14,y-13),8,8);
    Label(dc,t.windows.Count.ToString(),x+14,y-13,10,Brushes.Black);
   }
   if(t.windows.Count>0)dc.DrawRoundedRectangle(active?Pink:Brushes.Gray,null,new Rect(x-(active?11:2),bottom-6,active?22:4,4),2,2);
   dc.Pop();
  }
  DrawStatus(dc);dc.Pop();
 }
 public void Snapshot(){
  Sample();RefreshApps();
  Log("Test tile count="+tiles.Count+" icons="+tiles.FindAll(t=>t.icon!=null).Count);
  Measure(new Size(Width,Height));Arrange(new Rect(0,0,Width,Height));
  Sample();aim=pullX=Width/2;strength=1;
  for(int n=0;n<80;n++)Advance(.016,0);
  if(H(aim)<66||H(0)>1)throw new Exception("Wave test");
  for(int n=0;n<80;n++)Advance(.016,51);
  InvalidateVisual();UpdateLayout();
  var bmp=new RenderTargetBitmap((int)Width,102,96,96,PixelFormats.Pbgra32);
  var visual=new DrawingVisual();using(var ctx=visual.RenderOpen())DrawBar(ctx);bmp.Render(visual);var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(bmp));
  using(var f=File.Create(Path.Combine(home,"native.png")))png.Save(f);
  strength=0;
  for(int n=0;n<80;n++)Advance(.016,0);
  if(Array.Exists(heights,v=>v!=0))throw new Exception("Auto-hide test");
  Log("Wave and zero-height tests passed");TestPanels();
 }
}








