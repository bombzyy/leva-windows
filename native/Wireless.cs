using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Windows.Devices.Radios;
using Windows.Devices.Enumeration;
using Windows.Devices.Bluetooth;
using Windows.Devices.WiFi;
using Windows.Networking.Connectivity;
using Windows.Security.Credentials;
using Radio=Windows.Devices.Radios.Radio;

partial class Leva {
 // A page lives only for this Controls window. Late scan results can never populate a new page.
 sealed class Page {
  public Window window;
  public Grid host;
  public StackPanel main,body;
  public Border layer;
  public ScrollViewer scroller;
  public TextBlock status;
  public Button refresh;
  public DeviceWatcher classic,ble;
  public int generation;
  public bool busy;
  public TextBlock wifiDetail,btDetail,soundDetail;
  public bool inspecting;
  public bool valid(int id){return generation==id&&layer!=null;}
  public void Stop(){
   generation++;
   foreach(var watcher in new[]{classic,ble})if(watcher!=null)try{
    if(watcher.Status==DeviceWatcherStatus.Started||watcher.Status==DeviceWatcherStatus.EnumerationCompleted)watcher.Stop();
   }catch{}
   classic=ble=null;
   inspecting=false;
  }
 }
 Page controlPage;
 async void UpdateBadges(Page p){
  try{
   var radios=await Radio.GetRadiosAsync().AsTask();
   if(controlPage!=p)return;
   if(p.soundDetail!=null){
    var output=AudioRoutes.Ports(false).FirstOrDefault(o=>o.id==AudioRoutes.Current(1));
    p.soundDetail.Text=output==null?"No output":output.name;p.soundDetail.ToolTip=p.soundDetail.Text;
   }
   var bt=radios.FirstOrDefault(r=>r.Kind==RadioKind.Bluetooth);
   var wifi=radios.FirstOrDefault(r=>r.Kind==RadioKind.WiFi);
   if(p.btDetail!=null)p.btDetail.Text=bt==null?"Unavailable":bt.State.ToString();
   if(p.wifiDetail!=null){
    var profile=NetworkInformation.GetInternetConnectionProfile();
    string ssid=profile!=null&&profile.IsWlanConnectionProfile?profile.WlanConnectionProfileDetails.GetConnectedSsid():null;
    p.wifiDetail.Text=wifi!=null&&wifi.State==RadioState.Off?"Off":!String.IsNullOrEmpty(ssid)?ssid:"Networks";
   }
  }catch{}
 }
 void SetupControls(StackPanel s,Window w){
  var page=new Page{window=w,host=new Grid(),main=new StackPanel()};controlPage=page;
  s.Children.Add(page.host);page.host.Children.Add(page.main);
  w.Closed+=delegate{page.Stop();page.layer=null;if(controlPage==page)controlPage=null;};
  w.PreviewKeyDown+=delegate(object o,KeyEventArgs e){
   if(e.Key==Key.Escape&&page.layer!=null&&!page.busy){e.Handled=true;Back(page);}
  };
  Controls(page.main,w);if(!testing)UpdateBadges(page);
 }
 void Transition(Page page,Border layer,Button from,bool reverse){
  double width=page.host.ActualWidth,height=page.host.ActualHeight;
  var pos=from.TranslatePoint(new Point(0,0),page.host);
  var source=new Rect(pos.X,pos.Y,from.ActualWidth,from.ActualHeight);
  var full=new Rect(0,0,width,height);
  var mask=new RectangleGeometry(full,20,20);
  layer.Clip=mask;
  var span=TimeSpan.FromMilliseconds(!SystemParameters.ClientAreaAnimation?1:reverse?185:300);
  var ease=new CubicEase{EasingMode=EasingMode.EaseInOut};
  var grow=new RectAnimation(reverse?full:source,reverse?source:full,span){EasingFunction=ease};
  var slide=new TranslateTransform();layer.Child.RenderTransform=slide;
  slide.BeginAnimation(TranslateTransform.YProperty,new DoubleAnimation(reverse?0:20,reverse?12:0,span){EasingFunction=ease});
  if(reverse)grow.Completed+=delegate{
   page.host.Children.Remove(layer);
   if(page.layer==layer){page.layer=null;page.main.IsEnabled=true;from.Focus();}
  };
  mask.BeginAnimation(RectangleGeometry.RectProperty,grow);
  layer.BeginAnimation(OpacityProperty,new DoubleAnimation(reverse?1:.4,reverse?0:1,span));
 }
 void Back(Page p){
  if(p.busy||p.layer==null||!p.layer.IsHitTestVisible)return;
  p.Stop();UpdateBadges(p);p.layer.IsHitTestVisible=false;
  Transition(p,p.layer,(Button)p.layer.Tag,true);
 }
 void Detail(Button from,string kind){
  var p=controlPage;if(p==null||p.layer!=null||fly!=p.window)return;
  p.main.IsEnabled=false;
  var grid=new Grid();
  grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  grid.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  grid.RowDefinitions.Add(new RowDefinition());
  var back=Btn("‹  Back",()=>Back(p));
  var title=Txt(kind,20);title.HorizontalAlignment=HorizontalAlignment.Center;
  p.refresh=Btn("Refresh",()=>Reload(p,kind));
  var header=new Grid();
  header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(92)});
  header.ColumnDefinitions.Add(new ColumnDefinition());
  header.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(92)});
  Grid.SetColumn(title,1);Grid.SetColumn(p.refresh,2);
  AutomationProperties.SetName(title,kind+" detail heading");
  title.IsHitTestVisible=false;title.Margin=new Thickness(4,0,4,0);
  header.Children.Add(back);header.Children.Add(title);header.Children.Add(p.refresh);grid.Children.Add(header);
  p.status=Txt("",13,Pale);p.status.Margin=new Thickness(6,11,6,10);p.status.TextWrapping=TextWrapping.Wrap;
  Grid.SetRow(p.status,1);grid.Children.Add(p.status);
  p.body=new StackPanel();
  p.scroller=new ScrollViewer{Content=p.body,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
  new WheelMotion(p.scroller);Grid.SetRow(p.scroller,2);grid.Children.Add(p.scroller);
  p.layer=new Border{Tag=from,Background=Solid("#161419"),CornerRadius=new CornerRadius(19),Child=grid,Padding=new Thickness(5),Height=p.host.ActualHeight,VerticalAlignment=VerticalAlignment.Top};
  p.host.Children.Add(p.layer);Transition(p,p.layer,from,false);back.Focus();Reload(p,kind);
 }
 async void Reload(Page p,string kind){
  if(p.busy||p.layer==null)return;
  p.Stop();int id=p.generation;p.body.Children.Clear();p.scroller.ScrollToTop();
  p.status.Text="Checking devices…";p.refresh.IsEnabled=false;
  try{
   if(kind=="Power"){PowerPage(p);return;}
   if(kind=="Sound"){SoundPage(p);return;}
   bool wifi=kind=="Wi-Fi";
   var radios=await Radio.GetRadiosAsync().AsTask();
   if(!p.valid(id))return;
   var r=radios.FirstOrDefault(v=>v.Kind==(wifi?RadioKind.WiFi:RadioKind.Bluetooth));
   bool on=r==null||r.State==RadioState.On;
   if(r!=null){
    var state=Txt(kind+"   ·   "+r.State,16);
    var change=Btn(on?"Turn off":"Turn on",()=>RadioChange(p,r,kind,on),!on);
    change.IsEnabled=r.State!=RadioState.Disabled;
    p.body.Children.Add(Boxed(Pair(state,change),9));
   }
   if(wifi){if(on)await Networks(p,id);else p.status.Text="Wi-Fi is off. Turn it on to scan.";}
   else await BluetoothPage(p,id,on);
  }catch(UnauthorizedAccessException){if(p.valid(id))p.status.Text="Access denied. Check Windows location and radio permissions.";}
  catch(Exception ex){if(p.valid(id))p.status.Text="Could not read "+kind+". Try Refresh.";Log("Page "+kind+" "+ex.GetType().Name+" "+ex.StackTrace);}
  finally{if(p.valid(id))p.refresh.IsEnabled=true;}
 }
 void Confirm(Page p,string message,string action,Action proceed){
  var line=new StackPanel();var note=Txt(message,14);note.TextWrapping=TextWrapping.Wrap;line.Children.Add(note);
  var banner=Boxed(line);var buttons=new System.Windows.Controls.Primitives.UniformGrid{Columns=2};
  buttons.Children.Add(Btn("Cancel",()=>p.body.Children.Remove(banner)));
  buttons.Children.Add(Btn(action,delegate{p.body.Children.Remove(banner);proceed();},true));
  line.Children.Add(buttons);p.body.Children.Insert(0,banner);p.scroller.ScrollToTop();
 }
 async void Operate(Page p,string kind,string message,Func<Task<string>> work){
  if(p.busy||p.layer==null||p!=controlPage)return;
  int id=p.generation;
  p.busy=true;choosing=true;p.layer.IsEnabled=false;p.status.Text=message;
  string outcome=null;
  try{outcome=await work();}
  catch(UnauthorizedAccessException){outcome="Windows denied access to this device.";}
  catch(Exception e){outcome="Operation failed. Refresh and try again.";Log(kind+" "+e.GetType().Name);}
  finally{p.busy=false;choosing=false;if(p.layer!=null)p.layer.IsEnabled=true;}
  if(!p.valid(id))return;
  if(outcome==null){if(kind=="Wi-Fi")cache=null;Reload(p,kind);}else p.status.Text=outcome;
 }
 void RadioChange(Page p,Radio r,string kind,bool on){
  Action run=()=>Operate(p,kind,"Changing "+kind+"…",async delegate{
   var access=await Radio.RequestAccessAsync().AsTask();
   if(access!=RadioAccessStatus.Allowed)return "Windows radio control: "+access;
   var result=await r.SetStateAsync(on?RadioState.Off:RadioState.On).AsTask();
   if(result!=RadioAccessStatus.Allowed)return "Radio change denied: "+result;
   await Task.Delay(950);return null;
  });
  if(on){p.inspecting=true;Confirm(p,"Turn off "+kind+" and disconnect its devices?","Turn off",run);}else run();
 }
 Button Row(string code,string title,string detail,string action,Action click,bool selected=false){
  var lines=new StackPanel{Width=194,VerticalAlignment=VerticalAlignment.Center};
  lines.Children.Add(Txt(title,14));var sub=Txt(detail,12,muted);sub.Margin=new Thickness(0,4,0,0);lines.Children.Add(sub);
  var row=new StackPanel{Orientation=Orientation.Horizontal};
  var icon=Symbol(code,18,Pale);icon.Margin=new Thickness(0,0,12,0);
  row.Children.Add(icon);row.Children.Add(lines);
  var label=Txt(action,13,selected?Pink:Pale);label.Width=93;label.TextAlignment=TextAlignment.Right;row.Children.Add(label);
  var b=Btn(row,click);AutomationProperties.SetName(b,title+" · "+action);return b;
 }
 class NetworkSet{
  public WiFiAdapter adapter;
  public WiFiAvailableNetwork[] entries;
  public string connected;
 }
 List<NetworkSet> cache;
 DateTime scannedAt;
 Task<List<NetworkSet>> scanning;
 async Task<List<NetworkSet>> Scan(){
  var adapters=await WiFiAdapter.FindAllAdaptersAsync().AsTask();
  var sets=new List<NetworkSet>();
  foreach(var a in adapters){
   await a.ScanAsync().AsTask();
   var profile=await a.NetworkAdapter.GetConnectedProfileAsync().AsTask();
   var ssid=profile!=null&&profile.IsWlanConnectionProfile?profile.WlanConnectionProfileDetails.GetConnectedSsid():null;
   var found=a.NetworkReport.AvailableNetworks.Where(n=>!String.IsNullOrEmpty(n.Ssid))
    .OrderByDescending(n=>n.NetworkRssiInDecibelMilliwatts).GroupBy(n=>new{n.Ssid,n.SecuritySettings.NetworkAuthenticationType})
    .Select(group=>group.First()).OrderByDescending(n=>n.Ssid==ssid).ToArray();
   sets.Add(new NetworkSet{adapter=a,connected=ssid,entries=found});
  }
  cache=sets;scannedAt=DateTime.UtcNow;
  return sets;
 }
 async Task Networks(Page p,int id){
  int prefix=p.body.Children.Count;
  bool cached=cache!=null&&(DateTime.UtcNow-scannedAt).TotalSeconds<90;
  if(cached)ListNetworks(p,cache);
  p.status.Text=cached?"Last scan shown   ·   Refreshing…":"Looking for nearby networks…";
  if(scanning==null||scanning.IsCompleted)scanning=Scan();
  var task=scanning;
  if(await Task.WhenAny(task,Task.Delay(12000))!=task){
   if(p.valid(id))p.status.Text=cached?"Last scan shown   ·   Windows is still scanning.":"Still scanning. Try Refresh in a few seconds.";
   if(!p.valid(id))return;
   p.refresh.IsEnabled=true;
  }
  var sets=await task;
  if(!p.valid(id))return;
  if(p.inspecting||p.busy){p.status.Text="Scan complete. Refresh to update after editing.";return;}
  if(p.body.Children.Count>prefix)p.body.Children.RemoveRange(prefix,p.body.Children.Count-prefix);
  ListNetworks(p,sets);
  int count=sets.Sum(set=>set.entries.Length);
  p.status.Text=sets.Count==0?"No Wi-Fi adapter detected.":count==0?"No visible networks. Try Refresh.":count+" visible networks   ·   "+DateTime.Now.ToString("HH:mm:ss");
 }
 void ListNetworks(Page p,List<NetworkSet> sets){
  foreach(var set in sets){
   var a=set.adapter;var connected=set.connected;var networks=set.entries;
   Section(p.body,sets.Count>1?"Adapter "+(sets.IndexOf(set)+1):"Available networks");
   foreach(var n in networks){
    var network=n;bool current=n.Ssid==connected;
    string auth=n.SecuritySettings.NetworkAuthenticationType.ToString();
    string band=n.ChannelCenterFrequencyInKilohertz>=5925000?"6 GHz":n.ChannelCenterFrequencyInKilohertz>=4900000?"5 GHz":"2.4 GHz";
    string info=band+"   ·   "+n.SignalBars+"/5   ·   "+auth;
    Border expanded=null;Button item=null;
    item=Row("\uE701",n.Ssid,info,current?"Connected":"Join",delegate{
     p.inspecting=true;
     if(expanded!=null&&p.body.Children.Contains(expanded)){p.body.Children.Remove(expanded);return;}
     var inner=new StackPanel();
     inner.Children.Add(Txt(network.NetworkRssiInDecibelMilliwatts.ToString("0")+" dBm    ·    "+band+"    ·    "+auth,13,Pale));
     if(current){
      inner.Children.Add(Btn("Disconnect",()=>Confirm(p,"Disconnect from this network?","Disconnect",()=>Operate(p,"Wi-Fi","Disconnecting…",async delegate{a.Disconnect();await Task.Delay(650);return null;}))));
     }else{
      var secure=network.SecuritySettings.NetworkAuthenticationType!=NetworkAuthenticationType.Open80211;
      var password=new PasswordBox{FontSize=16,Background=card,Foreground=Brushes.White,CaretBrush=Pink,Padding=new Thickness(8)};
      if(secure){Section(inner,"Password   ·   leave blank for saved networks");inner.Children.Add(password);AutomationProperties.SetName(password,"Wi-Fi password");}
      var remember=new CheckBox{Content="Connect automatically",Foreground=Brushes.White,Margin=new Thickness(4,10,0,10)};inner.Children.Add(remember);
      Action join=()=>Operate(p,"Wi-Fi","Connecting…",async delegate{
       var mode=remember.IsChecked==true?WiFiReconnectionKind.Automatic:WiFiReconnectionKind.Manual;
       WiFiConnectionResult result;
       if(password.SecurePassword.Length==0)result=await a.ConnectAsync(network,mode).AsTask();
       else{
        var credential=new PasswordCredential{Password=password.Password};password.Clear();
        try{result=await a.ConnectAsync(network,mode,credential).AsTask();}finally{credential=null;}
       }
       if(result.ConnectionStatus!=WiFiConnectionStatus.Success)return "Could not connect: "+result.ConnectionStatus;
       await Task.Delay(500);return null;
      });
      password.KeyDown+=delegate(object o,KeyEventArgs e){if(e.Key==Key.Enter)join();};
      inner.Children.Add(Btn("Connect",join,true));
     }
     expanded=Boxed(inner);p.body.Children.Insert(p.body.Children.IndexOf(item)+1,expanded);expanded.BringIntoView();
    },current);
    p.body.Children.Add(item);
   }
  }
 }
 static readonly string[] deviceProperties={"System.Devices.Aep.IsConnected","System.Devices.Aep.IsPaired","System.Devices.Aep.SignalStrength","System.Devices.Aep.ContainerId"};
 static bool Connected(DeviceInformation device){
  object value;return device.Properties.TryGetValue(deviceProperties[0],out value)&&value is bool&&(bool)value;
 }
 async Task BluetoothPage(Page p,int id,bool on){
  p.status.Text="Reading paired devices…";
  var known=new List<DeviceInformation>();
  foreach(var query in new[]{BluetoothDevice.GetDeviceSelectorFromPairingState(true),BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)}){
   var devices=await DeviceInformation.FindAllAsync(query,deviceProperties,DeviceInformationKind.AssociationEndpoint).AsTask();
   if(!p.valid(id))return;known.AddRange(devices);
  }
  var ports=await Task.Run(()=>AudioRoutes.Ports(true));
  var levels=on?await BatteryLevels():new Dictionary<Guid,int>();
  if(!p.valid(id))return;
  Section(p.body,"Paired   ·   "+known.Count);
  foreach(var d in known.OrderByDescending(Connected).ThenBy(x=>x.Name))Headset(p,p.body,d,on,ports,levels);
  if(known.Count==0)p.body.Children.Add(Boxed(Txt("No paired devices",14,muted)));
  if(!on){p.status.Text="Bluetooth is off. Turn it on to discover devices.";return;}
  WatchPage(p,id,async delegate{
   var current=await Task.Run(()=>AudioRoutes.Ports(true));
   if(p.valid(id)&&!p.busy&&known.Any(device=>activeLink(ports,ContainerOf(device))!=activeLink(current,ContainerOf(device))))Reload(p,"Bluetooth");
  });
  Section(p.body,"Nearby devices");
  var nearby=new StackPanel();p.body.Children.Add(nearby);
  var seen=new Dictionary<string,DeviceInformation>();
  var shown=new HashSet<string>();
  Action<DeviceInformation> show=d=>{
   if(!p.valid(id)||d.Pairing.IsPaired||String.IsNullOrWhiteSpace(d.Name)||!d.Pairing.CanPair||!shown.Add(d.Id))return;
   Nearby(p,nearby,d);
  };
  p.status.Text="Scanning for 15 seconds…";p.refresh.IsEnabled=true;
  p.classic=DeviceInformation.CreateWatcher(BluetoothDevice.GetDeviceSelectorFromPairingState(false),deviceProperties,DeviceInformationKind.AssociationEndpoint);
  p.ble=DeviceInformation.CreateWatcher(BluetoothLEDevice.GetDeviceSelectorFromPairingState(false),deviceProperties,DeviceInformationKind.AssociationEndpoint);
  foreach(var watcher in new[]{p.classic,p.ble}){
   watcher.Added+=(sender,device)=>Dispatcher.InvokeAsync(delegate{
    if(!p.valid(id))return;
    try{seen[device.Id]=device;show(device);}catch{}
   });
   watcher.Updated+=(sender,change)=>Dispatcher.InvokeAsync(delegate{
    if(!p.valid(id))return;
    try{DeviceInformation d;if(seen.TryGetValue(change.Id,out d)){d.Update(change);show(d);}}catch{}
   });
   watcher.Removed+=(sender,change)=>Dispatcher.InvokeAsync(delegate{if(p.valid(id))seen.Remove(change.Id);});
   watcher.Start();
  }
  await Task.Delay(15000);
  if(!p.valid(id))return;
  foreach(var watcher in new[]{p.classic,p.ble})if(watcher.Status==DeviceWatcherStatus.Started||watcher.Status==DeviceWatcherStatus.EnumerationCompleted)watcher.Stop();
  if(!p.busy&&p.status.Text.StartsWith("Scanning"))p.status.Text=shown.Count==0?"No pairable devices found. Try pairing mode and Refresh.":shown.Count+" nearby   ·   Refresh to scan again";
 }
 [System.Runtime.InteropServices.DllImport("powrprof.dll")]static extern uint PowerGetActiveScheme(IntPtr root,out IntPtr scheme);
 [System.Runtime.InteropServices.DllImport("powrprof.dll")]static extern uint PowerSetActiveScheme(IntPtr root,ref Guid id);
 [System.Runtime.InteropServices.DllImport("powrprof.dll")]static extern uint PowerEnumerate(IntPtr root,IntPtr scheme,IntPtr group,uint type,uint index,out Guid id,ref uint len);
 [System.Runtime.InteropServices.DllImport("powrprof.dll")]static extern uint PowerReadFriendlyName(IntPtr root,ref Guid scheme,IntPtr group,IntPtr item,byte[] text,ref uint len);
 [System.Runtime.InteropServices.DllImport("kernel32.dll")]static extern IntPtr LocalFree(IntPtr p);
 void PowerPage(Page p){
  var status=System.Windows.Forms.SystemInformation.PowerStatus;
  p.status.Text=status.PowerLineStatus==System.Windows.Forms.PowerLineStatus.Online?"Connected to power":"On battery";
  if(status.BatteryLifePercent<=1){
   var s=new StackPanel();s.Children.Add(Txt(Math.Round(100*status.BatteryLifePercent)+"%",32,Pale));
   s.Children.Add(Txt(status.BatteryLifeRemaining>0?TimeSpan.FromSeconds(status.BatteryLifeRemaining).ToString(@"h\h\ mm\m")+" remaining":"Battery",14,muted));p.body.Children.Add(Boxed(s));
  }
  Section(p.body,"Available power plans");
  IntPtr ptr;if(PowerGetActiveScheme(IntPtr.Zero,out ptr)!=0){p.status.Text="No active power plan reported";return;}
  Guid active=(Guid)System.Runtime.InteropServices.Marshal.PtrToStructure(ptr,typeof(Guid));LocalFree(ptr);
  for(uint i=0;i<32;i++){
   Guid id;uint len=16;if(PowerEnumerate(IntPtr.Zero,IntPtr.Zero,IntPtr.Zero,16,i,out id,ref len)!=0)break;
   byte[] label=new byte[1024];len=(uint)label.Length;if(PowerReadFriendlyName(IntPtr.Zero,ref id,IntPtr.Zero,IntPtr.Zero,label,ref len)!=0)continue;
   string name=System.Text.Encoding.Unicode.GetString(label,0,(int)len).TrimEnd('\0');Guid plan=id;
   p.body.Children.Add(Btn(name+(plan==active?"   ✓":""),delegate{
    if(PowerSetActiveScheme(IntPtr.Zero,ref plan)==0)Reload(p,"Power");else p.status.Text="Windows could not activate this plan.";
   },plan==active));
  }
 }
 static Volume Endpoint(){return AudioRoutes.DefaultService<Volume>();}
}
