using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Threading.Tasks;
partial class Leva {
 BitmapSource pendingSnip;
 bool snipping;
 static Int32Rect Region(Point start,Point end,double sx,double sy,int width,int height){
  int x=Math.Max(0,Math.Min(width,(int)Math.Floor(Math.Min(start.X,end.X)*sx)));
  int y=Math.Max(0,Math.Min(height,(int)Math.Floor(Math.Min(start.Y,end.Y)*sy)));
  int right=Math.Min(width,(int)Math.Ceiling(Math.Max(start.X,end.X)*sx));
  int bottom=Math.Min(height,(int)Math.Ceiling(Math.Max(start.Y,end.Y)*sy));
  return new Int32Rect(x,y,Math.Max(0,right-x),Math.Max(0,bottom-y));
 }
 void TakeSnip(){CaptureRegion(false);}
 async void CaptureRegion(bool picking){
  if(snipping)return;
  snipping=true;FinishPanel();
  Window overlay=null;
  try{
   await Task.Delay(330);
   if(shuttingDown)return;
   var bounds=monitor.Bounds;
   BitmapSource screen;
   using(var image=new System.Drawing.Bitmap(bounds.Width,bounds.Height,System.Drawing.Imaging.PixelFormat.Format24bppRgb)){
    using(var graphics=System.Drawing.Graphics.FromImage(image))graphics.CopyFromScreen(bounds.Location,System.Drawing.Point.Empty,bounds.Size);
    var handle=image.GetHbitmap();
    try{screen=Imaging.CreateBitmapSourceFromHBitmap(handle,IntPtr.Zero,Int32Rect.Empty,BitmapSizeOptions.FromEmptyOptions());screen.Freeze();}
    finally{DeleteObject(handle);}
   }
   double width=bounds.Width/scale,height=bounds.Height/scale;
   overlay=new Window{Title="Leva snip",ShowInTaskbar=false,Topmost=true,WindowStyle=WindowStyle.None,ResizeMode=ResizeMode.NoResize,Left=bounds.Left/scale,Top=bounds.Top/scale,Width=width,Height=height,Cursor=Cursors.Cross};
   var grid=new Grid();overlay.Content=grid;
   grid.Children.Add(new Image{Source=screen,Stretch=Stretch.Fill});
   var cut=new RectangleGeometry();
   var mask=new System.Windows.Shapes.Path{Data=new CombinedGeometry(GeometryCombineMode.Exclude,new RectangleGeometry(new Rect(0,0,width,height)),cut),Fill=Solid("#80000000")};
   grid.Children.Add(mask);
   grid.Children.Add(new System.Windows.Shapes.Path{Data=cut,Stroke=Pink,StrokeThickness=1.5});
   var help=Boxed(Txt(picking?"Click a color     ·     Esc to cancel":"Drag to capture     ·     Esc to cancel",15));help.HorizontalAlignment=HorizontalAlignment.Center;help.VerticalAlignment=VerticalAlignment.Top;help.Margin=new Thickness(0,24,0,0);grid.Children.Add(help);
   Point origin=new Point();bool dragging=false;
   overlay.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.Escape)overlay.Close();};
   overlay.MouseRightButtonDown+=delegate{overlay.Close();};
   overlay.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){
    origin=e.GetPosition(grid);dragging=true;help.Visibility=Visibility.Collapsed;overlay.CaptureMouse();
   };
   overlay.MouseMove+=delegate(object sender,MouseEventArgs e){if(dragging)cut.Rect=new Rect(origin,e.GetPosition(grid));};
   overlay.MouseLeftButtonUp+=delegate(object sender,MouseButtonEventArgs e){
    if(!dragging)return;
    dragging=false;overlay.ReleaseMouseCapture();
    if(picking){
     Point point=e.GetPosition(grid);
     int x=Math.Max(0,Math.Min(bounds.Width-1,(int)(point.X*bounds.Width/grid.ActualWidth)));
     int y=Math.Max(0,Math.Min(bounds.Height-1,(int)(point.Y*bounds.Height/grid.ActualHeight)));
     var one=new FormatConvertedBitmap(new CroppedBitmap(screen,new Int32Rect(x,y,1,1)),PixelFormats.Bgra32,null,0);
     var pixel=new byte[4];one.CopyPixels(pixel,4,0);sampled=String.Format("#{0:X2}{1:X2}{2:X2}",pixel[2],pixel[1],pixel[0]);
     overlay.Close();Dispatcher.BeginInvoke(new Action(delegate{OpenPanel("Color",HomeX);}));return;
    }
    var region=Region(origin,e.GetPosition(grid),bounds.Width/grid.ActualWidth,bounds.Height/grid.ActualHeight,bounds.Width,bounds.Height);
    if(region.Width<3||region.Height<3){help.Visibility=Visibility.Visible;return;}
    var cropped=new CroppedBitmap(screen,region);cropped.Freeze();
    var stride=(cropped.PixelWidth*cropped.Format.BitsPerPixel+7)/8;
    var pixels=new byte[stride*cropped.PixelHeight];
    cropped.CopyPixels(pixels,stride,0);
    pendingSnip=BitmapSource.Create(cropped.PixelWidth,cropped.PixelHeight,96,96,cropped.Format,cropped.Palette,pixels,stride);
    pendingSnip.Freeze();
    overlay.Close();
    Dispatcher.BeginInvoke(new Action(delegate{if(!shuttingDown)OpenPanel("Clips",HomeX);pendingSnip=null;}));
   };
   overlay.Deactivated+=delegate{if(overlay.IsVisible)overlay.Close();};
   overlay.Closed+=delegate{snipping=false;};
   overlay.Show();overlay.Activate();
  }catch(Exception ex){snipping=false;Log("Snip "+ex.GetType().Name);if(overlay!=null&&overlay.IsVisible)overlay.Close();}
 }
}
