using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
using Path=System.IO.Path;
partial class Leva {
 [StructLayout(LayoutKind.Sequential)]struct IdleTime{public int size;public uint last;}
 [DllImport(u)]static extern bool GetLastInputInfo(ref IdleTime data);
 readonly Dictionary<string,int> totals=new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);
 readonly DispatcherTimer activityTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};
 string usageFile=Path.Combine(dataDir,"screen-time.tsv");
 bool unsaved;
 long lastSample,lastSave;
 static string Duration(int sec){return sec>=3600?(sec/3600)+"h "+(sec%3600/60)+"m":sec>=60?(sec/60)+"m "+sec%60+"s":sec+"s";}
 void SaveActivity(){
  if(!unsaved)return;
  try{
   var first=DayKey(DateTime.Today.AddDays(-29));
   var values=totals.Where(k=>String.CompareOrdinal(k.Key.Substring(0,8),first)>=0).Select(k=>k.Key+"\t"+k.Value);
   Directory.CreateDirectory(dataDir);File.WriteAllLines(usageFile,values);unsaved=false;lastSave=clock.ElapsedMilliseconds;
  }catch(Exception ex){Log("Screen time "+ex.GetType().Name);}
 }
 void StartActivity(){
  try{
   if(File.Exists(usageFile))foreach(string row in File.ReadLines(usageFile)){
    var f=row.Split('\t');int n;
    if(f.Length==3&&f[0].Length==8&&int.TryParse(f[2],out n)&&n>=0&&n<=86400)totals[f[0]+"\t"+f[1]]=n;
   }
   activityTimer.Tick+=delegate{
    var now=clock.ElapsedMilliseconds;long elapsed=now-lastSample;lastSample=now;
    if(now-lastSave>60000)SaveActivity();
    if(elapsed<1000||elapsed>12000)return;
    var idle=new IdleTime{size=8};if(!GetLastInputInfo(ref idle)||unchecked((uint)Environment.TickCount-idle.last)>60000)return;
    int id;GetWindowThreadProcessId(GetForegroundWindow(),out id);if(id==0)return;
    try{
     using(var proc=Process.GetProcessById(id)){
      var name=proc.ProcessName;
      if(name=="Leva"||name=="LockApp"||name=="LogonUI")return;
      string key=DayKey(DateTime.Today)+"\t"+name;
      int before;totals.TryGetValue(key,out before);
      totals[key]=before+(int)Math.Round(elapsed/1000d);unsaved=true;
     }
    }catch{}
   };
   var flag=Path.Combine(dataDir,"track.txt");
   if(File.Exists(flag)&&File.ReadAllText(flag).Trim()=="Enabled")activityTimer.Start();
   Closing+=delegate{activityTimer.Stop();SaveActivity();};
  }catch(Exception ex){Log("Activity "+ex.GetType().Name);}
 }
 void ActivityPage(StackPanel s,Window w){
  var info=Txt("Optional. Save daily app names and foreground time locally for 30 days. Idle time after one minute is excluded. No titles, typed text or screenshots.",14,muted);info.TextWrapping=TextWrapping.Wrap;s.Children.Add(Boxed(info));
  DateTime day=DateTime.Today;
  var title=Txt("",16);var list=new StackPanel();var bar=new UniformGrid{Columns=2};
  Action draw=delegate{
   var key=DayKey(day)+"\t";
   var rows=totals.Where(t=>t.Key.StartsWith(key)).OrderByDescending(t=>t.Value).ToList();
   int sum=rows.Sum(r=>r.Value);
   title.Text=day.ToString("d MMM")+"   ·   "+Duration(sum);list.Children.Clear();
   if(rows.Count==0)list.Children.Add(Boxed(Txt("No samples for this day",14,muted)));
   foreach(var r in rows){
    var group=new StackPanel();group.Children.Add(Pair(Txt(r.Key.Substring(9),14),Txt(Duration(r.Value),14,Pale)));
    group.Children.Add(new ProgressBar{Maximum=Math.Max(1,sum),Value=r.Value,Height=4,Foreground=Pink,Background=rim,Margin=new Thickness(0,5,0,0)});
    list.Children.Add(Boxed(group,10));
   }
  };
  bar.Children.Add(Btn("‹",delegate{if(day>DateTime.Today.AddDays(-29))day=day.AddDays(-1);draw();}));
  bar.Children.Add(Btn("›",delegate{if(day<DateTime.Today)day=day.AddDays(1);draw();}));
  s.Children.Add(Pair(title,bar));
  var scroll=new ScrollViewer{Content=list,Height=245,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(scroll);s.Children.Add(scroll);
  var actions=new UniformGrid{Columns=2};s.Children.Add(actions);
  Button toggle=null,clear=null;
  toggle=Btn(activityTimer.IsEnabled?"Stop tracking":"Enable tracking",delegate{
   var start=!activityTimer.IsEnabled;
   Directory.CreateDirectory(dataDir);File.WriteAllText(Path.Combine(dataDir,"track.txt"),start?"Enabled":"Disabled");
   if(start){lastSample=clock.ElapsedMilliseconds;activityTimer.Start();}else{activityTimer.Stop();SaveActivity();}
   toggle.Content=start?"Stop tracking":"Enable tracking";
  });
  clear=Btn("Clear history",delegate{
   if(!Object.Equals(clear.Content,"Confirm clear")){clear.Content="Confirm clear";return;}
   if(File.Exists(usageFile))File.Delete(usageFile);
   totals.Clear();unsaved=false;clear.Content="Clear history";draw();
  });
  actions.Children.Add(toggle);actions.Children.Add(clear);draw();Later(w,draw,5000);
 }
}
