using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Controls;
partial class Leva {
 [ComImport,Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionManager {void Control();void Simple();void Enumerate(out Sessions list);}
 [ComImport,Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Sessions {void Count(out int count);void Item(int index,[MarshalAs(UnmanagedType.IUnknown)]out object session);}
 [ComImport,Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface SessionInfo {
  void State(out int state);void Display();void SetDisplay();void Icon();void SetIcon();void Group();void SetGroup();void Register();void Unregister();void Id();void Instance();void Pid(out uint pid);
 }
 [ComImport,Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface Channel{void Set(float v,ref Guid ctx);void Get(out float v);void Mute(bool mute,ref Guid ctx);void Muted(out bool muted);}
 [ComImport,Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
 interface PeakMeter {void Peak(out float peak);}
 void Mixer(Page p){
  try{
   Sessions list;AudioRoutes.DefaultService<SessionManager>().Enumerate(out list);int n;list.Count(out n);
   var groups=new SortedDictionary<string,List<Channel>>();
   for(int i=0;i<n;i++)try{
    object session;list.Item(i,out session);
    var info=(SessionInfo)session;
    int state;info.State(out state);if(state==2)continue;
    uint pid;info.Pid(out pid);string name="System sounds";
    if(pid>0)using(var app=Process.GetProcessById((int)pid))name=app.ProcessName;
    if(!groups.ContainsKey(name))groups[name]=new List<Channel>();
    groups[name].Add((Channel)session);
   }catch{}
   if(groups.Count==0)return;
   Section(p.body,"App volume");
   foreach(var group in groups){
    var channels=group.Value;
    Func<double> level=delegate{float loudest=0;foreach(var c in channels){float value;c.Get(out value);loudest=Math.Max(loudest,value);}return loudest*100;};
    var meters=new List<PeakMeter>();
    foreach(var channel in channels)try{meters.Add((PeakMeter)channel);}catch(InvalidCastException){}
    var meter=new ProgressBar{Width=78,Height=5,Foreground=Pink,Background=rim,Maximum=1};
    System.Windows.Automation.AutomationProperties.SetName(meter,group.Key+" peak");
    var tick=new System.Windows.Threading.DispatcherTimer{Interval=TimeSpan.FromMilliseconds(115)};
    tick.Tick+=delegate{
     try{float peak=0;foreach(var source in meters){float v;source.Peak(out v);peak=Math.Max(peak,v);}meter.Value=Math.Max(peak,meter.Value*.7);}
     catch(COMException){tick.Stop();}
    };
    meter.Loaded+=delegate{if(meters.Count>0)tick.Start();};meter.Unloaded+=delegate{tick.Stop();};
    var tools=new StackPanel{Orientation=Orientation.Horizontal};if(meters.Count>0)tools.Children.Add(meter);
    bool muted=channels.All(c=>{bool v;c.Muted(out v);return v;});
    Button mute=null;
    mute=Btn(muted?"Unmute":"Mute",delegate{
     var ctx=Guid.Empty;foreach(var channel in channels)channel.Mute(!muted,ref ctx);
     muted=!muted;mute.Content=muted?"Unmute":"Mute";
    });
    System.Windows.Automation.AutomationProperties.SetName(mute,group.Key+" mute toggle");
    mute.Padding=new System.Windows.Thickness(9,4,9,4);tools.Children.Add(mute);
    p.body.Children.Add(Pair(Txt("  "+group.Key,14),tools));
    Range(p.body,group.Key+" volume",level(),v=>{Guid ctx=Guid.Empty;foreach(var c in channels)c.Set(v/100f,ref ctx);},0,level);
   }
  }catch(COMException){}catch(InvalidCastException){}
 }
}
