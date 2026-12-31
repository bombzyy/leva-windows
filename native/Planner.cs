using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using System.Windows.Threading;
using Path=System.IO.Path;
partial class Leva {
 class Plan{
  public string title;
  public DateTime date;
  public bool habit,timed,notified;
  public HashSet<string> completed=new HashSet<string>();
  public bool On(DateTime day){return habit?date.Date<=day.Date:date.Date==day.Date;}
  public string Record(){
   return String.Join("\t",date.ToString("s",CultureInfo.InvariantCulture),habit?"H":timed?"T":"D",notified?"1":"0",String.Join(",",completed),title.Replace('\t',' ').Replace('\r',' ').Replace('\n',' '));
  }
  public static Plan Read(string row){
   var f=row.Split('\t');if(f.Length!=5)return null;
   DateTime date;if(!DateTime.TryParseExact(f[0],"s",CultureInfo.InvariantCulture,DateTimeStyles.None,out date))return null;
   return new Plan{date=date,habit=f[1]=="H",timed=f[1]=="T",notified=f[2]=="1",title=f[4],completed=new HashSet<string>(f[3].Split(new[]{','},StringSplitOptions.RemoveEmptyEntries))};
  }
 }
 static string DayKey(DateTime d){return d.ToString("yyyyMMdd",CultureInfo.InvariantCulture);}
 List<Plan> plans=new List<Plan>();
 DateTime cursorDay=DateTime.Today;
 string agendaFile=Path.Combine(dataDir,"agenda.tsv");
 DispatcherTimer alerts=new DispatcherTimer{Interval=TimeSpan.FromSeconds(15)};
 void SaveAgenda(){
  Directory.CreateDirectory(dataDir);
  string temp=agendaFile+".new";File.WriteAllLines(temp,plans.Select(p=>p.Record()));
  if(File.Exists(agendaFile))File.Replace(temp,agendaFile,null);else File.Move(temp,agendaFile);
 }
 void StartAgenda(){
  try{if(File.Exists(agendaFile))plans=File.ReadAllLines(agendaFile).Select(Plan.Read).Where(p=>p!=null).ToList();}
  catch(Exception e){Log("Agenda "+e.GetType().Name);return;}
  alerts.Tick+=delegate{
   var now=DateTime.Now;
   var due=plans.Where(p=>p.timed&&!p.notified&&p.date<=now&&p.date>=now.AddHours(-12)&&!p.completed.Contains(DayKey(p.date))).ToList();
   if(due.Count==0||Full()||!System.Windows.Forms.SystemInformation.UserInteractive)return;
   try{
    foreach(var p in due)p.notified=true;
    SaveAgenda();
    var title=due.Count==1?due[0].title:due.Count+" reminders";
    NotifyLeva(title);
    var popup=new Window{Title="Leva reminder",Width=350,Height=94,WindowStyle=WindowStyle.None,AllowsTransparency=true,ShowActivated=false,ShowInTaskbar=false,ResizeMode=ResizeMode.NoResize,Topmost=true,Background=Brushes.Transparent,Left=Left+Math.Max(0,Width-372),Top=Top-116};
    var line=new StackPanel();line.Children.Add(Txt("Reminder   ·   "+due[0].date.ToString("HH:mm"),13,Pale));line.Children.Add(Txt(title,16));
    popup.Content=new Border{Background=Solid("#F71B181C"),CornerRadius=new CornerRadius(24),Child=Pair(line,Btn("×",popup.Close)),Padding=new Thickness(16)};
    popup.MouseLeftButtonDown+=delegate{popup.Close();cursorDay=due[0].date.Date;if(fly==null)OpenPanel("Planner",HomeX);};
    popup.Show();Later(popup,popup.Close,9500);
   }catch(Exception e){Log("Reminder "+e.GetType().Name);}
  };alerts.Start();
 }
 static Plan NewPlan(string input,DateTime day,bool habit){
  string text=input.Trim();
  if(text.Length==0)return null;
  if(!habit){
   var relative=Regex.Match(text,@"^(.+?)\s+at\s+(\d{1,2})(?::(\d{2}))?\s*(am|pm)?(?:\s+(today|tomorrow))?$",RegexOptions.IgnoreCase);
   if(relative.Success){
    int hours=int.Parse(relative.Groups[2].Value),minutes=relative.Groups[3].Success?int.Parse(relative.Groups[3].Value):0;
    if(relative.Groups[4].Success){
     if(hours==0||hours>12)return null;
     hours=hours%12+(relative.Groups[4].Value.Equals("pm",StringComparison.OrdinalIgnoreCase)?12:0);
    }
    if(minutes>59||hours>23)return null;
    if(relative.Groups[5].Success)day=DateTime.Today.AddDays(relative.Groups[5].Value.Equals("tomorrow",StringComparison.OrdinalIgnoreCase)?1:0);
    return new Plan{date=day.Date.AddHours(hours).AddMinutes(minutes),timed=true,title=relative.Groups[1].Value};
   }
  }
  var match=Regex.Match(text,@"^(\d{1,2}):(\d{2})\s+(.+)$");
  if(!habit&&match.Success){
   int h=int.Parse(match.Groups[1].Value),m=int.Parse(match.Groups[2].Value);
   if(h>=24||m>=60)return null;
   return new Plan{date=day.Date.AddHours(h).AddMinutes(m),title=match.Groups[3].Value,timed=true};
  }
  return new Plan{date=day.Date,habit=habit,title=text};
 }
 static List<Plan> ImportCalendar(string content){
  var result=new List<Plan>();
  foreach(var block in Regex.Split(Regex.Replace(content,@"\r?\n[ \t]",""),"BEGIN:VEVENT").Skip(1)){
   int end=block.IndexOf("END:VEVENT",StringComparison.Ordinal);if(end<0)continue;
   var item=block.Substring(0,end);
   if(item.Contains("RRULE:")||item.Contains("STATUS:CANCELLED"))continue;
   var start=Regex.Match(item,@"(?m)^DTSTART(?:;VALUE=DATE)?:(\d{8}(?:T\d{6}Z?)?)\r?$");
   var name=Regex.Match(item,@"(?m)^SUMMARY:([^\r\n]+)");
   if(!start.Success||!name.Success)continue;
   string date=start.Groups[1].Value;DateTime d;
   if(!DateTime.TryParseExact(date.TrimEnd('Z'),new[]{"yyyyMMdd","yyyyMMdd'T'HHmmss"},CultureInfo.InvariantCulture,DateTimeStyles.None,out d))continue;
   if(date.EndsWith("Z"))d=DateTime.SpecifyKind(d,DateTimeKind.Utc).ToLocalTime();
   result.Add(new Plan{title=name.Groups[1].Value.Replace(@"\,",",").Replace(@"\n"," "),date=d,timed=date.Length>8,notified=true});
  }
  return result;
 }
 void Planner(StackPanel s,Window w){
  var date=Txt("",17);var bar=new UniformGrid{Columns=3};var list=new StackPanel();
  var hint=Txt("Add a task or type 18:30 followed by a reminder.",13,muted);hint.Margin=new Thickness(4,5,0,5);
  Action draw=null;
  Action<int> go=delta=>{cursorDay=delta==0?DateTime.Today:cursorDay.AddDays(delta);draw();};
  bar.Children.Add(Btn("‹",()=>go(-1)));bar.Children.Add(Btn("Today",()=>go(0)));bar.Children.Add(Btn("›",()=>go(1)));
  s.Children.Add(Pair(date,bar));
  var scroll=new ScrollViewer{Content=list,Height=Math.Min(300,Math.Max(135,Usable-360)),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(scroll);s.Children.Add(scroll);
  s.Children.Add(hint);var input=Input("Task, reminder or habit");input.MaxLength=180;s.Children.Add(Boxed(input,8));
  Action persist=delegate{try{SaveAgenda();}catch{hint.Text="Changes are in memory only. Could not save."; }draw();};
  draw=delegate{
   date.Text=cursorDay.ToString("ddd, d MMM");list.Children.Clear();
   var key=DayKey(cursorDay);
   foreach(var p in plans.Where(p=>p.On(cursorDay)).OrderBy(p=>p.completed.Contains(key)).ThenBy(p=>p.date)){
    bool done=p.completed.Contains(key);
    var details=new StackPanel{Width=204};
    details.Children.Add(Txt(p.title,15,done?muted:Brushes.White));
    int streak=0;
    if(p.habit)while(p.completed.Contains(DayKey(cursorDay.AddDays(-streak))))streak++;
    details.Children.Add(Txt(p.habit?"Daily   ·   "+streak+" day streak":p.timed?p.date.ToString("HH:mm")+(p.notified?"":"   ·   Reminder"):"All day",12,Pale));
    var toggle=Btn(done?"✓":"○",delegate{if(!p.completed.Add(key))p.completed.Remove(key);persist();},done);
    Button remove=null;remove=Btn("×",delegate{
     if(p.habit&&!Object.Equals(remove.Content,"End?")){remove.Content="End?";hint.Text="Press End? again to remove this habit and its history.";return;}
     plans.Remove(p);persist();
    });

    list.Children.Add(Pair(Pair(details,toggle),remove));
   }
   if(list.Children.Count==0)list.Children.Add(Boxed(Txt("Nothing planned",15,muted)));
  };
  Action<bool> add=habit=>{
   var p=NewPlan(input.Text,cursorDay,habit);if(p==null){hint.Text="Enter a title and a valid time if needed.";return;}
   if(p.timed&&p.date<DateTime.Now){hint.Text="Choose a future time for a reminder.";return;}
   cursorDay=p.date.Date;plans.Add(p);input.Clear();hint.Text=p.habit?"Habit added":p.timed?"Reminder set while Leva is running":"Task added";persist();
  };
  input.KeyDown+=delegate(object o,System.Windows.Input.KeyEventArgs e){if(e.Key==System.Windows.Input.Key.Enter)add(false);};
  var actions=new UniformGrid{Columns=3};
  actions.Children.Add(Btn("Add task",()=>add(false),true));actions.Children.Add(Btn("Daily habit",()=>add(true)));
  actions.Children.Add(Btn("Import ICS",delegate{
   var picker=new Microsoft.Win32.OpenFileDialog{Filter="Calendar|*.ics"};
   choosing=true;
   try{
    if(picker.ShowDialog(w)!=true)return;
    if(new FileInfo(picker.FileName).Length>2000000){hint.Text="Choose a calendar smaller than 2 MB.";return;}
    int count=0;
    foreach(var p in ImportCalendar(File.ReadAllText(picker.FileName)))if(!plans.Any(a=>a.date==p.date&&a.title==p.title)){plans.Add(p);count++;}
    hint.Text=count+" one-time events imported without alerts.";persist();
   }catch{hint.Text="Cannot read calendar.";}finally{choosing=false;}
  }));
  s.Children.Add(actions);draw();
 }
}
