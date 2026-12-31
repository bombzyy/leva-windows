using System;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Automation;

partial class Leva {
 readonly List<Tile> running=new List<Tile>();
 string selectedApp;
 [DllImport(u,CharSet=CharSet.Unicode)]static extern int GetWindowText(IntPtr h,StringBuilder s,int count);
 [DllImport("dwmapi")]static extern int DwmRegisterThumbnail(IntPtr dest,IntPtr src,out IntPtr id);
 [DllImport("dwmapi")]static extern int DwmUnregisterThumbnail(IntPtr id);
 [DllImport("dwmapi")]static extern int DwmUpdateThumbnailProperties(IntPtr id,ref PreviewOptions options);
 [DllImport("dwmapi")]static extern int DwmQueryThumbnailSourceSize(IntPtr id,out PreviewSize size);
 [StructLayout(LayoutKind.Sequential)]struct PreviewSize{public int x,y;}
 [StructLayout(LayoutKind.Sequential)]struct PreviewOptions{
  public int flags,left,top,right,bottom,x1,y1,x2,y2;
  public byte opacity;
  public int visible,client;
 }
 [DllImport(u)]static extern bool SetWindowPos(IntPtr hwnd,IntPtr after,int left,int top,int width,int height,uint flags);
 [DllImport(u)]static extern bool ShowWindowAsync(IntPtr hwnd,int how);
 void WindowMenu(Button button,IntPtr handle,Tile appTile=null){
  int original;GetWindowThreadProcessId(handle,out original);
  var menu=new ContextMenu{Background=card,Foreground=Brushes.White};
  menu.Opened+=delegate{choosing=true;};menu.Closed+=delegate{choosing=false;};
  Action<string,Action> add=(text,action)=>{
   var entry=new MenuItem{Header=text,Padding=new Thickness(12,7,12,7)};
   entry.Click+=delegate{
    int pid;GetWindowThreadProcessId(handle,out pid);
    if(pid!=original||!IsWindowVisible(handle))return;
    menu.IsOpen=false;choosing=false;FinishPanel();action();
   };menu.Items.Add(entry);
  };
  if(appTile!=null){
   add("Switch to app",delegate{if(IsIconic(handle))ShowWindow(handle,9);SetForegroundWindow(handle);});
   add("Show windows",()=>ShowWindows(SystemX,appTile.path));
   menu.Items.Add(new Separator());
  }
  Action<System.Windows.Forms.Screen,int> place=(display,side)=>{
   var box=display.WorkingArea;
   int width=side==0?(int)(box.Width*.76):box.Width/2;
   int height=side==0?(int)(box.Height*.8):box.Height;
   int left=box.Left+(side<0?0:side==0?(box.Width-width)/2:box.Width-width);
   if(IsIconic(handle)||IsZoomed(handle))ShowWindowAsync(handle,9);
   SetWindowPos(handle,IntPtr.Zero,left,box.Top+(box.Height-height)/2,width,height,0x4004);
   SetForegroundWindow(handle);
  };
  add("Left half",()=>place(monitor,-1));add("Center",()=>place(monitor,0));add("Right half",()=>place(monitor,1));
  foreach(var d in displays)if(d.DeviceName!=monitor.DeviceName){var screen=d;add("Move to "+screen.DeviceName,()=>place(screen,0));}
  add("Maximize",()=>ShowWindowAsync(handle,3));add("Minimize",()=>ShowWindowAsync(handle,6));
  if(appTile!=null){
   menu.Items.Add(new Separator());
   if(appTile.windows.Count>1)add("Close window",()=>PostMessage(handle,16,IntPtr.Zero,IntPtr.Zero));
   var windows=appTile.windows.Select(h=>{int pid;GetWindowThreadProcessId(h,out pid);return Tuple.Create(h,pid);}).ToArray();
   add("End app",delegate{
    foreach(var item in windows){
     int pid;GetWindowThreadProcessId(item.Item1,out pid);
     if(pid!=0&&pid==item.Item2&&IsWindowVisible(item.Item1))PostMessage(item.Item1,16,IntPtr.Zero,IntPtr.Zero);
    }
   });
  }
  button.ContextMenu=menu;
 }
 void ShowWindows(double x,string path=null){
  selectedApp=path;OpenPanel("Windows",x);
 }
 void WindowShelf(StackPanel panel,Window owner){
  var filter=Input("Filter windows");AutomationProperties.SetName(filter,"Filter windows");
  var hint=Txt("Filter by title or app",14,muted);hint.IsHitTestVisible=false;hint.Margin=new Thickness(9,0,0,0);
  var wrap=new Grid();wrap.Children.Add(filter);wrap.Children.Add(hint);panel.Children.Add(Boxed(wrap));
  filter.TextChanged+=delegate{hint.Visibility=filter.Text.Length==0?Visibility.Visible:Visibility.Hidden;};
  int count=running.Where(t=>selectedApp==null||t.path==selectedApp).Sum(t=>t.windows.Count);
  bool compact=selectedApp!=null;
  int columns=count<=1?1:2,rows=count<=2?1:2;
  var grid=new UniformGrid{Columns=columns,Rows=rows,Height=count==1?(compact?163:195):count==2?(compact?130:162):Math.Min(compact?258:324,Math.Max(190,Usable-334))};
  panel.Children.Add(grid);
  var nav=new UniformGrid{Columns=3};
  int page=0;
  string app=selectedApp;
  var shortcuts=new List<Action>();
  var handles=new List<IntPtr>();
  Action clear=delegate{foreach(var id in handles)if(id!=IntPtr.Zero)DwmUnregisterThumbnail(id);handles.Clear();};
  owner.Closed+=delegate{clear();};
  Action render=null,first=null;
  var back=Btn("Previous",delegate{page--;render();});
  var all=Btn("All windows",delegate{app=null;filter.Clear();page=0;render();});
  var next=Btn("Next",delegate{page++;render();});
  nav.Children.Add(back);nav.Children.Add(all);nav.Children.Add(next);if(count>4||app!=null)panel.Children.Add(nav);
  panel.Children.Add(Btn("Task view   ·   Desktops",delegate{FinishPanel();Keys(9);}));

  Func<IntPtr,string> caption=h=>{var b=new StringBuilder(512);GetWindowText(h,b,512);return b.ToString();};
  var preview=new List<Tuple<Border,IntPtr>>();
  render=delegate{
   clear();shortcuts.Clear();grid.Children.Clear();preview.Clear();first=null;
   var matches=running.Where(t=>app==null||t.path==app).SelectMany(t=>t.windows.Select(h=>new{tile=t,h,title=caption(h)}))
    .Where(a=>a.title.Length>0&&(a.title+" "+a.tile.name).IndexOf(filter.Text.Trim(),StringComparison.CurrentCultureIgnoreCase)>=0).ToList();

   if(matches.Count>grid.Columns*grid.Rows&&matches.Count>0){columns=grid.Columns=2;rows=grid.Rows=2;grid.Height=Math.Min(compact?258:324,Math.Max(190,Usable-334));}
   if(nav.Parent==null&&matches.Count>4)panel.Children.Insert(panel.Children.Count-1,nav);
   page=Math.Max(0,Math.Min(page,(matches.Count-1)/4));
   back.IsEnabled=page>0;next.IsEnabled=(page+1)*4<matches.Count;
   all.Content=app==null?"All   ·   "+matches.Count:"Show all";
   if(matches.Count==0)grid.Children.Add(Txt("No matching windows",14,muted));
   foreach(var a in matches.Skip(page*4).Take(4)){
    var row=new StackPanel();
    double cardWidth=columns==1?(compact?245:354):(compact?122:198);
    var frame=new Border{Width=cardWidth,Height=grid.Height/rows-54,Background=Brushes.Black,CornerRadius=new CornerRadius(8),
     Child=new Image{Source=a.tile.icon,Height=30,Width=30}};
    row.Children.Add(frame);
    var label=Txt(a.title,13);label.Width=cardWidth;label.Margin=new Thickness(0,6,0,0);label.TextTrimming=TextTrimming.CharacterEllipsis;row.Children.Add(label);
    Action activate=delegate{
     if(!IsWindowVisible(a.h)){render();return;}
     FinishPanel();if(IsIconic(a.h))ShowWindow(a.h,9);SetForegroundWindow(a.h);
    };
    if(first==null)first=activate;
    shortcuts.Add(activate);
    label.Text=shortcuts.Count+"   "+a.title;
    var b=Btn(row,activate);b.Padding=new Thickness(5);b.ToolTip=a.title;
    AutomationProperties.SetName(b,"Switch to "+a.title);
    b.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
     if(e.Key==Key.Delete||(e.Key==Key.W&&Keyboard.Modifiers==ModifierKeys.Control)){
      e.Handled=true;
      if(IsWindowVisible(a.h)&&caption(a.h)==a.title){
       FinishPanel();PostMessage(a.h,16,IntPtr.Zero,IntPtr.Zero);
      }
     }
    };
    WindowMenu(b,a.h);grid.Children.Add(b);preview.Add(Tuple.Create(frame,a.h));
   }
  };
  filter.TextChanged+=delegate{page=0;render();};
  filter.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Enter&&first!=null)first();};
  owner.PreviewKeyDown+=delegate(object sender,KeyEventArgs e){
   var key=e.Key==Key.System?e.SystemKey:e.Key;
   int i=(int)key-(int)Key.D1;
   if(i>=0&&i<shortcuts.Count&&(Keyboard.Modifiers==ModifierKeys.Alt||Keyboard.Modifiers==ModifierKeys.Control)){
    e.Handled=true;shortcuts[i]();return;
   }
   if(e.Key==Key.PageDown&&next.IsEnabled){page++;render();e.Handled=true;}
   if(e.Key==Key.PageUp&&back.IsEnabled){page--;render();e.Handled=true;}
   if(e.Key==Key.Down&&filter.IsKeyboardFocused&&shortcuts.Count>0){((Button)grid.Children[0]).Focus();e.Handled=true;}
  };
  owner.Loaded+=delegate{filter.Focus();};
  render();
  Later(owner,delegate{
   if(collapsing||fly!=owner){clear();return;}
   if(clock.ElapsedMilliseconds-openedAt<400)return;
   if(handles.Count==0)foreach(var pair in preview){
    IntPtr id;if(DwmRegisterThumbnail(new WindowInteropHelper(owner).Handle,pair.Item2,out id)!=0)id=IntPtr.Zero;
    handles.Add(id);
   }
   var dpi=PresentationSource.FromVisual(owner).CompositionTarget.TransformToDevice;
   for(int i=0;i<handles.Count;i++){
    var id=handles[i];PreviewSize size;
    if(id==IntPtr.Zero||DwmQueryThumbnailSourceSize(id,out size)!=0||size.x<=0||size.y<=0)continue;
    var frame=preview[i].Item1;var p=frame.TranslatePoint(new Point(),owner);
    double k=Math.Min(frame.ActualWidth/size.x,frame.ActualHeight/size.y);
    double x=p.X+(frame.ActualWidth-k*size.x)*.5,y=p.Y+(frame.ActualHeight-k*size.y)*.5;
    var opts=new PreviewOptions{flags=13,left=(int)(x*dpi.M11),top=(int)(y*dpi.M22),right=(int)((x+size.x*k)*dpi.M11),bottom=(int)((y+size.y*k)*dpi.M22),opacity=255,visible=y>=0&&y+size.y*k<=owner.ActualHeight?1:0};
    DwmUpdateThumbnailProperties(id,ref opts);
   }
  },100);
 }
}
