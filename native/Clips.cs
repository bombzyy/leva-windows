using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Threading.Tasks;
using Windows.Media.Ocr;
using Windows.Graphics.Imaging;
using Windows.Storage.Streams;
using History=Windows.ApplicationModel.DataTransfer.Clipboard;
using Formats=Windows.ApplicationModel.DataTransfer.StandardDataFormats;
using BitmapFrame=System.Windows.Media.Imaging.BitmapFrame;
using BitmapDecoder=Windows.Graphics.Imaging.BitmapDecoder;
using Path=System.IO.Path;
using GridButtons=System.Windows.Controls.Primitives.UniformGrid;
partial class Leva {
 static async Task<string> ReadImageText(BitmapSource image){
  var engine=OcrEngine.TryCreateFromUserProfileLanguages();
  if(engine==null)return "Install an OCR language in Windows to read text.";
  var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
  using(var memory=new MemoryStream())
  using(var stream=new InMemoryRandomAccessStream()){
   png.Save(memory);
   using(var writer=new DataWriter(stream)){writer.WriteBytes(memory.ToArray());await writer.StoreAsync();writer.DetachStream();}
   stream.Seek(0);
   var decoder=await BitmapDecoder.CreateAsync(stream);
   var transform=new BitmapTransform();
   double scale=Math.Min(1,OcrEngine.MaxImageDimension/(double)Math.Max(image.PixelWidth,image.PixelHeight));
   if(scale<1){transform.ScaledWidth=(uint)Math.Max(1,image.PixelWidth*scale);transform.ScaledHeight=(uint)Math.Max(1,image.PixelHeight*scale);}
   using(var bitmap=await decoder.GetSoftwareBitmapAsync(BitmapPixelFormat.Bgra8,BitmapAlphaMode.Premultiplied,transform,ExifOrientationMode.IgnoreExifOrientation,ColorManagementMode.DoNotColorManage)){
    var result=await engine.RecognizeAsync(bitmap);
    return String.Join(Environment.NewLine,result.Lines.Select(line=>line.Text));
   }
  }
 }
 BitmapSource Annotate(BitmapSource source,Window owner){
  BitmapSource result=null;
  double k=Math.Min(1,Math.Min((Width-110)/source.PixelWidth,(Usable-100)/source.PixelHeight));
  var ink=new InkCanvas{Width=source.PixelWidth,Height=source.PixelHeight,Background=new ImageBrush(source){Stretch=Stretch.Fill},ClipToBounds=true};
  ink.DefaultDrawingAttributes.Color=((SolidColorBrush)Pink).Color;
  ink.DefaultDrawingAttributes.Width=ink.DefaultDrawingAttributes.Height=Math.Min(90,3/Math.Max(k,.04));
  var content=new StackPanel();
  var editor=new Window{Title="Leva markup",Owner=owner,Width=Math.Max(520,k*source.PixelWidth+40),Height=Math.Max(230,k*source.PixelHeight+116),Left=Left+(Width-Math.Max(520,k*source.PixelWidth+40))/2,Top=monitor.Bounds.Top/scale+20,WindowStyle=WindowStyle.ToolWindow,ResizeMode=ResizeMode.NoResize,ShowInTaskbar=false,Content=content,Background=Solid("#141317"),Topmost=true};
  var tools=new GridButtons{Columns=5,Margin=new Thickness(8)};
  tools.Children.Add(Btn("Pen",delegate{ink.EditingMode=InkCanvasEditingMode.Ink;ink.DefaultDrawingAttributes.IsHighlighter=false;ink.DefaultDrawingAttributes.Width=ink.DefaultDrawingAttributes.Height=Math.Min(90,3/k);}));
  tools.Children.Add(Btn("Highlight",delegate{ink.EditingMode=InkCanvasEditingMode.Ink;ink.DefaultDrawingAttributes.IsHighlighter=true;ink.DefaultDrawingAttributes.Width=ink.DefaultDrawingAttributes.Height=Math.Min(150,16/k);}));
  tools.Children.Add(Btn("Undo",delegate{if(ink.Strokes.Count>0)ink.Strokes.RemoveAt(ink.Strokes.Count-1);}));
  tools.Children.Add(Btn("Cancel",editor.Close));
  tools.Children.Add(Btn("Done",delegate{
   var visual=new DrawingVisual();
   using(var context=visual.RenderOpen()){
    context.DrawImage(source,new Rect(0,0,source.PixelWidth,source.PixelHeight));
    ink.Strokes.Draw(context);
   }
   var bmp=new RenderTargetBitmap(source.PixelWidth,source.PixelHeight,96,96,PixelFormats.Pbgra32);
   bmp.Render(visual);bmp.Freeze();result=bmp;editor.Close();
  },true));
  content.Children.Add(tools);
  content.Children.Add(new Viewbox{Width=source.PixelWidth*k,Height=source.PixelHeight*k,Child=ink});
  choosing=true;
  try{editor.ShowDialog();}finally{choosing=false;}
  return result;
 }
 void ClipPanel(StackPanel s,Window w){
  var tools=new GridButtons{Columns=3};s.Children.Add(tools);
  var info=Txt("Choose an image or load Windows history.",14,muted);info.Margin=new Thickness(6,10,0,6);info.TextWrapping=TextWrapping.Wrap;s.Children.Add(info);
  var area=new StackPanel();
  var scroll=new ScrollViewer{Content=area,Height=Math.Max(140,Math.Min(400,Usable-265)),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
  new WheelMotion(scroll);s.Children.Add(scroll);
  int version=0;
  Action<string> copy=text=>{try{Clipboard.SetText(text);info.Text="Copied";}catch{info.Text="Clipboard busy. Try again.";}}; 
  Action<BitmapSource> show=null;show=image=>{
   version++;area.Children.Clear();scroll.ScrollToTop();
   if(image==null){info.Text="No image on the clipboard.";return;}
   image.Freeze();
   info.Text=image.PixelWidth+" × "+image.PixelHeight+"    ·    Image preview";
   var preview=new Image{Source=image,Stretch=Stretch.Uniform,Height=175,ToolTip="Drag the image into another app"};
   preview.MouseMove+=delegate(object sender,System.Windows.Input.MouseEventArgs e){
    if(e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed||choosing)return;
    choosing=true;try{DragDrop.DoDragDrop(preview,new DataObject(DataFormats.Bitmap,image),DragDropEffects.Copy);}finally{choosing=false;}
   };
   area.Children.Add(preview);
   var actions=new GridButtons{Columns=2};area.Children.Add(actions);
   actions.Children.Add(Btn("Copy image",delegate{try{Clipboard.SetImage(image);info.Text="Image copied";}catch{info.Text="Clipboard busy";}}));
   actions.Children.Add(Btn("Markup",delegate{var edited=Annotate(image,w);if(edited!=null)show(edited);}));
   actions.Children.Add(Btn("New snip",TakeSnip));
   var text=Input("Recognized text");text.TextWrapping=TextWrapping.Wrap;text.AcceptsReturn=true;text.MinHeight=64;
   int token=version;
   actions.Children.Add(Btn("Read text",async delegate{
    info.Text="Reading on this PC…";
    try{
     var result=await ReadImageText(image);
     if(token!=version||fly!=w)return;
     text.Text=result;info.Text=String.IsNullOrWhiteSpace(result)?"No text detected":"Select or copy the text below.";
    }catch{if(token==version)info.Text="Could not read this image.";}
   },true));
   actions.Children.Add(Btn("Save to stash",delegate{
    try{
     var dir=Path.Combine(dataDir,"Screenshots");Directory.CreateDirectory(dir);
     var file=Path.Combine(dir,"Leva "+DateTime.Now.ToString("yyyy-MM-dd HH-mm-ss-fff")+".png");
     var png=new PngBitmapEncoder();png.Frames.Add(BitmapFrame.Create(image));
     using(var output=File.Create(file))png.Save(output);
     items.Insert(0,"F:"+file);File.WriteAllLines(listFile,items);info.Text="Saved to Home files";
    }catch{info.Text="Could not save image.";}
   }));
   actions.Children.Add(Btn("Copy text",delegate{if(text.Text.Length>0)copy(text.Text);}));
   area.Children.Add(text);
  };
  tools.Children.Add(Btn("Paste image",delegate{try{show(Clipboard.GetImage());}catch{info.Text="Cannot open clipboard image.";}}));
  tools.Children.Add(Btn("Open image",delegate{
   var dialog=new Microsoft.Win32.OpenFileDialog{Filter="Image files|*.png;*.jpg;*.jpeg;*.bmp"};
   choosing=true;
   try{
    if(dialog.ShowDialog(w)!=true)return;
    var b=new BitmapImage();b.BeginInit();b.CacheOption=BitmapCacheOption.OnLoad;b.UriSource=new Uri(dialog.FileName);b.EndInit();show(b);
   }catch{info.Text="Cannot open image.";}finally{choosing=false;}
  }));
  tools.Children.Add(Btn("History",async delegate{
   int token=++version;area.Children.Clear();scroll.ScrollToTop();info.Text="Loading Windows clipboard history…";
   try{
    if(!History.IsHistoryEnabled()){info.Text="Windows history is off. Win + V opens its controls.";return;}
    var list=await History.GetHistoryItemsAsync();
    if(token!=version||fly!=w)return;
    var search=Input("Find copied text");
    var matches=new System.Collections.Generic.List<Tuple<string,Button>>();
    area.Children.Add(Boxed(search,7));
    search.TextChanged+=delegate{
     foreach(var entry in matches)entry.Item2.Visibility=entry.Item1.IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)>=0?Visibility.Visible:Visibility.Collapsed;
    };
    search.KeyDown+=delegate(object sender,System.Windows.Input.KeyEventArgs e){
     var first=matches.FirstOrDefault(m=>m.Item2.Visibility==Visibility.Visible);
     if(first==null)return;
     if(e.Key==System.Windows.Input.Key.Enter){copy(first.Item1);e.Handled=true;}
     if(e.Key==System.Windows.Input.Key.Down){first.Item2.Focus();e.Handled=true;}
    };
    foreach(var item in list.Items.Take(25)){
     if(!item.Content.Contains(Formats.Text))continue;
     string value=await item.Content.GetTextAsync();if(token!=version||fly!=w)return;
     if(String.IsNullOrWhiteSpace(value))continue;
     string excerpt=value.Substring(0,Math.Min(90,value.Length)).Replace('\r',' ').Replace('\n',' ');
     var title=Txt(excerpt,14);title.Width=318;title.TextTrimming=TextTrimming.CharacterEllipsis;
     var b=Btn(title,()=>copy(value));b.ToolTip="Click to copy, right-click for Pocket";
     b.PreviewMouseRightButtonUp+=delegate(object sender,System.Windows.Input.MouseButtonEventArgs e){e.Handled=true;ShowPocket(value);};matches.Add(Tuple.Create(value,b));area.Children.Add(b);
     if(value.IndexOf(search.Text,StringComparison.CurrentCultureIgnoreCase)<0)b.Visibility=Visibility.Collapsed;
    }
    info.Text=matches.Count==0?"No text history available":"Filter text or press Enter to copy the first match.";search.Focus();
   }catch{if(token==version)info.Text="Windows history unavailable. Try Win + V.";}
  }));
  area.Children.Add(Btn("Take a snip",TakeSnip,true));
  area.Children.Add(Btn("Pinned text and QR",()=>ShowPocket("")));
  var help=Txt("Drag a region to preview it here. Esc cancels. Only Save to stash writes a copy to Leva.",14,muted);
  help.TextWrapping=TextWrapping.Wrap;help.Margin=new Thickness(8);area.Children.Add(help);
  if(pendingSnip!=null)show(pendingSnip);
 }
}
