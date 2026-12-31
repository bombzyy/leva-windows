using System;
using System.IO;
using System.Linq;
using System.Management;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
partial class Leva {
 class CounterRead{
  public double gpu=-1,read=-1,write=-1,rx,tx,stamp;
  public List<string> disks=new List<string>();
 }
 static CounterRead PollCounters(){
  var c=new CounterRead();
  try{
   foreach(var n in NetworkInterface.GetAllNetworkInterfaces().Where(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType!=NetworkInterfaceType.Loopback)){
    var m=n.GetIPStatistics();c.rx+=m.BytesReceived;c.tx+=m.BytesSent;
   }
   c.stamp=System.Diagnostics.Stopwatch.GetTimestamp()/(double)System.Diagnostics.Stopwatch.Frequency;
  }catch{}
  try{
   foreach(var d in DriveInfo.GetDrives().Where(d=>d.DriveType==DriveType.Fixed&&d.IsReady))
    c.disks.Add(d.Name+"    "+(d.AvailableFreeSpace/1073741824d).ToString("0.0")+" GB free   /   "+(d.TotalSize/1073741824d).ToString("0")+" GB");
  }catch{}
  try{
   using(var q=new ManagementObjectSearcher("SELECT DiskReadBytesPersec,DiskWriteBytesPersec FROM Win32_PerfFormattedData_PerfDisk_PhysicalDisk WHERE Name='_Total'"))
   using(var rows=q.Get())foreach(ManagementObject r in rows)using(r){c.read=Convert.ToDouble(r["DiskReadBytesPersec"]);c.write=Convert.ToDouble(r["DiskWriteBytesPersec"]);}
  }catch{}
  try{
   var totals=new Dictionary<string,double>();
   using(var q=new ManagementObjectSearcher("SELECT Name,UtilizationPercentage FROM Win32_PerfFormattedData_GPUPerformanceCounters_GPUEngine"))
   using(var rows=q.Get())foreach(ManagementObject r in rows)using(r){
    string n=(string)r["Name"];int i=n.IndexOf("luid_");if(i<0)continue;
    string k=n.Substring(i);double a;totals.TryGetValue(k,out a);totals[k]=a+Convert.ToDouble(r["UtilizationPercentage"]);
   }
   if(totals.Count>0)c.gpu=Math.Min(100,totals.Values.Max());
  }catch{}
  return c;
 }
 static string Rate(double b){return b<0?"Unavailable":b>=1048576?(b/1048576).ToString("0.0")+" MB/s":(b/1024).ToString("0.0")+" KB/s";}
 void PerformancePanel(StackPanel s,Window w){
  var labels=new List<TextBlock>();var graphs=new List<Polyline>();var history=new List<List<double>>();
  foreach(string key in new[]{"CPU","Memory","GPU   ·   busiest engine","Network   ·   down / up","Disk   ·   read / write"}){
   var panel=new StackPanel();var value=Txt("Sampling…",14,Pale);labels.Add(value);panel.Children.Add(Pair(Txt(key,13),value));
   var graph=new Polyline{Stroke=Pink,StrokeThickness=2,Height=26,Margin=new Thickness(0,6,0,0),ClipToBounds=true};
   graphs.Add(graph);history.Add(new List<double>());panel.Children.Add(graph);s.Children.Add(Boxed(panel,9));
  }
  var drives=Txt("",14,muted);drives.TextWrapping=TextWrapping.Wrap;drives.Margin=new Thickness(6,10,0,8);s.Children.Add(drives);
  Action basic=delegate{labels[0].Text=cpu.ToString("0")+"%";labels[1].Text=mem.load+"%";};
  basic();Later(w,basic,1200);
  s.Children.Add(Btn("Screen time",()=>OpenPanel("Screen time",HomeX)));
  bool busy=false;CounterRead prev=null;
  Action poll=async delegate{
   if(busy||fly!=w)return;busy=true;
   try{
    var c=await Task.Run(()=>PollCounters());if(fly!=w)return;
    double dt=prev==null?0:c.stamp-prev.stamp;
    double rx=dt>0?Math.Max(0,c.rx-prev.rx)/dt:-1,tx=dt>0?Math.Max(0,c.tx-prev.tx)/dt:-1;
    var data=new[]{cpu,(double)mem.load,c.gpu,rx+tx,c.read+c.write};
    for(int i=0;i<5;i++){
     labels[i].Text=i==3?(dt<=0?"Sampling…":Rate(rx)+" / "+Rate(tx)):i==4?(c.read<0?"Unavailable":Rate(c.read)+" / "+Rate(c.write)):data[i]<0?"Unavailable":data[i].ToString("0")+"%";
     if(data[i]<0)continue;
     var line=history[i];line.Add(data[i]);if(line.Count>48)line.RemoveAt(0);
     double peak=i<3?100:Math.Max(1024,line.Max());var points=new PointCollection();
     for(int n=0;n<line.Count;n++)points.Add(new Point((48-line.Count+n)*Math.Max(1,graphs[i].ActualWidth-2)/47,25-24*line[n]/peak));
     graphs[i].Points=points;
    }
    drives.Text=String.Join("\n",c.disks);prev=c;
   }catch(Exception ex){Log("Counters "+ex.GetType().Name);}finally{busy=false;}
  };
  w.Loaded+=delegate{poll();};Later(w,poll,1800);
 }
}
