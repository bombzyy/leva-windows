using System;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;

partial class Leva {
 // The owner and popup share a crest. The tail of the popup overlaps the
 // crest but stops above the dock artwork, leaving the same button clickable.
 Window morphWindow;
 Border sheet;
 System.Windows.Shapes.Path skin;
 Grid contentMask;
 double phase,anchor,panelHeight,sourceX,openingX,openingY;
 long openedAt;
 long animationAt,leaveAt,lastDismiss,hoverSince;
 bool collapsing,tracking,edgeArmed,shuttingDown;
 string dismissedTitle;
 void Forget(Window w){
  if(w!=morphWindow)return;
  CompositionTarget.Rendering-=MorphFrame;
  morphWindow=null;sheet=null;skin=null;contentMask=null;
  if(fly==w){fly=null;choosing=false;}
  leaveAt=0;collapsing=false;exitAt=clock.ElapsedMilliseconds+115;
 }
 void FinishPanel(){
  var w=morphWindow;
  if(w==null)return;
  Forget(w);
  if(w.IsVisible)w.Close();
 }
 void Fold(){
  if(morphWindow==null||collapsing||choosing)return;
  lastDismiss=clock.ElapsedMilliseconds;Log("Fold "+morphWindow.Title+" after "+(lastDismiss-openedAt)+"ms");dismissedTitle=morphWindow.Title;
  collapsing=true;sheet.IsHitTestVisible=false;
  StartFrames();
 }
 void StartFrames(){
  CompositionTarget.Rendering-=MorphFrame;
  animationAt=clock.ElapsedMilliseconds;
  CompositionTarget.Rendering+=MorphFrame;
 }
 void MorphFrame(object sender,EventArgs e){
  long now=clock.ElapsedMilliseconds;
  double dt=Math.Min(45,now-animationAt);
  animationAt=now;
  if(morphWindow==null)return;
  phase=Math.Max(0,Math.Min(1,phase+rates[paceIndex]*(collapsing?-dt/188:dt/315)));
  if(paceIndex==3||!SystemParameters.ClientAreaAnimation)phase=collapsing?0:1;
  if(phase==0&&collapsing){FinishPanel();return;}
  PaintFlow();
  if(phase==1&&!collapsing)CompositionTarget.Rendering-=MorphFrame;
 }
 void PaintFlow(){
  double p=phase,h=panelHeight,width=morphWindow.Width;
  double travel=1-Math.Pow(1-p,3);
  double bloom=Smooth(Math.Min(1,p*1.65));
  double pop=7*Math.Sin(Math.PI*Smooth((p-.5)/.5));
  double top=(h+21)*(1-travel)+8*travel-pop;
  double l=(anchor-27)*(1-bloom),r=width-(width-anchor-27)*(1-bloom);
  double baseY=h+29-17*Smooth((p-.4)/.5)-6*pop;
  double depth=baseY-top,radius=Math.Min(34,Math.Min((r-l)*.38,depth*.5));
  Geometry shape=new RectangleGeometry(new Rect(l,top,r-l,depth),radius,radius);
  double bridge=1-Smooth((p-.38)/.35);
  if(bridge>0&&p>.04){
   double neck=Math.Min(Math.Min(anchor-l,r-anchor)*.83,115)*bridge;
   double y=baseY-Math.Min(11,depth*.36),foot=h+29;
   var join=new StreamGeometry();
   using(var c=join.Open()){
    c.BeginFigure(new Point(anchor-neck,y),true,true);
    c.BezierTo(new Point(anchor-neck,y+7),new Point(anchor-neck*.24,foot-6),new Point(anchor-neck*.43,foot),true,true);
    c.LineTo(new Point(anchor+neck*.43,foot),true,true);
    c.BezierTo(new Point(anchor+neck*.24,foot-6),new Point(anchor+neck,y+7),new Point(anchor+neck,y),true,true);
   }
   shape=new CombinedGeometry(GeometryCombineMode.Union,shape,join);
  }
  shape.Freeze();skin.Data=shape;
  double reveal=Smooth((p-.12)/.75);
  double s=.72+.28*reveal+pop*.008;
  double dy=(1-reveal)*Math.Min(114,h*.25)-pop*5;
  sheet.RenderTransform=new MatrixTransform(s,0,0,s,anchor*(1-s),h*(1-s)+dy);
  sheet.Clip=null;
  contentMask.Clip=shape;
  sheet.Opacity=Smooth((p-.19)/.55);
  if(p==1||p==0)dirty=true;
 }
 void Attach(Window w,Border frame,double x){
  var root=new Grid();
  panelHeight=Math.Ceiling(frame.DesiredSize.Height);
  w.Top=Top+6-panelHeight;
  w.SizeToContent=SizeToContent.Manual;
  w.Height=panelHeight+29;
  w.Content=null;
  sheet=frame;sheet.Background=Brushes.Transparent;sheet.BorderThickness=new Thickness(0);
  sheet.Height=panelHeight;sheet.VerticalAlignment=VerticalAlignment.Top;
  var tint=new LinearGradientBrush(Color.FromRgb(30,27,32),Color.FromRgb(16,15,18),90);
  skin=new System.Windows.Shapes.Path{Fill=tint,Stroke=Solid("#25FFFFFF"),StrokeThickness=1,Stretch=Stretch.None};
  contentMask=new Grid();contentMask.Children.Add(sheet);
  root.Children.Add(skin);root.Children.Add(contentMask);w.Content=root;
  sourceX=x+Left;anchor=Math.Max(46,Math.Min(w.Width-46,x+Left-w.Left));
  morphWindow=w;phase=0;leaveAt=0;tracking=false;collapsing=false;
  Pos mouse;GetCursorPos(out mouse);openingX=mouse.x/scale;openingY=mouse.y/scale;
  openedAt=clock.ElapsedMilliseconds;
  w.Closing+=delegate{Forget(w);};
  w.Deactivated+=delegate{
   Dispatcher.BeginInvoke(new Action(delegate{
    if(morphWindow==w&&!choosing&&!w.IsActive&&!shuttingDown&&clock.ElapsedMilliseconds-openedAt>380&&GetForegroundWindow()!=hwnd)Fold();
   }));
  };
  PaintFlow();w.Show();w.Activate();if(morphWindow!=w)return;StartFrames();
  Log("Opened "+w.Title);
 }
 void FollowPanel(double x,double y,long now){
  if(morphWindow==null||collapsing||choosing)return;
  if(Math.Abs(x-openingX)+Math.Abs(y-openingY)>6)tracking=true;
  bool inPanel=x>=fly.Left-8&&x<=fly.Left+fly.Width+8&&y>=fly.Top-8&&y<=fly.Top+fly.Height;
  bool onSource=Math.Abs(x-sourceX)<(fly.Title.EndsWith("Start")?65:118)&&y>Top;
  if(!inPanel&&!onSource&&Mouse.Captured==null&&now-openedAt>90&&(GetAsyncKeyState(1)<0||GetAsyncKeyState(2)<0)){Fold();return;}
  if(inPanel||onSource||!tracking||Mouse.Captured!=null){leaveAt=0;return;}
  if(leaveAt==0)leaveAt=now+290;
  if(now>=leaveAt)Fold();
 }
 void TrackEdge(double x,double gap,long now,bool full){
  if(full||x<0||x>Width||gap<0){strength=0;edgeArmed=false;hoverSince=0;return;}
  if(!edgeArmed){
   // Only deliberate edge approaches can reveal the hidden taskbar.
   if(HideEnabled&&gap>Math.Max(15,hidden+9)){hoverSince=0;strength=0;return;}
   if(!HideEnabled&&gap>61){strength=0;return;}
   if(hoverSince==0)hoverSince=now;
   if(HideEnabled&&gap>3&&now-hoverSince<65)return;
   edgeArmed=true;
  }
  if(gap<=89){aim=Math.Max(OffsetX+80,Math.Min(Width-OffsetX-45,x));strength=1;exitAt=now+170;}
  else if(now>exitAt){edgeArmed=false;hoverSince=0;strength=0;}
 }
}

