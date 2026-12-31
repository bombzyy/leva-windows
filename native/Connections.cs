using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;

partial class Leva {
 static Guid ContainerOf(DeviceInformation d){
  object value;Guid id;
  if(d.Properties.TryGetValue("System.Devices.Aep.ContainerId",out value)&&Guid.TryParse(Convert.ToString(value),out id))return id;
  return Guid.Empty;
 }
 static bool activeLink(IEnumerable<AudioRoutes.Port> ports,Guid id){
  return ports.Any(t=>t.container==id&&t.active);
 }
 void Headset(Page p,StackPanel parent,DeviceInformation d,bool live,List<AudioRoutes.Port> ports,Dictionary<Guid,int> levels){
  Guid container=ContainerOf(d);
  bool can=container!=Guid.Empty&&ports.Any(t=>t.container==container);
  bool connected=live&&(can?activeLink(ports,container):Connected(d));
  string title=String.IsNullOrWhiteSpace(d.Name)?"Bluetooth device":d.Name;
  string label=can?(connected?"Disconnect":"Connect"):"Details";
  var actions=new StackPanel();
  var group=new StackPanel();
  var main=Row(can?"\uE7F6":"\uE8EA",title,!live?"Bluetooth off":connected?(levels.ContainsKey(container)?"Connected  ·  "+levels[container]+"%":"Connected"):can?"Audio   ·   Paired":"Paired",label,delegate{
   if(!can){actions.Visibility=actions.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible;return;}
   Operate(p,"Bluetooth",connected?"Disconnecting…":"Connecting…",async delegate{
    if(!live){
     var radios=await Radio.GetRadiosAsync().AsTask();
     var bt=radios.FirstOrDefault(r=>r.Kind==RadioKind.Bluetooth);
     if(bt==null||await Radio.RequestAccessAsync().AsTask()!=RadioAccessStatus.Allowed)return "Bluetooth access unavailable.";
     if(await bt.SetStateAsync(RadioState.On).AsTask()!=RadioAccessStatus.Allowed)return "Windows could not turn Bluetooth on.";
     await Task.Delay(1300);
    }
    var state=await Task.Run(()=>AudioRoutes.Ports(true));
    if(activeLink(state,container)!=connected)return null;
    bool sent=await Task.Run(()=>AudioRoutes.Request(container,!connected));
    if(!sent)return "Device unavailable. Turn it on, then refresh.";
    for(int i=0;i<20;i++){
     await Task.Delay(500);
     if(p!=controlPage)return null;
     state=await Task.Run(()=>AudioRoutes.Ports(true));
     if(activeLink(state,container)!=connected)return null;
    }
    return connected?"Still connected. Refresh to check the device.":"No response. Check the headset and try again.";
   });
  },connected);
  main.Padding=new Thickness(4,12,4,12);
  var dots=Btn("•••",()=>actions.Visibility=actions.Visibility==Visibility.Visible?Visibility.Collapsed:Visibility.Visible);
  dots.Padding=new Thickness(7,7,7,7);AutomationProperties.SetName(dots,"Options for "+title);
  group.Children.Add(Pair(main,dots));actions.Visibility=Visibility.Collapsed;
  if(!can){
   var info=Txt("Windows manages this device automatically. It has no Bluetooth audio connection control.",13,muted);
   info.TextWrapping=TextWrapping.Wrap;actions.Children.Add(Boxed(info));
  }
  actions.Children.Add(Btn("Remove pairing",()=>Confirm(p,"Remove "+title+" from paired devices?","Remove",()=>Operate(p,"Bluetooth","Removing pairing…",async delegate{
   var result=await d.Pairing.UnpairAsync().AsTask();
   return result.Status==DeviceUnpairingResultStatus.Unpaired?null:"Removal: "+result.Status;
  }))));
  group.Children.Add(actions);parent.Children.Add(group);
 }
 void Nearby(Page p,StackPanel parent,DeviceInformation d){
  string name=d.Name;
  parent.Children.Add(Row("\uE702",name,"Nearby","Pair",()=>Operate(p,"Bluetooth","Waiting for pairing confirmation…",async delegate{
   var result=await d.Pairing.PairAsync().AsTask();
   return result.Status==DevicePairingResultStatus.Paired||result.Status==DevicePairingResultStatus.AlreadyPaired?null:"Pairing: "+result.Status;
  })));
 }
 static string OutputKey(List<AudioRoutes.Port> devices){
  return AudioRoutes.Current(1)+"|"+AudioRoutes.Current(1,1)+"|"+String.Join("|",devices.Select(v=>v.id).OrderBy(v=>v));
 }
 void SoundPage(Page p){
  int generation=p.generation;
  var outputs=AudioRoutes.Ports(false);
  string current=AudioRoutes.Current(1);
  var selected=outputs.FirstOrDefault(o=>o.id==current);
  p.status.Text=selected==null?"No active output":selected.name;
  if(selected!=null){
   var audio=Endpoint();float level;audio.Get(out level);bool mutedNow;audio.GetMute(out mutedNow);
   Range(p.body,"Output volume",level*100,v=>{if(AudioRoutes.Current(1)!=current)return;Guid ctx=Guid.Empty;audio.Set(v/100f,ref ctx);},0,delegate{float vol;audio.Get(out vol);return vol*100;});
   p.body.Children.Add(Btn(mutedNow?"Unmute":"Mute",delegate{Guid ctx=Guid.Empty;audio.SetMute(!mutedNow,ref ctx);Reload(p,"Sound");},mutedNow));
  }
  Section(p.body,"Choose output");
  foreach(var port in outputs.OrderByDescending(o=>o.id==current)){
   var choice=port;bool on=choice.id==current;
   var row=Row("\uE767",choice.name,on?"Current output":"Available",on?"Selected":"Switch",delegate{
    if(on)return;
    Operate(p,"Sound","Switching output…",async delegate{
     await Task.Run(()=>AudioRoutes.Set(choice.id));
     await Task.Delay(180);
     return AudioRoutes.Current(1)==choice.id?null:"Windows did not switch the output.";
    });
   },on);
   row.ToolTip=choice.name;
   p.body.Children.Add(row);
  }
  if(selected!=null)Mixer(p);
  AddInputs(p,generation);
  string signature=OutputKey(outputs);
  WatchPage(p,generation,async delegate{
   var snapshot=await Task.Run(()=>OutputKey(AudioRoutes.Ports(false)));
   if(snapshot!=signature&&p.valid(generation)&&!p.busy)Reload(p,"Sound");
  });
 }
 void AddInputs(Page p,int id){
  Section(p.body,"Microphone");
  try{
   var inputs=AudioRoutes.Ports(false,1);
   string current=AudioRoutes.Current(1,1);
   if(current!=null){
    var mic=AudioRoutes.DefaultService<Volume>(1);
    bool mutedNow;float gain;mic.GetMute(out mutedNow);mic.Get(out gain);
    p.body.Children.Add(Btn(mutedNow?"Unmute microphone":"Mute microphone",delegate{
     if(current!=AudioRoutes.Current(1,1)){Reload(p,"Sound");return;}
     var ctx=Guid.Empty;mic.SetMute(!mutedNow,ref ctx);Reload(p,"Sound");
    },mutedNow));
    Range(p.body,"Microphone level",gain*100,v=>{
     if(current==AudioRoutes.Current(1,1)){var ctx=Guid.Empty;mic.Set(v/100f,ref ctx);}
    },0,delegate{float n;mic.Get(out n);return n*100;});
   }
   foreach(var input in inputs.OrderByDescending(t=>t.id==current)){
    var target=input;bool selected=input.id==current;
    var row=Row("\uE720",target.name,selected?"Current input":"Input",selected?"Selected":"Switch",delegate{
     if(!selected)Operate(p,"Sound","Switching input…",async delegate{
      await Task.Run(()=>AudioRoutes.Set(target.id,1));return null;
     });
    },selected);
    row.ToolTip=target.name;p.body.Children.Add(row);
   }
   if(inputs.Count==0)p.body.Children.Add(Boxed(Txt("No active microphone",14)));
  }catch{p.body.Children.Add(Boxed(Txt("Microphone controls unavailable",14)));}
 }
 async Task<Dictionary<Guid,int>> BatteryLevels(){
  var levels=new Dictionary<Guid,int>();
  try{
   const string key="{104EA319-6EE2-4701-BD47-8DDBF425BBE5} 2";
   var devices=await DeviceInformation.FindAllAsync("System.Devices.DeviceInstanceId:~<\"BTH\"",new[]{key,"System.Devices.ContainerId"},DeviceInformationKind.Device).AsTask();
   foreach(var item in devices){
    object cid,raw;Guid id;
    if(item.Properties.TryGetValue("System.Devices.ContainerId",out cid)&&Guid.TryParse(Convert.ToString(cid),out id)&&id!=Guid.Empty&&item.Properties.TryGetValue(key,out raw)&&raw!=null){
     int percent=Convert.ToInt32(raw);if(percent>=0&&percent<=100)levels[id]=percent;
    }
   }
  }catch{}
  return levels;
 }
 void WatchPage(Page p,int id,Func<Task> work){
  var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(2)};
  bool running=false;
  timer.Tick+=async delegate{
   if(!p.valid(id)){timer.Stop();return;}
   if(p.busy||running||collapsing)return;
   try{running=true;await work();}catch(Exception e){Log("Device update "+e.GetType().Name);}finally{running=false;}
  };timer.Start();
 }
}
