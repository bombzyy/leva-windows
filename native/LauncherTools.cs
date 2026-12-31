using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;
using Path=System.IO.Path;

partial class Leva {
 readonly List<string> favorites=new List<string>();
 bool pinsChanged;
 string PinFile{get{return Path.Combine(dataDir,"favorites.txt");}}
 void ReadFavorites(){
  try{
   if(File.Exists(PinFile)){
    favorites.AddRange(File.ReadAllLines(PinFile).Where(x=>x.Length>0).Distinct().Take(48));
    pinsChanged=true;
   }
  }catch(IOException){Log("Could not read pinned apps");}
 }
 void WriteFavorites(){
  Directory.CreateDirectory(dataDir);
  File.WriteAllLines(PinFile,favorites);
  pinsChanged=true;
 }
 IEnumerable<Link> Pinned(){
  if(!pinsChanged){
   foreach(var t in tiles.Skip(1))yield return new Link{name=t.name,path=t.path,icon=t.icon};
   yield break;
  }
  foreach(var key in favorites){
   if(key.EndsWith("\\")&&Path.IsPathRooted(key)){
    string name=Path.GetFileName(key.TrimEnd('\\'));
    yield return new Link{name=String.IsNullOrEmpty(name)?key:name,path=key};continue;
   }
   var found=library.FirstOrDefault(a=>a.path==key);
   if(key.StartsWith("steam:")&&found==null)continue;
   if(found!=null){yield return found;continue;}
   var t=tiles.FirstOrDefault(a=>a.path==key);
   if(t!=null)yield return new Link{name=t.name,path=t.path,icon=t.icon};
   else if(Path.IsPathRooted(key)&&File.Exists(key))yield return new Link{name=Path.GetFileNameWithoutExtension(key),path=key};
  }
 }
 void StartEdit(){
  if(!pinsChanged){favorites.Clear();favorites.AddRange(tiles.Skip(1).Select(t=>t.path));}
 }
 bool listApps;
 readonly Dictionary<string,int> chosenApps=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
 int Rank(Link link,string query){
  int score;chosenApps.TryGetValue(link.path,out score);
  return (link.name.Equals(query,StringComparison.CurrentCultureIgnoreCase)?1000:link.name.StartsWith(query,StringComparison.CurrentCultureIgnoreCase)?100:0)+Math.Min(80,score);
 }
 void LaunchPinned(Link link){
  int n;chosenApps.TryGetValue(link.path,out n);chosenApps[link.path]=n+1;
  var app=tiles.FirstOrDefault(t=>t.path==link.path);
  if(app!=null&&app.windows.Count>0){
   var target=app.windows[0];FinishPanel();if(IsIconic(target))ShowWindow(target,9);SetForegroundWindow(target);
  }else Run(link.path);
 }
 Button LauncherButton(Link link,Action redraw,bool inTop,bool asList=false){
  Button b;
  if(asList){
   var row=new StackPanel{Orientation=Orientation.Horizontal,Width=500};row.Children.Add(new Image{Source=link.icon,Height=22,Width=22});
   var name=Txt(link.name,14);name.Width=440;name.Margin=new Thickness(10,0,0,0);row.Children.Add(name);
   b=Btn(row,()=>LaunchPinned(link));b.Padding=new Thickness(6);
  }else b=AppTile(link,()=>LaunchPinned(link));
  AutomationProperties.SetName(b,link.name);
  b.ToolTip=link.name+"   ·   Right-click to manage";
  var menu=new ContextMenu{Background=card,Foreground=System.Windows.Media.Brushes.White};
  Action<string,Action> entry=(title,action)=>{
   var item=new MenuItem{Header=title,Padding=new Thickness(10,6,10,6)};
   item.Click+=delegate{try{action();}catch(Exception e){Log(e.GetType().Name);}};
   menu.Items.Add(item);
  };
  menu.Opened+=delegate{choosing=true;};
  menu.Closed+=delegate{choosing=false;};
  bool pinned=pinsChanged?favorites.Contains(link.path):tiles.Skip(1).Any(t=>t.path==link.path);
  entry(pinned?"Unpin from Start":"Pin to Start",delegate{
   StartEdit();
   if(pinned)favorites.Remove(link.path);
   else {if(favorites.Count>=48){MessageBox.Show("Start holds 48 pinned apps.");return;}favorites.Insert(0,link.path);}
   WriteFavorites();redraw();
  });
  if(inTop)entry("Move to front",delegate{StartEdit();favorites.Remove(link.path);favorites.Insert(0,link.path);WriteFavorites();redraw();});
  if(Path.IsPathRooted(link.path)&&File.Exists(link.path))entry("Open file location",()=>Run(Path.GetDirectoryName(link.path)));
  if(link.path.EndsWith(".exe",StringComparison.OrdinalIgnoreCase)&&File.Exists(link.path)){
   entry("Run as administrator",delegate{
    try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(link.path){UseShellExecute=true,Verb="runas"});}
    catch(System.ComponentModel.Win32Exception ex){if(ex.NativeErrorCode!=1223)MessageBox.Show("Windows could not start this app.");}
   });
  }
  entry("Installed apps",()=>Run("ms-settings:appsfeatures"));
  b.ContextMenu=menu;
  if(!inTop)return b;
  Point origin=new Point();bool pressed=false;
  b.PreviewMouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){origin=e.GetPosition(b);pressed=true;};
  b.PreviewMouseLeftButtonUp+=delegate{pressed=false;};
  b.MouseMove+=delegate(object sender,MouseEventArgs e){
   if(!pressed||e.LeftButton!=MouseButtonState.Pressed||(e.GetPosition(b)-origin).Length<9)return;
   pressed=false;choosing=true;
   try{DragDrop.DoDragDrop(b,new DataObject("Leva.Pin",link.path),DragDropEffects.Move);}finally{choosing=false;}
  };
  b.AllowDrop=true;
  b.DragOver+=delegate(object o,DragEventArgs e){e.Effects=e.Data.GetDataPresent("Leva.Pin")?DragDropEffects.Move:DragDropEffects.None;e.Handled=true;};
  b.Drop+=delegate(object o,DragEventArgs e){
   string source=e.Data.GetData("Leva.Pin") as string;
   if(source==null||source==link.path)return;
   StartEdit();int index=favorites.IndexOf(link.path);
   if(index<0||!favorites.Remove(source))return;
   favorites.Insert(index,source);WriteFavorites();redraw();e.Handled=true;
  };
  return b;
 }
 sealed class PickerOwner:System.Windows.Forms.IWin32Window{
  public IntPtr Handle{get;set;}
 }
 void PinFolder(Window owner,Action redraw){
  choosing=true;
  try{
   using(var picker=new System.Windows.Forms.FolderBrowserDialog{Description="Pin a folder to Leva Start",ShowNewFolderButton=false}){
    var parent=new PickerOwner{Handle=new System.Windows.Interop.WindowInteropHelper(owner).Handle};
    if(picker.ShowDialog(parent)!=System.Windows.Forms.DialogResult.OK)return;
    string key=picker.SelectedPath.TrimEnd('\\')+"\\";
    StartEdit();
    if(favorites.Count>=48&&!favorites.Contains(key,StringComparer.OrdinalIgnoreCase)){MessageBox.Show("Start holds 48 pins.");return;}
    favorites.RemoveAll(f=>String.Equals(f,key,StringComparison.OrdinalIgnoreCase));
    favorites.Insert(0,key);WriteFavorites();redraw();
   }
  }catch(Exception ex){Log(ex.GetType().Name);MessageBox.Show("Could not save this folder to Start.");}
  finally{choosing=false;}
 }
 static bool CloseSpelling(string name,string query){
  if(query.Length<4||query.Length>40)return false;
  foreach(string word in name.ToUpperInvariant().Split(' ','-','_')){
   string a=word,b=query.ToUpperInvariant();
   if(Math.Abs(a.Length-b.Length)>1)continue;
   if(a.Length<b.Length){string t=a;a=b;b=t;}
   int i=0;while(i<b.Length&&a[i]==b[i])i++;
   if(i==b.Length||a.Substring(i+1)==b.Substring(a.Length==b.Length?i+1:i))return true;
   if(a.Length==b.Length&&i+1<b.Length&&a[i]==b[i+1]&&a[i+1]==b[i]&&a.Substring(i+2)==b.Substring(i+2))return true;
  }
  return false;
 }
 void SearchTools(StackPanel host,string q,ref Action first){
  if(q.Length<1||q.Length>180)return;
  var actions=new Dictionary<string,Action>(StringComparer.OrdinalIgnoreCase){
   {"Wi-Fi",()=>OpenPanel("Controls",SystemX)},{"Bluetooth",()=>OpenPanel("Controls",SystemX)},
   {"Sound",()=>OpenPanel("Controls",SystemX)},{"Power",()=>OpenPanel("Controls",SystemX)},
   {"Memory usage",()=>OpenPanel("Memory",OffsetX+100)},{"CPU usage",()=>OpenPanel("Processor",OffsetX+223)},
   {"More",()=>OpenPanel("More",HomeX)},{"Color picker",PickColor},{"Wallpaper",()=>OpenPanel("Wallpaper",HomeX)},
   {"Drives",()=>OpenPanel("Drives",HomeX)},{"GitHub",()=>OpenPanel("GitHub",HomeX)},{"Feeds",()=>OpenPanel("Feeds",HomeX)},{"Limits",()=>OpenPanel("Limits",HomeX)},
   {"Pocket",()=>ShowPocket("")},{"QR code",()=>ShowPocket("")},{"Weather",()=>OpenPanel("Weather",HomeX)},{"Tray",()=>OpenPanel("Tray",SystemX)},{"Notifications",()=>OpenPanel("Notifications",HomeX)},{"Take a snip",TakeSnip},{"Screen time",()=>OpenPanel("Screen time",HomeX)},{"Stopwatch",()=>OpenPanel("Stopwatch",HomeX)},{"Windows tray",TrayAccess},{"Displays",()=>OpenPanel("Displays",SystemX)},{"Planner",delegate{cursorDay=DateTime.Today;OpenPanel("Planner",HomeX);}},{"Personalize",()=>OpenPanel("Personalize",HomeX)},{"Clips",()=>OpenPanel("Clips",HomeX)},{"Windows",()=>ShowWindows(HomeX)},{"Performance",()=>OpenPanel("Performance",HomeX)},
   {"Device Manager",()=>Run("devmgmt.msc")},{"Disk Management",()=>Run("diskmgmt.msc")},
   {"Control Panel",()=>Run("control.exe")},{"System Information",()=>Run("msinfo32.exe")},
   {"Task Manager",()=>Run(Path.Combine(Environment.SystemDirectory,"taskmgr.exe"))},
   {"Display settings",()=>Run("ms-settings:display")},{"Downloads",()=>Run("shell:Downloads")},
   {"Devices",()=>Run("ms-settings:devices")},{"Home",()=>OpenPanel("Home",HomeX)}
  };
  var command=System.Text.RegularExpressions.Regex.Match(q,@"^(gh|yt|web)\s+(.+)$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
  if(command.Success){
   var mode=command.Groups[1].Value.ToLowerInvariant();string what=command.Groups[2].Value;
   var address=mode=="gh"?"https://github.com/search?q=":mode=="yt"?"https://www.youtube.com/results?search_query=":"https://www.bing.com/search?q=";
   first=()=>Run(address+Uri.EscapeDataString(what));
   host.Children.Add(Btn("Search "+(mode=="gh"?"GitHub":mode=="yt"?"YouTube":"the web")+"   ·   "+what,first,true));return;
  }
  var dateExpression=System.Text.RegularExpressions.Regex.Match(q,@"^today\s*([+-])\s*(\d{1,5})$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
  if(dateExpression.Success){
   var days=int.Parse(dateExpression.Groups[2].Value)*(dateExpression.Groups[1].Value=="+"?1:-1);
   var answer=DateTime.Today.AddDays(days).ToString("dddd, d MMMM yyyy");
   first=delegate{Clipboard.SetText(answer);Fold();};host.Children.Add(Btn(answer+"    ·   Copy",first,true));return;
  }
  if(q.StartsWith("timer ",StringComparison.OrdinalIgnoreCase)){
   int n;if(int.TryParse(q.Substring(6),out n)&&n>0&&n<=180){
    first=delegate{until=DateTime.Now.AddMinutes(n);countdown.Start();OpenPanel("Home",HomeX);};
    host.Children.Add(Btn("Start a "+n+" minute timer",first,true));return;
   }
  }
  if(System.Text.RegularExpressions.Regex.IsMatch(q,@"^[0-9 .()+*/%\-]+$")&&q.IndexOfAny("+-*/%".ToCharArray())>=0){
   try{
    var answer=Convert.ToString(new System.Data.DataTable().Compute(q,null));
    if(!String.IsNullOrEmpty(answer)){
     first=delegate{Clipboard.SetText(answer);Fold();};
     host.Children.Add(Btn(q+"  =  "+answer+"     ·   Copy",first,true));return;
    }
   }catch{}
  }
  if(q.Length>=2)foreach(var pair in actions.Where(k=>k.Key.IndexOf(q,StringComparison.OrdinalIgnoreCase)>=0).OrderByDescending(k=>k.Key.Equals(q,StringComparison.OrdinalIgnoreCase)).Take(3)){
   string name=pair.Key;Action run=pair.Value;
   if(name=="Wi-Fi"||name=="Bluetooth"||name=="Sound"||name=="Power"){
    run=delegate{
     OpenPanel("Controls",SystemX);
     var p=controlPage;
     if(p!=null)Dispatcher.InvokeAsync(delegate{
      if(p==controlPage&&p.window==fly){var cards=(System.Windows.Controls.Primitives.UniformGrid)p.main.Children[0];
       int n=Array.IndexOf(new[]{"Wi-Fi","Bluetooth","Sound","Power"},name);
       Detail((Button)cards.Children[n],name);}
     },System.Windows.Threading.DispatcherPriority.Loaded);
    };
   }
   if(first==null)first=run;host.Children.Add(Btn("Open   ·   "+name,run));
  }
 }
}
