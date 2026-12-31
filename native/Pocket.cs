using System;
using System.Linq;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Automation;
using System.Text;
using System.Web.Script.Serialization;
using QRCoder;
using Path=System.IO.Path;
using Tiles=System.Windows.Controls.Primitives.UniformGrid;
partial class Leva{
 static void LoadQrAssembly(){
  AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs args){
   if(new AssemblyName(args.Name).Name!="QRCoder")return null;
   using(var resource=typeof(Leva).Assembly.GetManifestResourceStream("QRCoder.dll"))
   using(var output=new MemoryStream()){
    resource.CopyTo(output);return Assembly.Load(output.ToArray());
   }
  };
 }
 static byte[] MakeQr(string value){
  using(var maker=new QRCodeGenerator())
  using(var data=maker.CreateQrCode(value,QRCodeGenerator.ECCLevel.M))
  using(var qr=new PngByteQRCode(data))return qr.GetGraphic(8);
 }
 string scratchText="";
 void ShowPocket(string text){scratchText=text;OpenPanel("Pocket",HomeX);}
 void PocketPanel(StackPanel s,Window w){
  var saved=new List<string>();
  string path=Path.Combine(dataDir,"pocket.bin");
  var input=Input("Text or link");AutomationProperties.SetName(input,"Text or link");
  input.TextWrapping=TextWrapping.Wrap;input.AcceptsReturn=true;input.Height=68;input.VerticalScrollBarVisibility=ScrollBarVisibility.Auto;input.MaxLength=8192;
  input.Text=scratchText;scratchText="";s.Children.Add(Boxed(input,6));
  var info=Txt("Type a link or text. QR generation stays on this PC.",13,muted);
  info.TextWrapping=TextWrapping.Wrap;info.Margin=new Thickness(5);s.Children.Add(info);
  var buttons=new Tiles{Columns=3};s.Children.Add(buttons);
  var list=new StackPanel();var scroll=new ScrollViewer{Content=list,Height=Math.Min(300,Usable-315),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(scroll);s.Children.Add(scroll);
  bool available=true;
  try{if(File.Exists(path))saved=new JavaScriptSerializer().Deserialize<List<string>>(Encoding.UTF8.GetString(ProtectNotices(File.ReadAllBytes(path),false)));}
  catch{available=false;info.Text="Existing pins could not be decrypted.";}
  Action draw=null;
  Action persist=delegate{
   try{Directory.CreateDirectory(dataDir);var data=Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(saved));File.WriteAllBytes(path,ProtectNotices(data,true));info.Text="Saved locally with Windows encryption.";}
   catch{info.Text="Pins could not be saved.";}draw();
  };
  draw=delegate{
   list.Children.Clear();scroll.ScrollToTop();
   if(saved.Count==0)list.Children.Add(Boxed(Txt("No pinned text yet",14,muted)));
   foreach(var value in saved){
    var t=Txt(value.Replace('\n',' ').Replace('\r',' '),14);t.Width=240;
    var read=Btn(t,delegate{input.Text=value;input.Focus();});
    list.Children.Add(Pair(read,Btn("×",delegate{saved.Remove(value);persist();})));
   }
  };
  buttons.Children.Add(Btn("Make QR",delegate{
   if(String.IsNullOrWhiteSpace(input.Text)||Encoding.UTF8.GetByteCount(input.Text)>1800){info.Text="Enter between 1 and 1800 bytes.";return;}
   try{
    var bitmap=new BitmapImage();
    using(var data=new MemoryStream(MakeQr(input.Text))){
     bitmap.BeginInit();bitmap.CacheOption=BitmapCacheOption.OnLoad;bitmap.StreamSource=data;bitmap.EndInit();bitmap.Freeze();
    }
    var image=new Image{Source=bitmap,Height=218,Width=218,Stretch=Stretch.Uniform};
    RenderOptions.SetBitmapScalingMode(image,BitmapScalingMode.NearestNeighbor);
    list.Children.Clear();list.Children.Add(image);scroll.ScrollToTop();
    list.Children.Add(Btn("Copy QR",delegate{Clipboard.SetImage(bitmap);info.Text="QR copied";}));
    info.Text="Scan with your phone.";
   }catch{info.Text="Could not create QR. Try shorter text.";}
  },true));
  buttons.Children.Add(Btn("Pin text",delegate{
   if(!available||String.IsNullOrWhiteSpace(input.Text))return;
   if(saved.Count>=50&&!saved.Contains(input.Text)){info.Text="Unpin an item before adding another.";return;}
   saved.Remove(input.Text);saved.Insert(0,input.Text);persist();
  }));
  buttons.Children.Add(Btn("Copy",delegate{if(input.Text.Length>0){Clipboard.SetText(input.Text);info.Text="Text copied";}}));
  s.Children.Add(Btn("Pinned text",draw));draw();
  input.TextChanged+=delegate{draw();};
 }
}
