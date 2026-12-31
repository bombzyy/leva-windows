using System;
using System.IO;
using System.Text;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Threading;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Path=System.IO.Path;
using Tiles=System.Windows.Controls.Primitives.UniformGrid;

partial class Leva {
 class Notice{
  public string key,app,body;
  public DateTime time;
  public bool read;
 }
 readonly List<Notice> inbox=new List<Notice>();
 readonly HashSet<string> ignored=new HashSet<string>();
 readonly HashSet<string> silenced=new HashSet<string>();
 string archivePath=Path.Combine(dataDir,"notifications.bin");
 bool listen,readingInbox,archiveBlocked;
 int inboxGeneration;
 string inboxStatus="";
 Action repaintInbox;
 DispatcherTimer inboxTimer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(8)};
 static byte[] ProtectNotices(byte[] data,bool protect){
  return protect?ProtectedData.Protect(data,null,DataProtectionScope.CurrentUser):ProtectedData.Unprotect(data,null,DataProtectionScope.CurrentUser);
 }
 static string SuggestedCode(string body){
  if(!Regex.IsMatch(body,@"\b(otp|code|verification|passcode|login|sign-in)\b",RegexOptions.IgnoreCase))return "";
  return Regex.Match(body,@"(?<!\d)\d{4,8}(?!\d)").Value;
 }
 void SaveInbox(){
  if(archiveBlocked)return;
  try{
   Directory.CreateDirectory(dataDir);
   inbox.RemoveAll(n=>n.time<DateTime.Now.AddDays(-14));
   if(inbox.Count>250)inbox.RemoveRange(250,inbox.Count-250);
   using(var data=new MemoryStream())using(var writer=new BinaryWriter(data)){
    writer.Write(1);writer.Write(listen);writer.Write(inbox.Count);
    foreach(var item in inbox){writer.Write(item.key);writer.Write(item.app);writer.Write(item.body);writer.Write(item.time.ToBinary());writer.Write(item.read);}
    writer.Write(ignored.Count);foreach(var key in ignored)writer.Write(key);
    writer.Write(silenced.Count);foreach(var app in silenced)writer.Write(app);
    writer.Flush();string tmp=archivePath+".new";File.WriteAllBytes(tmp,ProtectNotices(data.ToArray(),true));
    if(File.Exists(archivePath))File.Replace(tmp,archivePath,null);else File.Move(tmp,archivePath);
   }
  }catch{inboxStatus="Could not save encrypted archive.";}
 }
 void InitInbox(){
  try{
   if(File.Exists(archivePath)){
    using(var r=new BinaryReader(new MemoryStream(ProtectNotices(File.ReadAllBytes(archivePath),false)))){
     if(r.ReadInt32()!=1)throw new InvalidDataException();
     listen=r.ReadBoolean();int count=r.ReadInt32();
     for(int i=0;i<count;i++)inbox.Add(new Notice{key=r.ReadString(),app=r.ReadString(),body=r.ReadString(),time=DateTime.FromBinary(r.ReadInt64()),read=r.ReadBoolean()});
     count=r.ReadInt32();for(int i=0;i<count;i++)ignored.Add(r.ReadString());
     count=r.ReadInt32();for(int i=0;i<count;i++)silenced.Add(r.ReadString());
    }
    if(inbox.RemoveAll(n=>n.time<DateTime.Now.AddDays(-14))>0)SaveInbox();
   }
   inboxTimer.Tick+=delegate{SyncInbox(false);};
   if(listen){inboxTimer.Start();SyncInbox(false);}
  }catch{archiveBlocked=true;listen=false;inboxStatus="Archive unavailable for this Windows account.";}
 }
 void NotifyLeva(string body){
  if(archiveBlocked)return;
  inbox.Insert(0,new Notice{app="Leva",body=body,time=DateTime.Now,key=Guid.NewGuid().ToString()});
  SaveInbox();dirty=true;if(repaintInbox!=null)repaintInbox();
 }
 async void SyncInbox(bool enable){
  if(readingInbox||archiveBlocked||(!enable&&!listen))return;
  int version=inboxGeneration;
  readingInbox=true;
  try{
   var listener=UserNotificationListener.Current;
   var permission=listener.GetAccessStatus();
   if(enable&&permission==UserNotificationListenerAccessStatus.Unspecified)permission=await listener.RequestAccessAsync();
   if(version!=inboxGeneration)return;
   if(permission!=UserNotificationListenerAccessStatus.Allowed){
    inboxStatus="Windows notification access denied.";listen=false;inboxTimer.Stop();SaveInbox();return;
   }
   var batch=await listener.GetNotificationsAsync(NotificationKinds.Toast);
   if(version!=inboxGeneration||shuttingDown)return;
   var active=new HashSet<string>();bool changed=!listen;
   foreach(var post in batch.OrderBy(n=>n.CreationTime))try{
    var at=post.CreationTime.LocalDateTime;
    if(at<DateTime.Now.AddDays(-14))continue;
    string key=post.Id+"."+post.CreationTime.UtcDateTime.Ticks;
    active.Add(key);
    if(ignored.Contains(key)||inbox.Any(n=>n.key==key))continue;
    var app=post.AppInfo.DisplayInfo.DisplayName;
    if(silenced.Contains(app))continue;
    var binding=post.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
    if(binding==null)continue;
    var body=String.Join("\n",binding.GetTextElements().Select(t=>t.Text).Where(t=>!String.IsNullOrWhiteSpace(t)));
    if(body.Length==0)continue;
    inbox.Add(new Notice{app=app??"Windows",body=body.Substring(0,Math.Min(body.Length,2400)),key=key,time=at});
    changed=true;
   }catch{}
   changed|=ignored.RemoveWhere(k=>!active.Contains(k))>0;
   changed|=inbox.RemoveAll(n=>n.time<DateTime.Now.AddDays(-14))>0;
   listen=true;inboxTimer.Start();inboxStatus="Windows sync on   ·   14 days, up to 250 items";
   if(changed){inbox.Sort((a,b)=>b.time.CompareTo(a.time));SaveInbox();dirty=true;}
  }catch(Exception ex){inboxStatus="Windows sync unavailable. Open Windows center.";Log("Notification API "+ex.GetType().Name);}
  finally{readingInbox=false;if(repaintInbox!=null)repaintInbox();}
 }
 void ArchivePanel(StackPanel s,Window w){
  var line=new Tiles{Columns=2};s.Children.Add(line);
  Button toggle=null;
  toggle=Btn("Import Windows",delegate{
   if(listen){inboxGeneration++;listen=false;inboxTimer.Stop();inboxStatus="Sync off. Saved items remain on this PC.";SaveInbox();repaintInbox();}
   else SyncInbox(true);
  });
  toggle.IsEnabled=!archiveBlocked;line.Children.Add(toggle);
  line.Children.Add(Btn("Windows center",delegate{FinishPanel();Keys(78);}));
  var info=Txt("",13,muted);info.Margin=new Thickness(6);info.TextWrapping=TextWrapping.Wrap;s.Children.Add(info);
  var filter=Input("Search notifications");AutomationProperties.SetName(filter,"Search notifications");s.Children.Add(Boxed(filter,7));
  var list=new StackPanel();var scroll=new ScrollViewer{Content=list,Height=Math.Max(125,Math.Min(350,Usable-330)),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
  s.Children.Add(scroll);new WheelMotion(scroll);
  bool unread=false;string expanded=null;var buttons=new Tiles{Columns=3};s.Children.Add(buttons);
  Action update=null;
  update=delegate{
   if(fly!=w)return;
   list.Children.Clear();toggle.Content=listen?"Stop sync":"Import Windows";
   info.Text=inboxStatus.Length==0?"Import enables ongoing sync of notification text, including codes. Stored encrypted on this PC for up to 14 days.":inboxStatus;
   foreach(var entry in inbox.Where(n=>(!unread||!n.read)&&(n.app+" "+n.body).IndexOf(filter.Text.Trim(),StringComparison.OrdinalIgnoreCase)>=0)){
    var group=new StackPanel{Width=306};group.Children.Add(Pair(Txt(entry.app,13,entry.read?muted:Pink),Txt(entry.time.ToString("MMM d  HH:mm"),12,muted)));
    var body=Txt(entry.body,14);body.TextWrapping=TextWrapping.Wrap;body.Margin=new Thickness(0,5,0,0);
    if(expanded!=entry.key)body.MaxHeight=42;
    group.Children.Add(body);
    list.Children.Add(Btn(group,delegate{expanded=expanded==entry.key?null:entry.key;entry.read=true;SaveInbox();dirty=true;update();}));
    if(expanded==entry.key){
     var actions=new Tiles{Columns=2};
     actions.Children.Add(Btn("Remove",delegate{ignored.Add(entry.key);inbox.Remove(entry);SaveInbox();dirty=true;update();}));
     actions.Children.Add(Btn("Copy text",delegate{Clipboard.SetText(entry.body);}));
     var code=SuggestedCode(entry.body);
     if(code.Length>0)actions.Children.Add(Btn("Copy code",()=>Clipboard.SetText(code),true));
     if(entry.app!="Leva")actions.Children.Add(Btn(silenced.Contains(entry.app)?"Include app":"Ignore app",delegate{
      if(!silenced.Add(entry.app))silenced.Remove(entry.app);SaveInbox();update();
     }));
     list.Children.Add(actions);
    }
   }
   if(list.Children.Count==0)list.Children.Add(Boxed(Txt("No matching notifications",14,muted)));
  };
  Button mode=null,clear=null;
  mode=Btn("Unread",delegate{unread=!unread;mode.Content=unread?"Show all":"Unread";update();});
  clear=Btn("Clear local",delegate{
   if(!Object.Equals(clear.Content,"Confirm")){clear.Content="Confirm";return;}
   foreach(var entry in inbox)ignored.Add(entry.key);inbox.Clear();clear.Content="Clear local";SaveInbox();dirty=true;update();
  });
  buttons.Children.Add(mode);buttons.Children.Add(Btn("Read all",delegate{foreach(var n in inbox)n.read=true;SaveInbox();dirty=true;update();}));buttons.Children.Add(clear);
  s.Children.Add(Btn("Reset ignored apps",delegate{silenced.Clear();SaveInbox();update();}));
  filter.TextChanged+=delegate{update();};repaintInbox=update;
  w.Closed+=delegate{if(repaintInbox==update)repaintInbox=null;};
  update();if(listen)SyncInbox(false);
 }
}
