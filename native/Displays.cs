using System;
using System.Linq;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
partial class Leva {
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct PhysicalDisplay{
  public IntPtr handle;
  [MarshalAs(UnmanagedType.ByValTStr,SizeConst=128)]public string name;
 }
 class BrightnessDevice{
  public IntPtr logical;
  public int index;
  public string label;
  public uint min,max,current;
  public int percent{get{return (int)Math.Round(100d*(current-min)/(max-min));}}
 }
 delegate bool DisplayCallback(IntPtr screen,IntPtr dc,IntPtr rect,IntPtr param);
 [DllImport(u)]static extern bool EnumDisplayMonitors(IntPtr dc,IntPtr rect,DisplayCallback callback,IntPtr param);
 [DllImport("dxva2")]static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr monitor,out uint count);
 [DllImport("dxva2")]static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr monitor,uint count,[Out]PhysicalDisplay[] displays);
 [DllImport("dxva2")]static extern bool DestroyPhysicalMonitors(uint count,PhysicalDisplay[] displays);
 [DllImport("dxva2")]static extern bool GetMonitorBrightness(IntPtr h,out uint min,out uint level,out uint max);
 [DllImport("dxva2")]static extern bool SetMonitorBrightness(IntPtr h,uint level);
 static readonly object displayLock=new object();
 static List<BrightnessDevice> Displays(BrightnessDevice target,int value){
  var list=new List<BrightnessDevice>();
  lock(displayLock){
   EnumDisplayMonitors(IntPtr.Zero,IntPtr.Zero,delegate(IntPtr screen,IntPtr dc,IntPtr r,IntPtr arg){
    if(target!=null&&target.logical!=screen)return true;
    uint count;
    if(!GetNumberOfPhysicalMonitorsFromHMONITOR(screen,out count)||count==0||count>32)return true;
    var raw=new PhysicalDisplay[count];
    if(!GetPhysicalMonitorsFromHMONITOR(screen,count,raw))return true;
    try{
     for(int i=0;i<raw.Length;i++){
      if(target!=null&&(target.index!=i||raw[i].name!=target.label))continue;
      var d=new BrightnessDevice{logical=screen,label=raw[i].name,index=i};
      if(!GetMonitorBrightness(raw[i].handle,out d.min,out d.current,out d.max)||d.max<=d.min||d.current<d.min||d.current>d.max)continue;
      if(target!=null){
       uint dest=d.min+(uint)Math.Round((d.max-d.min)*(Math.Max(1,Math.Min(value,100))/100d));
       if(!SetMonitorBrightness(raw[i].handle,dest)||!GetMonitorBrightness(raw[i].handle,out d.min,out d.current,out d.max)||d.max<=d.min)continue;
      }
      list.Add(d);
     }
    }finally{DestroyPhysicalMonitors(count,raw);}
    return true;
   },IntPtr.Zero);
  }
  return list;
 }
 void DisplayPanel(StackPanel s,Window w){
  var status=Txt("Looking for DDC/CI displays…",14,muted);s.Children.Add(status);
  var list=new StackPanel();var scroll=new ScrollViewer{Content=list,Height=Math.Min(280,Math.Max(140,Usable-245)),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(scroll);s.Children.Add(scroll);
  Action load=async delegate{
   try{
    var found=await Task.Run(()=>Displays(null,0));if(fly!=w)return;
    list.Children.Clear();status.Text=found.Count==0?"No DDC/CI brightness controls found":"Monitor brightness   ·   "+found.Count;
    if(found.Count==0){
     var tip=Txt("Use Controls for laptop brightness. For an external screen, enable DDC/CI on the monitor and refresh.",14);tip.TextWrapping=TextWrapping.Wrap;list.Children.Add(Boxed(tip));return;
    }
    foreach(var display in found){
     var title=Txt(display.label,14);list.Children.Add(title);
     bool writing=false;int pending=-1;
     Range(list,"Brightness",display.percent,async value=>{
      pending=value;if(writing)return;writing=true;
      try{
       while(pending>=0){
        int next=pending;pending=-1;
        var updated=await Task.Run(()=>Displays(display,next).FirstOrDefault());
        if(fly!=w)return;
        title.Text=display.label+"   ·   "+(updated==null?"Unavailable":updated.percent+"%");
       }
      }catch{title.Text="Display unavailable";}finally{writing=false;}
     },1);
    }
   }catch{status.Text="Monitor controls unavailable";}
  };
  w.Loaded+=delegate{load();};s.Children.Add(Btn("Refresh",load));
 }
}
