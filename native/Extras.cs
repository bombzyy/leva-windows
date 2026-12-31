using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using System.Text;
using Path=System.IO.Path;
using Tiles=System.Windows.Controls.Primitives.UniformGrid;
partial class Leva {
 [DllImport(u,EntryPoint="SystemParametersInfoW",CharSet=CharSet.Unicode)]static extern bool ApplyPicture(uint action,int arg,string path,int flags);
 [DllImport(u,EntryPoint="SystemParametersInfoW",CharSet=CharSet.Unicode)]static extern bool ReadPicture(uint action,int arg,StringBuilder path,int flags);
 string previousPicture;
 void WallpaperPanel(StackPanel s,Window w){
  var pathsFile=Path.Combine(dataDir,"wallpapers.txt");
  var choices=File.Exists(pathsFile)?File.ReadAllLines(pathsFile).Take(50).ToList():new List<string>();
  var photo=new Image{Height=174,Stretch=Stretch.Uniform};
  string selected="";
  var note=Txt("Choose an image to preview.",13,muted);note.Margin=new Thickness(4,7,0,7);
  var controls=new Tiles{Columns=3};
  s.Children.Add(photo);s.Children.Add(note);s.Children.Add(controls);
  var list=new StackPanel();var scroll=new ScrollViewer{Height=148,Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(scroll);s.Children.Add(scroll);
  Func<string> current=delegate{
   var b=new StringBuilder(32768);return ReadPicture(0x73,b.Capacity,b,0)?b.ToString():"";
  };
  Action<string> preview=path=>{
   try{
    if(path==""||path.StartsWith(@"\\")||!File.Exists(path))throw new FileNotFoundException();
    var source=new BitmapImage();source.BeginInit();source.CacheOption=BitmapCacheOption.OnLoad;source.DecodePixelWidth=480;source.UriSource=new Uri(path);source.EndInit();source.Freeze();
    photo.Source=source;selected=path;note.Text=Path.GetFileName(path);
   }catch{note.Text="Image unavailable";selected="";photo.Source=null;}
  };
  Action draw=null;draw=delegate{
   list.Children.Clear();
   foreach(var f in choices){
    var label=Txt(Path.GetFileName(f),14);label.Width=245;
    list.Children.Add(Pair(Btn(label,()=>preview(f)),Btn("×",delegate{choices.Remove(f);StoreList("wallpapers.txt",choices);draw();})));
   }
  };
  controls.Children.Add(Btn("Browse",delegate{
   var dlg=new Microsoft.Win32.OpenFileDialog{Filter="Images|*.png;*.jpg;*.jpeg;*.bmp",Multiselect=true};
   choosing=true;
   try{
    if(dlg.ShowDialog(w)!=true)return;
    choices=dlg.FileNames.Where(f=>!f.StartsWith(@"\\")).Concat(choices).Distinct(StringComparer.OrdinalIgnoreCase).Take(50).ToList();
    StoreList("wallpapers.txt",choices);draw();preview(dlg.FileName);
   }finally{choosing=false;}
  }));
  controls.Children.Add(Btn("Apply",delegate{
   if(!File.Exists(selected)){note.Text="Choose a picture first.";return;}
   var old=current();
   if(ApplyPicture(0x14,0,selected,3)){previousPicture=old;note.Text="Applied to Windows";}else note.Text="Windows did not change the wallpaper.";
  },true));
  controls.Children.Add(Btn("Undo",delegate{
   if(!File.Exists(previousPicture)){note.Text="No previous static image available.";return;}
   if(ApplyPicture(0x14,0,previousPicture,3)){preview(previousPicture);previousPicture=null;}
  }));
  draw();string existing=current();if(existing.Length>0)preview(existing);
  s.Children.Add(Btn("Windows background settings",()=>Run("ms-settings:personalization-background")));
 }
 void DrivesPanel(StackPanel s,Window w){
  var list=new StackPanel();
  var sc=new ScrollViewer{Height=300,Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(sc);s.Children.Add(sc);
  var info=Txt("Select a drive to open it.",13,muted);info.TextWrapping=TextWrapping.Wrap;s.Children.Add(info);
  Action reload=null;reload=delegate{
   list.Children.Clear();
   foreach(var drive in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Removable||d.DriveType==DriveType.Fixed||d.DriveType==DriveType.CDRom))try{
    if(!drive.IsReady)continue;
    var group=new StackPanel{Width=206};group.Children.Add(Txt(drive.Name+"  "+drive.VolumeLabel,15));
    group.Children.Add(Txt(GB((ulong)drive.AvailableFreeSpace)+" free of "+GB((ulong)drive.TotalSize),13,muted));
    var item=Btn(group,()=>Run(drive.Name));
    if(drive.DriveType==DriveType.Fixed){list.Children.Add(item);continue;}
    Button eject=null;eject=Btn("Eject",delegate{
     if(!Object.Equals(eject.Content,"Confirm")){eject.Content="Confirm";info.Text="Close files first. Press Confirm to ask Windows to eject.";return;}
     try{
      dynamic shell=Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application"));
      dynamic device=shell.NameSpace(17).ParseName(drive.Name.TrimEnd('\\'));
      foreach(dynamic verb in device.Verbs()){
       string name=verb.Name;
       if(name.Replace("&","").Trim().Equals("Eject",StringComparison.OrdinalIgnoreCase)){
        verb.DoIt();info.Text="Wait for Windows to confirm removal.";eject.IsEnabled=false;return;
       }
      }
      info.Text="No eject command available. Use Windows tray.";
     }catch{info.Text="Could not eject. Check open files.";}
    });
    list.Children.Add(Pair(item,eject));
   }catch(IOException){}catch(UnauthorizedAccessException){}
  };
  s.Children.Add(Btn("Refresh",reload));reload();
 }
 void MorePanel(StackPanel s){
  var grid=new Tiles{Columns=2};s.Children.Add(grid);
  foreach(string name in new[]{"Tray","Notifications","Weather","Wallpaper","Clips","Pocket","GitHub","Feeds","Limits","Drives","Performance","Screen time","Planner","Stopwatch","Displays","Personalize"}){
   string page=name;grid.Children.Add(Btn(page,()=>OpenPanel(page,HomeX)));
  }
  s.Children.Add(Btn("Pick screen color",PickColor));
 }
 string sampled="";
 void PickColor(){CaptureRegion(true);}
 void ColorPage(StackPanel s){
  var sample=new Border{Background=Solid(sampled),Height=90,CornerRadius=new CornerRadius(18)};
  s.Children.Add(sample);s.Children.Add(Btn(sampled+"   ·   Copy",delegate{Clipboard.SetText(sampled);}));
  s.Children.Add(Btn("Pick again",PickColor));
 }
}
