using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Automation;
using Path=System.IO.Path;
partial class Leva {
 readonly string[] quickNames={"Quiet","Focus","Themes","Screenshot","Notices","Night light","Cast","Access","Clips","Performance","Windows","Home","Displays","Color picker","Drives","Project","Mic mute"};
 readonly List<string> initialPins=new List<string>();
 List<string> quickOrder,dockOrder;
 bool clockSeconds;int lastClockSecond=-1;
 int paceIndex=1;
 readonly string[] speedsText={"Relaxed","Fluid","Quick","Calm"};
 readonly double[] rates={.78,1,1.32,1};
 readonly string[] tones={"Rose","Lagoon","Iris","Amber"};
 readonly string[] colors={"#FF6D90","#56DECA","#BAA4FF","#FFBE68"};
 Brush selectedCard=Solid("#4D262F"),hoverCard=Solid("#60333F");
 void Accent(int i){
  Pink=Solid(colors[i]);var c=((SolidColorBrush)Pink).Color;
  Pale=new SolidColorBrush(Color.FromRgb((byte)(127+c.R/2),(byte)(127+c.G/2),(byte)(127+c.B/2)));
  Glow=new RadialGradientBrush(Color.FromArgb(110,c.R,c.G,c.B),Colors.Transparent);
  selectedCard=new SolidColorBrush(Color.FromArgb(50,c.R,c.G,c.B));hoverCard=new SolidColorBrush(Color.FromArgb(80,c.R,c.G,c.B));dirty=true;
 }
 void StoreList(string file,IEnumerable<string> values){
  try{Directory.CreateDirectory(dataDir);File.WriteAllLines(Path.Combine(dataDir,file),values);}
  catch(Exception ex){Log("Layout "+ex.GetType().Name);MessageBox.Show("Could not save this layout.");}
 }
 void LayoutSettings(){
  quickOrder=quickNames.ToList();
  try{
   string file=Path.Combine(dataDir,"seconds.txt");clockSeconds=File.Exists(file)&&File.ReadAllText(file).Trim()=="yes";
   file=Path.Combine(dataDir,"motion.txt");
   if(File.Exists(file)){int n=Array.IndexOf(speedsText,File.ReadAllText(file).Trim());if(n>=0)paceIndex=n;}
   file=Path.Combine(dataDir,"quick.txt");
   if(File.Exists(file))quickOrder=File.ReadAllLines(file).Where(quickNames.Contains).Concat(quickNames).Distinct().ToList();
   file=Path.Combine(dataDir,"dock.txt");
   if(File.Exists(file))dockOrder=File.ReadAllLines(file).Where(f=>Path.IsPathRooted(f)&&!f.StartsWith(@"\\")&&f.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)).Distinct(StringComparer.OrdinalIgnoreCase).Take(12).ToList();
   file=Path.Combine(dataDir,"accent.txt");
   if(File.Exists(file)){int i=Array.IndexOf(tones,File.ReadAllText(file).Trim());if(i>=0)Accent(i);}
  }catch(Exception ex){Log("Read layout "+ex.GetType().Name);}
 }
 void OrderQuick(UniformGrid grid){
  var buttons=grid.Children.OfType<Button>().ToDictionary(b=>(string)b.Tag);
  grid.Children.Clear();
  foreach(var name in (quickOrder??quickNames.ToList()).Take(8))grid.Children.Add(buttons[name]);
 }
 void EditLayout(StackPanel s,Window owner){
  var palette=new UniformGrid{Columns=4};
  for(int i=0;i<tones.Length;i++){
   int index=i;var swatch=Btn(tones[i],delegate{Accent(index);StoreList("accent.txt",new[]{tones[index]});Fold();});
   swatch.Foreground=Solid(colors[i]);palette.Children.Add(swatch);
  }
  s.Children.Add(palette);
  Button pace=null;
  pace=Btn("Motion   ·   "+speedsText[paceIndex],delegate{
   paceIndex=(paceIndex+1)%speedsText.Length;StoreList("motion.txt",new[]{speedsText[paceIndex]});pace.Content="Motion   ·   "+speedsText[paceIndex];
  });
  Button seconds=null;
  seconds=Btn(clockSeconds?"Seconds on":"Seconds off",delegate{
   clockSeconds=!clockSeconds;StoreList("seconds.txt",new[]{clockSeconds?"yes":"no"});
   seconds.Content=clockSeconds?"Seconds on":"Seconds off";dirty=true;
  });
  var options=new UniformGrid{Columns=2};options.Children.Add(pace);options.Children.Add(seconds);s.Children.Add(options);
  Section(s,"Dock   ·   pinned apps first");
  var dock=new StackPanel();var quick=new StackPanel();
  var sc=new ScrollViewer{Content=dock,Height=150,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(sc);s.Children.Add(sc);
  var pins=dockOrder==null?new List<string>(initialPins):new List<string>(dockOrder);
  Action save=delegate{dockOrder=pins;StoreList("dock.txt",pins);RefreshApps();dirty=true;};
  Action draw=null;
  Action<StackPanel,List<string>,string,bool> row=(host,order,key,isDock)=>{
   string name=isDock?Path.GetFileNameWithoutExtension(key):key;
   var right=new StackPanel{Orientation=Orientation.Horizontal};
   Action<int> move=by=>{
    int i=order.IndexOf(key);if(i<0||i+by<0||i+by>=order.Count)return;
    order.RemoveAt(i);order.Insert(i+by,key);
    if(isDock)save();else StoreList("quick.txt",quickOrder);
    draw();
   };
   foreach(int d in new[]{-1,1}){
    int step=d;var b=Btn(step<0?"↑":"↓",()=>move(step));b.Padding=new Thickness(10,5,10,5);
    AutomationProperties.SetName(b,"Move "+name+(step<0?" up":" down"));right.Children.Add(b);
   }
   if(isDock){
    var remove=Btn("×",delegate{pins.Remove(key);save();draw();});remove.Padding=new Thickness(10,5,10,5);AutomationProperties.SetName(remove,"Unpin "+name);right.Children.Add(remove);
   }
   var title=Txt(name,14,!isDock&&order.IndexOf(key)>=8?muted:Brushes.White);title.Margin=new Thickness(8,0,0,0);
   var line=Pair(title,right);line.Background=Brushes.Transparent;line.AllowDrop=true;
   string format=isDock?"Leva.Dock":"Leva.Quick";
   title.MouseMove+=delegate(object sender,System.Windows.Input.MouseEventArgs e){
    if(e.LeftButton!=System.Windows.Input.MouseButtonState.Pressed||choosing)return;
    choosing=true;try{DragDrop.DoDragDrop(title,new DataObject(format,key),DragDropEffects.Move);}finally{choosing=false;}
   };
   line.Drop+=delegate(object sender,DragEventArgs e){
    string value=e.Data.GetData(format) as string;int index=order.IndexOf(key);
    if(value==null||index<0||!order.Remove(value))return;
    order.Insert(index,value);if(isDock)save();else StoreList("quick.txt",quickOrder);draw();e.Handled=true;
   };
   host.Children.Add(line);
  };
  draw=delegate{dock.Children.Clear();quick.Children.Clear();foreach(var path in pins)row(dock,pins,path,true);foreach(var name in quickOrder)row(quick,quickOrder,name,false);};
  var commands=new UniformGrid{Columns=2};
  commands.Children.Add(Btn("Pin application",delegate{
   var picker=new Microsoft.Win32.OpenFileDialog{Filter="Application|*.exe"};
   if(pins.Count>=12){MessageBox.Show("Up to 12 pins. Visible slots depend on display width.");return;}
   choosing=true;
   try{if(picker.ShowDialog(owner)==true&&!pins.Contains(picker.FileName,StringComparer.OrdinalIgnoreCase)){
    pins.Insert(0,picker.FileName);save();draw();
   }}finally{choosing=false;}
  }));
  commands.Children.Add(Btn("Reset dock",delegate{
   var path=Path.Combine(dataDir,"dock.txt");if(File.Exists(path))File.Delete(path);
   dockOrder=null;RefreshApps();dirty=true;Fold();
  }));
  s.Children.Add(commands);
  Section(s,"Quick controls   ·   first eight shown");
  var list=new ScrollViewer{Content=quick,Height=194,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(list);s.Children.Add(list);draw();
 }
}
