using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using Path=System.IO.Path;
partial class Leva {
 readonly List<string> pinKeys=new List<string>();
 List<TrayEntry> trayItems=new List<TrayEntry>();
 string targetIcon;
 bool targetMenu;
 double TrayX{get{return OffsetX+(Width>=1020?327:192);}}
 void LoadTrayPins(){
  try{
   var file=Path.Combine(dataDir,"tray-pins.txt");
   if(File.Exists(file))pinKeys.AddRange(File.ReadAllLines(file).Where(k=>k.Length>0).Distinct());
  }catch{Log("Unable to load tray selections");}
 }
 void DrawTrayPill(DrawingContext dc){
  Group(dc,TrayX,delegate(double y){
   var accent=Color.FromRgb(255,121,162);
   var tint=new SolidColorBrush(Color.FromArgb(52,255,121,162));
   var rimColor=new SolidColorBrush(Color.FromArgb(126,255,121,162));
   int n=Math.Min(pinKeys.Count,3);
   double width=32+n*20;
   dc.DrawRoundedRectangle(tint,new Pen(rimColor,1),new Rect(TrayX-width/2,y-14,width,28),14,14);
   for(int i=0;i<n;i++){
    double x=TrayX-width/2+15+20*i;
    string name=pinKeys[i];var row=trayItems.FirstOrDefault(a=>a.key==name);
    if(row!=null&&row.icon!=null)dc.DrawImage(row.icon,new Rect(x-8,y-8,16,16));
    else Label(dc,name.Substring(0,1).ToUpperInvariant(),x,y,11,Brushes.White);
   }
   double mark=TrayX+n*10;
   if(pinKeys.Count>3)Label(dc,"+"+(pinKeys.Count-3),mark,y,10,Brushes.White);
   else{
    var pen=new Pen(new SolidColorBrush(accent),2){StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};
    dc.DrawLine(pen,new Point(mark-4,y+1.5),new Point(mark,y-2.5));
    dc.DrawLine(pen,new Point(mark,y-2.5),new Point(mark+4,y+1.5));
   }
  });
 }
 void OpenTrayAt(double x,bool menu){
  int n=Math.Min(pinKeys.Count,3);
  int i=(int)Math.Floor((x-TrayX+16+n*10-5)/20);
  OpenTrayIcon(i>=0&&i<n?pinKeys[i]:null,menu);
 }
 void OpenTrayIcon(string key,bool menu){
  if(trayScan)return;
  targetIcon=key;targetMenu=menu;
  OpenPanel("Tray",TrayX);
  targetIcon=null;targetMenu=false;
 }
 void BackgroundIcons(StackPanel s){
  var others=trayItems.Where(e=>!pinKeys.Contains(e.key)).ToList();
  var row=new StackPanel{Orientation=Orientation.Horizontal};
  foreach(var t in others){
   object content=t.icon==null?(object)Txt(t.title.Substring(0,1),15,Pale):new Image{Width=20,Height=20,Source=t.icon};
   var btn=Btn(content,()=>OpenTrayIcon(t.key,false));btn.ToolTip=t.title;btn.Padding=new Thickness(8);
   AutomationProperties.SetName(btn,"Background app "+t.title);
   btn.PreviewMouseRightButtonUp+=delegate(object o,System.Windows.Input.MouseButtonEventArgs e){e.Handled=true;OpenTrayIcon(t.key,true);};
   row.Children.Add(btn);
  }
  if(others.Count==0)row.Children.Add(Btn(trayItems.Count==0?"Load background apps":"Manage tray icons",()=>OpenTrayIcon(null,false)));
  var scroller=new ScrollViewer{Content=row,HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,Height=50};
  scroller.PreviewMouseWheel+=delegate(object o,System.Windows.Input.MouseWheelEventArgs e){if(scroller.ScrollableWidth>0){scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset-Math.Sign(e.Delta)*50);e.Handled=true;}};
  s.Children.Add(scroller);
 }
}
