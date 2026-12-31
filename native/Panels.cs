using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Management;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using UniformGrid=System.Windows.Controls.Primitives.UniformGrid;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Path=System.IO.Path;
using Brush=System.Windows.Media.Brush;

partial class Leva {
 [StructLayout(LayoutKind.Sequential)]
 struct MemoryInfo {public uint length,load;public ulong total,free,page,available,virt,remaining,extended;}
 [DllImport("kernel32.dll")]static extern bool GlobalMemoryStatusEx(ref MemoryInfo m);
 [DllImport("kernel32.dll")]static extern bool GetSystemTimes(out ulong idle,out ulong kernel,out ulong user);
 MemoryInfo mem;
 ulong lastIdle,lastTotal;
 double cpu;
 List<double> history=new List<double>();
 double SystemX{get{return OffsetX+(Width>=1020?490:351);}}
 double HomeX{get{return (SystemX+119+tiles[0].x-24)/2;}}
 string Greeting{get{return DateTime.Now.Hour<12?"Good morning":DateTime.Now.Hour<18?"Good afternoon":"Good evening";}}
 string GB(ulong n){return (n/1073741824.0).ToString("0.0")+" GB";}
 void Sample(){
  mem.length=(uint)Marshal.SizeOf(typeof(MemoryInfo));GlobalMemoryStatusEx(ref mem);
  ulong idle,kernel,user;
  if(GetSystemTimes(out idle,out kernel,out user)){
   ulong total=kernel+user;
   if(lastTotal>0&&total>lastTotal){
    cpu=Math.Max(0,Math.Min(100,100-100.0*(idle-lastIdle)/(total-lastTotal)));
    history.Add(cpu);if(history.Count>28)history.RemoveAt(0);
   }
   lastTotal=total;lastIdle=idle;
  }
 }
 void Logo(DrawingContext dc,double x,double y,double s){
  dc.PushTransform(new TranslateTransform(x-s/2,y-s/2));dc.PushTransform(new ScaleTransform(s/32,s/32));
  dc.DrawGeometry(Pink,null,Geometry.Parse("M 2,25 L 12,5 Q 13,3 16,3 L 22,3 L 12,23 L 19,23 L 16,29 L 5,29 Q 0,29 2,25 Z"));
  dc.DrawGeometry(Pale,null,Geometry.Parse("M 20,29 L 26,17 Q 27,15 30,15 L 32,15 L 26,27 Q 25,29 23,29 Z"));
  dc.Pop();dc.Pop();
 }
 void Group(DrawingContext dc,double x,Action<double> draw){
  double h=H(x);if(h<34)return;
  dc.PushOpacity(Smooth((h-34)/14));draw(bottom-h/2);dc.Pop();
 }
 void Glyph(DrawingContext dc,string s,double x,double y,double size){
  var f=new FormattedText(s,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe Fluent Icons"),size,Brushes.White,scale);
  dc.DrawText(f,new Point(x-f.Width/2,y-f.Height/2));
 }
 void DrawStatus(DrawingContext dc){
  dc.PushTransform(new TranslateTransform(OffsetX,0));
  Group(dc,OffsetX+100,delegate(double y){
   dc.DrawEllipse(null,new Pen(Solid("#484149"),3),new Point(48,y),12,12);
   double t=Math.PI*2*Math.Min(.999,mem.load/100.0);
   var path=new StreamGeometry();using(var c=path.Open()){
    c.BeginFigure(new Point(48,y-12),false,false);
    c.ArcTo(new Point(48+12*Math.Sin(t),y-12*Math.Cos(t)),new Size(12,12),0,t>Math.PI,SweepDirection.Clockwise,true,false);
   }
   dc.DrawGeometry(null,new Pen(Pink,3),path);
   Label(dc,mem.load+"%",86,y,14,Brushes.White);Label(dc,GB(mem.total-mem.free),134,y,13,Brushes.LightGray);
  });
  if(Width>=1020)Group(dc,OffsetX+223,delegate(double y){
   Glyph(dc,"\uE950",185,y,16);Label(dc,cpu.ToString("0")+"%",215,y,14,Brushes.White);
   var pen=new Pen(Pink,1.8);
   for(int n=1;n<history.Count;n++)dc.DrawLine(pen,new Point(272-(history.Count-n)*1.8,y+6-history[n-1]*.17),new Point(272-(history.Count-n-1)*1.8,y+6-history[n]*.17));
  });
  dc.Pop();
  DrawTrayPill(dc);
  Group(dc,SystemX,delegate(double y){
   double x=SystemX;
   Glyph(dc,"\uE701",x-102,y,17);Glyph(dc,"\uE767",x-76,y,17);
   var p=System.Windows.Forms.SystemInformation.PowerStatus.BatteryLifePercent;
   Label(dc,p<=1?Math.Round(p*100)+"%":"AC",x-36,y,13,Pale);
   Label(dc,DateTime.Now.ToString("ddd dd"),x+26,y,14,Brushes.LightGray);
   Label(dc,DateTime.Now.ToString(clockSeconds?"HH:mm:ss":"H:mm"),x+86,y,clockSeconds?12:15,Brushes.White);
  });
  if(tiles.Count>0&&tiles[0].x-SystemX>270)Group(dc,HomeX,delegate(double y){
   int unread=inbox.Count(n=>!n.read);
   dc.DrawEllipse(Pink,null,new Point(HomeX-66,y),unread>0?9:4,unread>0?9:4);
   if(unread>0)Label(dc,unread>9?"9+":unread.ToString(),HomeX-66,y,10,Brushes.Black);
   Label(dc,countdown.IsEnabled?"Focus   "+TimerText():Greeting,HomeX+9,y,15,Brushes.White);
  });
 }
 Window fly;
 IntPtr previous;
 bool testing;
 [DllImport(u)]static extern short GetAsyncKeyState(int key);
 long winTime=-2000,searchTime=-2000;
 void CheckShell(){
  long now=clock.ElapsedMilliseconds;
  if((GetAsyncKeyState(91)|GetAsyncKeyState(92))!=0)winTime=now;
  if(now-winTime<650&&GetAsyncKeyState(83)<0)searchTime=now;
  if(previous==foreground)return;
  previous=foreground;
  if(foreground==IntPtr.Zero||tiles.Count==0||shuttingDown)return;
  int pid;GetWindowThreadProcessId(foreground,out pid);
  try{using(var p=Process.GetProcessById(pid)){
      if(p.ProcessName=="StartMenuExperienceHost"||(p.ProcessName=="SearchHost"&&now-winTime<650&&now-searchTime>650)){
    if(GetForegroundWindow()!=foreground||now-winTime>=650)return;
    bool closingStart=fly!=null&&fly.Title=="Leva · Start";
    winTime=-2000;
    keybd_event(27,0,0,UIntPtr.Zero);keybd_event(27,0,2,UIntPtr.Zero);
    if(closingStart){Fold();return;}
    var delay=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(120)};
    delay.Tick+=delegate{
     delay.Stop();
     if(shuttingDown||fly!=null||tiles.Count==0||clock.ElapsedMilliseconds-now>450)return;
     OpenPanel("Start",tiles[0].x);
     if(fly!=null)SetForegroundWindow(new WindowInteropHelper(fly).Handle);
    };delay.Start();
   }
  }}catch(Exception ex){Log(ex.Message);}
 }
 static Brush Solid(string s){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(s);b.Freeze();return b;}
 static Brush muted=Solid("#C3BBC5"),card=Solid("#252329"),rim=Solid("#3E3942");
 TextBlock Txt(string text,double size,Brush ink=null){
  return new TextBlock{Text=text,FontSize=size,Foreground=ink??Brushes.White,FontWeight=size>15?FontWeights.SemiBold:FontWeights.Normal,VerticalAlignment=VerticalAlignment.Center,TextTrimming=TextTrimming.CharacterEllipsis};
 }
 Border Boxed(UIElement child,int pad=14){
  return new Border{Child=child,Background=card,CornerRadius=new CornerRadius(16),Padding=new Thickness(pad),Margin=new Thickness(3)};
 }
 Button Btn(object title,Action click,bool accent=false){
  var b=new Button{Content=title,Background=accent?Pink:card,Foreground=accent?Brushes.Black:Brushes.White,Padding=new Thickness(12,11,12,11),Margin=new Thickness(3),Cursor=Cursors.Hand,FontSize=14};
  var shape=new FrameworkElementFactory(typeof(Border));shape.SetValue(Border.CornerRadiusProperty,new CornerRadius(14));
  shape.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
  var view=new FrameworkElementFactory(typeof(ContentPresenter));
  view.SetValue(ContentPresenter.MarginProperty,new TemplateBindingExtension(Button.PaddingProperty));
  view.SetValue(ContentPresenter.HorizontalAlignmentProperty,HorizontalAlignment.Center);
  shape.AppendChild(view);
  var hover=new ScaleTransform(1,1);b.RenderTransform=hover;b.RenderTransformOrigin=new Point(.5,.5);
  Action<double> scaleButton=k=>{
   if(!SystemParameters.ClientAreaAnimation)return;
   var anim=new DoubleAnimation(k,TimeSpan.FromMilliseconds(130)){EasingFunction=new QuadraticEase{EasingMode=EasingMode.EaseOut}};
   hover.BeginAnimation(ScaleTransform.ScaleXProperty,anim);hover.BeginAnimation(ScaleTransform.ScaleYProperty,anim);
  };
  b.PreviewMouseLeftButtonDown+=delegate{scaleButton(.95);};
  b.PreviewMouseLeftButtonUp+=delegate{scaleButton(1);};
  b.MouseEnter+=delegate{scaleButton(1.024);};b.MouseLeave+=delegate{scaleButton(1);};
  b.MouseEnter+=delegate{b.Background=accent?Pale:rim;};b.MouseLeave+=delegate{b.Background=accent?Pink:card;};
  Magnet(b,view);
  b.Template=new ControlTemplate(typeof(Button)){VisualTree=shape};
  b.Click+=delegate{try{click();}catch(Exception ex){Log(ex.Message);}};return b;
 }
 Grid Pair(UIElement left,UIElement right){
  var g=new Grid();g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});
  Grid.SetColumn(right,1);g.Children.Add(left);g.Children.Add(right);return g;
 }
 void Section(StackPanel s,string title){
  var t=Txt(title,14,muted);t.Margin=new Thickness(6,16,0,8);s.Children.Add(t);
 }
 void Run(string path){
  if(fly!=null)Fold();
  try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch(Exception e){MessageBox.Show(e.Message,"Leva");}
 }
 TextBox Input(string tip){
  return new TextBox{Background=card,Foreground=Brushes.White,CaretBrush=Pink,FontSize=16,Padding=new Thickness(4),BorderThickness=new Thickness(0),ToolTip=tip};
 }
 void Later(Window w,Action action,int ms){
  var timer=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(ms)};
  timer.Tick+=delegate{try{action();}catch(Exception ex){Log(ex.Message);timer.Stop();}};
  w.Closed+=delegate{timer.Stop();};if(!testing)timer.Start();
 }
 void OpenPanel(string kind,double x){
  if(shuttingDown)return;
  string title="Leva · "+kind;
  if(fly!=null){
   if(fly.Title==title){
    if(!collapsing)Fold();
    else if(clock.ElapsedMilliseconds-lastDismiss>135){
     collapsing=false;sheet.IsHitTestVisible=true;leaveAt=0;StartFrames();
    }
    return;
   }
   FinishPanel();
  }
  if(title==dismissedTitle&&clock.ElapsedMilliseconds-lastDismiss<180)return;
  bool start=kind=="Start";
  double width=Math.Min(Width-36,start?648:kind=="Windows"?(selectedApp==null?498:336):kind=="Performance"?500:kind=="Home"?482:kind=="Controls"?446:kind=="Leva"?320:420);
  var w=new Window{WindowStartupLocation=WindowStartupLocation.Manual,Title="Leva · "+kind,WindowStyle=WindowStyle.None,AllowsTransparency=true,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Topmost=true,Background=Brushes.Transparent,Width=width,SizeToContent=SizeToContent.Height,Left=Left+Math.Max(18,Math.Min(Width-width-18,x-width*.5)),FontFamily=new FontFamily("Segoe UI")};
  fly=w;aim=x;strength=1;edgeArmed=true;
  var body=new StackPanel();
  var heading=Txt(kind=="Home"?Greeting:kind,24);heading.Margin=new Thickness(6,0,0,0);
  var close=Btn("×",Fold);close.FontSize=19;close.Padding=new Thickness(11,3,11,6);
  var header=Pair(heading,close);header.Margin=new Thickness(0,0,0,12);body.Children.Add(header);
  var frame=new Border{Background=new LinearGradientBrush(Color.FromRgb(30,25,31),Color.FromRgb(10,10,13),70),BorderBrush=rim,BorderThickness=new Thickness(1),CornerRadius=new CornerRadius(27),Padding=new Thickness(18,22,18,14),Child=new ScrollViewer{Content=body,MaxHeight=Usable-58,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden}};
  new WheelMotion((ScrollViewer)frame.Child);
  w.Content=frame;
  w.Closed+=delegate{if(fly==w)fly=null;};
  w.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Escape){Fold();e.Handled=true;}};
  try{
   if(kind=="Leva")Preferences(body,w);
   else if(kind=="Color")ColorPage(body);
   else if(kind=="More")MorePanel(body);
   else if(kind=="Drives")DrivesPanel(body,w);
   else if(kind=="Wallpaper")WallpaperPanel(body,w);
   else if(kind=="GitHub"||kind=="Feeds")SourcePanel(body,w,kind=="GitHub");
   else if(kind=="Limits")LimitsPanel(body,w);
   else if(kind=="Pocket")PocketPanel(body,w);
   else if(kind=="Weather")WeatherPanel(body,w);
   else if(kind=="Tray")TrayPanel(body,w);
   else if(kind=="Notifications")ArchivePanel(body,w);
   else if(kind=="Screen time")ActivityPage(body,w);
   else if(kind=="Stopwatch")StopwatchView(body,w);
   else if(kind=="Displays")DisplayPanel(body,w);
   else if(kind=="Planner")Planner(body,w);
   else if(kind=="Personalize")EditLayout(body,w);
   else if(kind=="Clips")ClipPanel(body,w);
   else if(kind=="Windows")WindowShelf(body,w);
   else if(kind=="Performance")PerformancePanel(body,w);
   else if(start)Launcher(body,w);
   else if(kind=="Controls")SetupControls(body,w);
   else if(kind=="Home")Home(body,w);
   else ResourcesView(body,w,kind=="Memory");
  }catch(Exception ex){Log(ex.ToString());body.Children.Add(Txt("Unavailable on this system",14));}
  frame.Measure(new Size(width,Double.PositiveInfinity));
  w.Top=Top+14-frame.DesiredSize.Height;
  if(testing){RenderPanel(frame,kind,width);fly=null;return;}
  Attach(w,frame,x);
 }

 class Link {public string name,path;public ImageSource icon;}
 List<Link> library=new List<Link>();
 [ComImport,Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface ShellImage{[PreserveSig]int GetImage(long size,uint flags,out IntPtr bitmap);}
 [DllImport("shell32.dll",CharSet=CharSet.Unicode)]static extern int SHCreateItemFromParsingName(string path,IntPtr ctx,ref Guid guid,[MarshalAs(UnmanagedType.Interface)] out ShellImage factory);
 [DllImport("gdi32.dll")]static extern bool DeleteObject(IntPtr h);
 ImageSource Picture(string path){
  Guid g=typeof(ShellImage).GUID;ShellImage f;
  if(SHCreateItemFromParsingName(path,IntPtr.Zero,ref g,out f)!=0)return null;
  try{
   IntPtr b;if(f.GetImage((48L<<32)+48,4,out b)!=0)return null;
   try{var im=Imaging.CreateBitmapSourceFromHBitmap(b,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());im.Freeze();return im;}finally{DeleteObject(b);}
  }finally{Marshal.ReleaseComObject(f);}
 }
 void LoadApps(){
  var worker=new System.Threading.Thread(delegate(){
   try{
    dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
    dynamic folder=shell.NameSpace("shell:AppsFolder");
    List<Link> all=new List<Link>();
    foreach(dynamic app in folder.Items()){
     string path=app.Path,name=app.Name;
     if(!String.IsNullOrWhiteSpace(name)&&!String.IsNullOrWhiteSpace(path))all.Add(new Link{name=name,path=Path.IsPathRooted(path)?path:@"shell:AppsFolder\"+path});
    }
    AddGames(all);
    all=all.OrderBy(a=>a.name).ToList();
    Dispatcher.InvokeAsync(delegate{library=all;Log("Launcher ready: "+all.Count);});
    foreach(var entry in all.Where(a=>!a.path.StartsWith("steam:")))try{entry.icon=Picture(entry.path);}catch{}
   }catch(Exception ex){Log(ex.Message);}
  });
  worker.IsBackground=true;worker.SetApartmentState(System.Threading.ApartmentState.STA);worker.Start();
 }
 Button AppTile(Link a,Action click){
  var group=new StackPanel{Width=86};
  if(a.icon!=null)group.Children.Add(new Image{Source=a.icon,Width=35,Height=35});
  else if(a.path.EndsWith("\\"))group.Children.Add(Symbol("\uE8B7",29,Pink));
  else group.Children.Add(Txt(a.name.Substring(0,1),25,Pale));
  var text=Txt(a.name,12);text.TextAlignment=TextAlignment.Center;text.Margin=new Thickness(0,6,0,0);group.Children.Add(text);
  var b=Btn(group,click);b.Padding=new Thickness(2,10,2,10);b.ToolTip=a.name;return b;
 }
 void Launcher(StackPanel s,Window w){
  var search=Input("Search installed apps and recent files");
  var prompt=Txt("Search apps, recent items or type files + a name",15,muted);prompt.IsHitTestVisible=false;prompt.Margin=new Thickness(7,0,0,0);
  var g=new Grid();g.Children.Add(search);g.Children.Add(prompt);s.Children.Add(Boxed(g,9));
  var listings=new StackPanel();
  var scroll=new ScrollViewer{Content=listings,Height=Math.Max(156,Math.Min(438,Usable-268)),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
  var inertia=new WheelMotion(scroll);
  s.Children.Add(scroll);
  var recent=Directory.GetFiles(Environment.GetFolderPath(Environment.SpecialFolder.Recent),"*.lnk").OrderByDescending(File.GetLastWriteTimeUtc).Take(36).ToList();
  Action first=null;
  Action rebuild=null;rebuild=delegate{
   first=null;
   var q=search.Text.Trim();prompt.Visibility=q.Length==0?Visibility.Visible:Visibility.Hidden;
   inertia.Stop();scroll.ScrollToTop();listings.Children.Clear();
   if(q.Length==0){
    Section(listings,pinsChanged?"Pinned":"On your dock");
    var pins=new UniformGrid{Columns=6};listings.Children.Add(pins);
    foreach(var app in Pinned())pins.Children.Add(LauncherButton(app,rebuild,true));
   }
   lookup++;
   if(q.Equals("files",StringComparison.OrdinalIgnoreCase)||q.StartsWith("files ",StringComparison.OrdinalIgnoreCase)){
    scroll.Tag=null;ListFiles(listings,q.Substring(5).Trim());return;
   }
   SearchTools(listings,q,ref first);
   var results=library.Where(a=>a.name.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0).ToList();
   if(q.Length>0)results=results.OrderByDescending(a=>Rank(a,q)).ToList();
   if(q.Length>0)results.InsertRange(0,Pinned().Where(a=>a.path.EndsWith("\\")&&a.name.IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0));
   if(first==null&&q.Length>0&&results.Count>0)first=()=>LaunchPinned(results[0]);
   var files=recent.Where(f=>Path.GetFileName(f).IndexOf(q,StringComparison.CurrentCultureIgnoreCase)>=0).Take(q.Length==0?4:8).ToList();
   if(files.Count>0){
    Section(listings,"Recent");
    var grid=new UniformGrid{Columns=2};listings.Children.Add(grid);
    foreach(var file in files){
     var f=file;if(first==null&&q.Length>0)first=()=>Run(f);
     var label=Txt(Path.GetFileNameWithoutExtension(f),13);label.Width=234;
     grid.Children.Add(Btn(label,()=>Run(f)));
    }
   }
   bool suggest=results.Count==0&&first==null&&q.Length>=4;
   if(suggest)results=library.Where(a=>CloseSpelling(a.name,q)).Take(6).ToList();
   Section(listings,library.Count==0?"Loading apps…":results.Count==0?"No matching apps":suggest?"Did you mean?":"Apps   ·   "+results.Count);
   var apps=new UniformGrid{Columns=listApps?1:6};listings.Children.Add(apps);
   Action batch=delegate{
    int next=Math.Min(results.Count,apps.Children.Count+24);
    while(apps.Children.Count<next){
     var entry=results[apps.Children.Count];
     apps.Children.Add(LauncherButton(entry,rebuild,false,listApps));
    }
   };
   batch();
   scroll.Tag=(Action)delegate{if(scroll.ScrollableHeight-scroll.VerticalOffset<170)batch();};
  };
  scroll.ScrollChanged+=delegate{if(scroll.Tag!=null)((Action)scroll.Tag)();};
  rebuild();int count=library.Count;
  Later(w,delegate{if(count!=library.Count){count=library.Count;rebuild();}},500);
  search.TextChanged+=delegate{rebuild();};
  search.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter&&first!=null)first();};
  w.Loaded+=delegate{if(fly==w)search.Focus();};
  var actions=new UniformGrid{Columns=5,Margin=new Thickness(0,10,0,0)};
  Button mode=null;mode=Btn(listApps?"Tiles":"List",delegate{
   listApps=!listApps;mode.Content=listApps?"Tiles":"List";rebuild();StoreList("start-view.txt",new[]{listApps?"list":"tiles"});
  });
  actions.Children.Add(mode);
  actions.Children.Add(Btn("Pin folder",()=>PinFolder(w,delegate{search.Clear();rebuild();})));
  actions.Children.Add(Btn("Settings",()=>Run("ms-settings:")));
  actions.Children.Add(Btn("All apps",()=>Run("shell:AppsFolder")));
  actions.Children.Add(Btn("Power options",()=>Run("ms-settings:powersleep")));
  s.Children.Add(actions);
 }
 void ResourcesView(StackPanel s,Window w,bool ram){
  var large=Txt("",34,Pale);var detail=Txt("",14);
  var gauge=new ProgressBar{Minimum=0,Maximum=100,Height=6,Foreground=Pink,Background=rim,Margin=new Thickness(0,12,0,0)};
  var summary=new StackPanel();summary.Children.Add(large);summary.Children.Add(detail);summary.Children.Add(gauge);s.Children.Add(Boxed(summary));
  s.Children.Add(Btn("Performance",()=>OpenPanel("Performance",OffsetX+210)));
  Section(s,ram?"Largest working sets":"CPU time by app");
  var rows=new StackPanel{MinHeight=224};s.Children.Add(rows);
  var previousTimes=new Dictionary<int,TimeSpan>();
  Action update=delegate{
   Sample();dirty=true;
   large.Text=ram?mem.load+"%":cpu.ToString("0")+"%";
   detail.Text=ram?GB(mem.total-mem.free)+" used   /   "+GB(mem.total)+" total":Environment.ProcessorCount+" logical processors";
   gauge.Value=ram?mem.load:cpu;
   var usage=new Dictionary<string,double>();var times=new Dictionary<int,TimeSpan>();
   foreach(var p in Process.GetProcesses())using(p)try{
    if(p.Id==0)continue;
    string name=p.ProcessName;
    double value=p.WorkingSet64/1048576.0;
    if(!ram){var time=p.TotalProcessorTime;times[p.Id]=time;value=previousTimes.ContainsKey(p.Id)?(time-previousTimes[p.Id]).TotalSeconds:0;}
    if(!usage.ContainsKey(name))usage[name]=0;usage[name]+=value;
   }catch{}
   previousTimes=times;rows.Children.Clear();
   foreach(var pair in usage.OrderByDescending(k=>k.Value).Take(7)){
    var amount=ram?(pair.Value>1024?(pair.Value/1024).ToString("0.0")+" GB":pair.Value.ToString("0")+" MB"):pair.Value.ToString("0.00")+" s";
    var row=Pair(Txt(pair.Key,14),Txt(amount,14,Pale));row.Margin=new Thickness(8,7,8,7);rows.Children.Add(row);
   }
  };
  if(testing)update();else w.ContentRendered+=delegate{if(fly==w)update();};Later(w,update,2000);
  s.Children.Add(Btn("Open Task Manager",()=>Run(Path.Combine(Environment.SystemDirectory,"taskmgr.exe"))));
 }
 [ComImport,Guid("5CDF2C82-841E-4546-9722-0CF74078229A"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Volume{void A();void B();void C();void D();void Set(float v,ref Guid g);void F();void Get(out float v);void G();void H();void I();void J();void SetMute([MarshalAs(UnmanagedType.Bool)]bool mute,ref Guid ctx);void GetMute([MarshalAs(UnmanagedType.Bool)]out bool mute);}
 static string dataDir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LevaFlow");
 string listFile=Path.Combine(dataDir,"items.txt");
 List<string> items=new List<string>();
 DispatcherTimer countdown=new DispatcherTimer{Interval=TimeSpan.FromSeconds(1)};
 DateTime until;
 void InitPanels(){
  try{var path=Path.Combine(dataDir,"start-view.txt");listApps=File.Exists(path)&&File.ReadAllText(path).Trim()=="list";}catch{}
  InitSky();LoadTrayPins();InitInbox();StartActivity();StartAgenda();LayoutSettings();LoadPreferences();ReadFavorites();LoadApps();
  try{if(File.Exists(listFile))items=File.ReadAllLines(listFile).Where(x=>x.Length>2).ToList();}catch{}
  countdown.Tick+=delegate{
   dirty=true;if(DateTime.Now<until)return;
   countdown.Stop();NotifyLeva("Focus timer finished");System.Media.SystemSounds.Asterisk.Play();
   if(fly==null)OpenPanel("Home",HomeX);
  };
 }
 string TimerText(){var t=TimeSpan.FromSeconds(Math.Max(0,(until-DateTime.Now).TotalSeconds));return t.ToString(t.TotalHours>=1?@"h\:mm\:ss":@"mm\:ss");}
 void Home(StackPanel s,Window w){
  var read=Txt("",16,Pale);var date=Txt("",14,muted);
  s.Children.Add(Pair(date,read));
  Action tick=delegate{date.Text=DateTime.Now.ToString("dddd, d MMMM   ·   H:mm");
   read.Text=countdown.IsEnabled?TimerText():until==default(DateTime)?"Focus":"Timer ended";};
  tick();Later(w,tick,500);
  var buttons=new UniformGrid{Columns=4,Margin=new Thickness(0,12,0,8)};
  foreach(int minutes in new[]{5,15,25}){
   int n=minutes;buttons.Children.Add(Btn(n+" min",delegate{until=DateTime.Now.AddMinutes(n);countdown.Start();tick();},n==25));
  }
  buttons.Children.Add(Btn("Cancel",delegate{countdown.Stop();until=default(DateTime);tick();}));s.Children.Add(buttons);
  MediaCard(s,w);
  var extra=new UniformGrid{Columns=4};
  extra.Children.Add(Btn(WeatherTitle(),()=>OpenPanel("Weather",HomeX)));
  extra.Children.Add(Btn("Stopwatch",()=>OpenPanel("Stopwatch",HomeX)));
  extra.Children.Add(Btn("Clips",()=>OpenPanel("Clips",HomeX)));
  extra.Children.Add(Btn("Planner",delegate{cursorDay=DateTime.Today;OpenPanel("Planner",HomeX);}));s.Children.Add(extra);
  var tabs=new UniformGrid{Columns=3};var list=new StackPanel();var tools=new StackPanel();
  s.Children.Add(tabs);var filesView=new ScrollViewer{Content=list,Height=142,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(filesView);s.Children.Add(filesView);s.Children.Add(tools);
  Action save=delegate{Directory.CreateDirectory(dataDir);File.WriteAllLines(listFile,items);};
  Action<bool> refreshList=null;
  refreshList=tasks=>{
   list.Children.Clear();tools.Children.Clear();
   foreach(var entry in items.Where(i=>i.StartsWith(tasks?"T:":"F:")).ToList()){
    string val=entry.Substring(2);
    var name=Txt(tasks?val:Path.GetFileName(val),14);name.Width=290;
    var open=Btn(name,delegate{if(!tasks&&File.Exists(val))Run(val);else if(tasks){items.Remove(entry);save();refreshList(true);}});
    if(!tasks)open.MouseMove+=delegate(object o,MouseEventArgs e){if(e.LeftButton==MouseButtonState.Pressed&&File.Exists(val))DragDrop.DoDragDrop(open,new DataObject(DataFormats.FileDrop,new[]{val}),DragDropEffects.Copy);};
    list.Children.Add(Pair(open,Btn(tasks?"Done":"×",delegate{items.Remove(entry);save();refreshList(tasks);})));
   }
   if(list.Children.Count==0)list.Children.Add(Boxed(Txt(tasks?"Add a task below":"Drop files or screenshots here",14,muted)));
   if(tasks){
    var input=Input("Add a task");
    Action add=delegate{if(input.Text.Trim().Length>0){items.Insert(0,"T:"+input.Text.Trim());save();refreshList(true);}};
    input.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter)add();};
    tools.Children.Add(Pair(Boxed(input,7),Btn("Add task",add,true)));
   }else tools.Children.Add(Btn("Add files",delegate{
    var dialog=new Microsoft.Win32.OpenFileDialog{Multiselect=true};
    choosing=true;try{if(dialog.ShowDialog(w)==true){foreach(string f in dialog.FileNames)items.Insert(0,"F:"+f);save();refreshList(false);}}finally{choosing=false;}
   }));
   ((Button)tabs.Children[0]).Opacity=tasks?.55:1;((Button)tabs.Children[1]).Opacity=tasks?1:.55;
  };
  tabs.Children.Add(Btn("Files",()=>refreshList(false)));tabs.Children.Add(Btn("Tasks",()=>refreshList(true)));
  tabs.Children.Add(Btn("Notifications",()=>OpenPanel("Notifications",HomeX)));
  w.AllowDrop=true;w.Drop+=delegate(object o,DragEventArgs e){
   if(!e.Data.GetDataPresent(DataFormats.FileDrop))return;
   foreach(string f in (string[])e.Data.GetData(DataFormats.FileDrop))if(File.Exists(f))items.Insert(0,"F:"+f);
   save();refreshList(false);
  };
  refreshList(false);
  DateTime day=DateTime.Today;
  var days=new UniformGrid{Columns=7};var month=Txt("",16);
  Action week=delegate{
   days.Children.Clear();month.Text=day.ToString("MMMM yyyy");
   var start=day.AddDays(-((int)day.DayOfWeek+6)%7);
   for(int i=0;i<7;i++){var d=start.AddDays(i);days.Children.Add(Btn(d.ToString("ddd\ndd"),delegate{cursorDay=d;OpenPanel("Planner",HomeX);},d==DateTime.Today));}
  };
  var arrows=new StackPanel{Orientation=Orientation.Horizontal};
  arrows.Children.Add(Btn("‹",delegate{day=day.AddDays(-7);week();}));arrows.Children.Add(Btn("›",delegate{day=day.AddDays(7);week();}));
  s.Children.Add(Pair(month,arrows));s.Children.Add(days);week();
 }
 bool choosing;
 void RenderPanel(Border frame,string kind,double width){
  var size=new Size(width,frame.DesiredSize.Height);frame.Arrange(new Rect(size));frame.UpdateLayout();
  var bmp=new RenderTargetBitmap((int)width,(int)Math.Ceiling(size.Height),96,96,PixelFormats.Pbgra32);
  bmp.Render(frame);var codec=new PngBitmapEncoder();codec.Frames.Add(BitmapFrame.Create(bmp));
  using(var file=File.Create(Path.Combine(Path.GetTempPath(),"leva-check-"+kind+".png")))codec.Save(file);
 }
 void TestPanels(){
  testing=true;
  foreach(string kind in new[]{"Memory","Controls","Home","Start","Processor","Leva"})OpenPanel(kind,Width/2);
  Log("Panel smoke test finished");
 }
}






