using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.InteropServices;
using System.IO;
using Path=System.IO.Path;
using Point=System.Windows.Point;
partial class Leva {
 class TrayEntry{
  public string title,key;
  public AutomationElement element;
  public ImageSource icon;
 }
 [DllImport(u)]static extern bool SetCursorPos(int x,int y);
 [DllImport(u)]static extern void mouse_event(uint flags,uint x,uint y,uint data,UIntPtr info);
 static AutomationElement Overflow(){
  var match=new PropertyCondition(AutomationElement.ClassNameProperty,"TopLevelWindowForOverflowXamlIsland");
  return AutomationElement.RootElement.FindFirst(TreeScope.Children,match);
 }
 static bool InvokeIcon(AutomationElement el){
  object action;
  if(el==null||!el.TryGetCurrentPattern(InvokePattern.Pattern,out action))return false;
  ((InvokePattern)action).Invoke();return true;
 }
 static AutomationElement[] TrayButtons(AutomationElement host){
  return host.FindAll(TreeScope.Descendants,System.Windows.Automation.Condition.TrueCondition).Cast<AutomationElement>().Where(n=>n.Current.ClassName=="SystemTray.NormalButton").ToArray();
 }
 static ImageSource ReadTrayIcon(AutomationElement b){
  try{
   var icon=b.FindFirst(TreeScope.Descendants,new PropertyCondition(AutomationElement.ClassNameProperty,"Image"));
   if(icon==null)return null;
   var r=icon.Current.BoundingRectangle;
   if(r.IsEmpty||r.Width>56||r.Height>56||r.Width<12||r.Height<12)return null;
   if(AutomationElement.FromPoint(new Point(r.X+r.Width/2,r.Y+r.Height/2)).Current.ProcessId!=b.Current.ProcessId)return null;
   using(var bitmap=new System.Drawing.Bitmap((int)r.Width,(int)r.Height)){
    using(var g=System.Drawing.Graphics.FromImage(bitmap))g.CopyFromScreen((int)r.X,(int)r.Y,0,0,bitmap.Size);
    var h=bitmap.GetHbitmap();
    try{var src=Imaging.CreateBitmapSourceFromHBitmap(h,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());src.Freeze();return src;}
    finally{DeleteObject(h);}
   }
  }catch{return null;}
 }
 static List<TrayEntry> FindTrayEntries(string target,bool context){
  var result=new List<TrayEntry>();
  var host=AutomationElement.FromHandle(Tray);
  AutomationElement chevron=null;
  for(int retry=0;retry<8;retry++){
   host=AutomationElement.FromHandle(Tray);
   var entries=TrayButtons(host);
   chevron=entries.FirstOrDefault(el=>System.Text.RegularExpressions.Regex.IsMatch(el.Current.Name,@"hidden icons?|hidden icon menu|overflow",System.Text.RegularExpressions.RegexOptions.IgnoreCase));
   if(chevron!=null||retry==7)break;
   Thread.Sleep(90);
  }
  bool opened=false,acted=false;
  try{
   Log("Tray button available="+(chevron!=null));
   var popup=Overflow();
   if((popup==null||popup.Current.IsOffscreen)&&chevron!=null){
    opened=InvokeIcon(chevron);
    for(int i=0;i<10;i++){Thread.Sleep(70);popup=Overflow();if(popup!=null&&!popup.Current.IsOffscreen)break;}
   }
   Log("Tray expansion="+opened+" popup="+(popup!=null));
   var nodes=new List<AutomationElement>();
   if(popup!=null&&!popup.Current.IsOffscreen&&popup.Current.ProcessId==host.Current.ProcessId){
    Thread.Sleep(180);nodes.AddRange(TrayButtons(popup));
   }
   nodes.AddRange(TrayButtons(host).Where(el=>el.Current.AutomationId=="NotifyItemIcon"));
   foreach(var el in nodes){
    string n=(el.Current.Name??"").Trim();
    if(n.Length==0)continue;
    string title=n.Split('\r','\n')[0].Trim();
    if(title.Length==0)continue;
    var entry=new TrayEntry{title=title,key=title,element=el};
    if(target==null)entry.icon=ReadTrayIcon(el);
    result.Add(entry);
   }
   Log("Tray enumeration rows="+nodes.Count+" named="+result.Count);
   if(target==null)return result;
   var hits=result.Where(t=>t.key==target).ToList();
   if(hits.Count!=1)throw new Exception("This icon changed or is ambiguous. Use Windows tray.");
   var element=hits[0].element;
   if(!context)acted=InvokeIcon(element);
   else{
    var rect=element.Current.BoundingRectangle;
    if(rect.IsEmpty)throw new Exception("Icon is no longer visible.");
    int x=(int)(rect.Left+rect.Width/2),y=(int)(rect.Top+rect.Height/2);
    var hit=AutomationElement.FromPoint(new Point(x,y));
    bool safe=false;
    for(int i=0;i<4&&hit!=null;i++){
     if(Automation.Compare(hit,element)){safe=true;break;}
     if(popup!=null&&Automation.Compare(hit,popup)){
      var at=TrayButtons(popup).Where(item=>item.Current.BoundingRectangle.Contains(x,y)).ToList();
      safe=at.Count==1&&Automation.Compare(at[0],element)&&at[0].Current.Name.Trim().Split('\r','\n')[0].Trim()==target;
      break;
     }
     hit=TreeWalker.RawViewWalker.GetParent(hit);
    }
    if(!safe)throw new Exception("Icon is covered. Use Windows tray.");
    if(SetCursorPos(x,y)){
     mouse_event(8,0,0,0,UIntPtr.Zero);mouse_event(16,0,0,0,UIntPtr.Zero);acted=true;
    }
   }
   if(!acted)throw new Exception("This icon did not respond.");
   return result;
  }finally{
   if(opened&&!acted&&chevron!=null)try{var p=Overflow();if(p!=null&&!p.Current.IsOffscreen)InvokeIcon(chevron);}catch{}
  }
 }
 bool trayScan;
 void TrayPanel(StackPanel s,Window w){
  var status=Txt("Reading Explorer icons…",13,muted);status.TextWrapping=TextWrapping.Wrap;
  var area=new StackPanel();
  var scroll=new ScrollViewer{Content=area,Height=Math.Min(344,Usable-250),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
  new WheelMotion(scroll);
  var filter=Input("Filter tray icons");AutomationProperties.SetName(filter,"Filter tray icons");
  s.Children.Add(Boxed(filter,6));s.Children.Add(status);s.Children.Add(scroll);
  var pinned=pinKeys;string requested=targetIcon;bool menuRequested=targetMenu;
  var rows=new List<TrayEntry>();
  Action redraw=null;Action<string,bool> scan=null;
  redraw=delegate{
   area.Children.Clear();
   foreach(var entry in rows.OrderByDescending(e=>pinned.Contains(e.key)).ThenBy(e=>e.title)){
    if(entry.title.IndexOf(filter.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
    var line=new StackPanel{Orientation=Orientation.Horizontal};
    if(entry.icon!=null)line.Children.Add(new Image{Source=entry.icon,Width=22,Height=22});
    else line.Children.Add(Txt(entry.title.Substring(0,1),17,Pale));
    var title=Txt(entry.title,14);title.Margin=new Thickness(10,0,0,0);title.Width=182;line.Children.Add(title);
    var open=Btn(line,()=>scan(entry.key,false));open.ToolTip=entry.title;AutomationProperties.SetName(open,"Tray app "+entry.title);
    open.PreviewMouseRightButtonUp+=delegate(object o,System.Windows.Input.MouseButtonEventArgs e){e.Handled=true;scan(entry.key,true);};
    var actions=new StackPanel{Orientation=Orientation.Horizontal};
    var pin=Btn(pinned.Contains(entry.key)?"★":"☆",delegate{
     if(!pinned.Remove(entry.key))pinned.Add(entry.key);StoreList("tray-pins.txt",pinned);dirty=true;redraw();
    });
    pin.ToolTip=pinned.Contains(entry.key)?"Remove from pill":"Pin to pill";AutomationProperties.SetName(pin,pin.ToolTip+" "+entry.title);actions.Children.Add(pin);
    var menu=Btn("···",()=>scan(entry.key,true));menu.ToolTip="App menu";actions.Children.Add(menu);
    area.Children.Add(Pair(open,actions));
   }
   foreach(var missing in pinned.Where(k=>!rows.Any(t=>t.key==k)&&k.IndexOf(filter.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0).ToList()){
    var label=Txt(missing+"   ·   Offline",13,muted);label.Width=218;
    area.Children.Add(Pair(label,Btn("Unpin",delegate{pinned.Remove(missing);StoreList("tray-pins.txt",pinned);dirty=true;redraw();})));
   }
   if(area.Children.Count==0)area.Children.Add(Boxed(Txt(rows.Count==0?"Use Windows tray for all icons.":"No matches",14,muted)));
  };
  scan=async delegate(string key,bool menu){
   if(trayScan||shuttingDown||fly!=w)return;
   trayScan=true;choosing=true;trayMode=true;showTrayUntil=clock.ElapsedMilliseconds+14000;
   bool success=false;
   try{
    status.Text="Reading Explorer icons…";ShowWindow(Tray,8);
    Keys(66);await Task.Delay(420);if(fly!=w)return;
    var read=await Task.Run(()=>FindTrayEntries(key,menu));
    if(key==null&&read.Count==0&&fly==w&&!shuttingDown){
     await Task.Delay(550);
     if(fly!=w||shuttingDown)return;
     ShowWindow(Tray,8);Keys(66);await Task.Delay(700);
     if(fly!=w||shuttingDown)return;
     read=await Task.Run(()=>FindTrayEntries(null,false));
    }
    if(fly!=w)return;
    if(key!=null){success=true;FinishPanel();return;}
    rows=read;trayItems=read;dirty=true;
    status.Text=rows.Count+" icons   ·   ★ pin to pill     ··· app menu";redraw();
   }catch(Exception ex){Log("Tray scan "+ex.GetType().Name);status.Text="Explorer changed. Refresh or open Windows tray.";}
   finally{
    trayScan=false;choosing=false;
    if(success){showTrayUntil=clock.ElapsedMilliseconds+3500;}
    else{
     trayMode=false;if(!shuttingDown)ShowWindow(Tray,0);
     if(fly==w){w.Activate();tracking=false;leaveAt=0;filter.Focus();}
    }
   }
  };
  filter.TextChanged+=delegate{redraw();};
  var foot=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  foot.Children.Add(Btn("Refresh",()=>scan(null,false)));foot.Children.Add(Btn("Windows tray",delegate{if(!trayScan)TrayAccess();}));s.Children.Add(foot);
  w.ContentRendered+=delegate{scan(requested,menuRequested);};
 }
}
