using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Xml;
using System.Xml.Linq;
using Path=System.IO.Path;
using Tiles=System.Windows.Controls.Primitives.UniformGrid;
partial class Leva {
 public class PublicEvent{public string type{get;set;} public string created_at{get;set;} public Repository repo{get;set;}}
 public class Repository{public string name{get;set;}}
 public class Article{public string title,url,extra;}
 static Uri PublicAddress(string input){
  Uri address;
  if(!Uri.TryCreate(input,UriKind.Absolute,out address)||address.Scheme!="https"||address.UserInfo!=""||address.IsLoopback||!address.IsDefaultPort)return null;
  return address;
 }
 static async Task<string> ReadPublic(string address){
  using(var client=new HttpClient(new HttpClientHandler{UseCookies=false,AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=2000000}){
   client.DefaultRequestHeaders.UserAgent.ParseAdd("LevaDesktop/1.0");
   return await client.GetStringAsync(address).ConfigureAwait(false);
  }
 }
 static List<Article> ParseFeed(string xml){
  var result=new List<Article>();
  using(var r=XmlReader.Create(new StringReader(xml),new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=2000000})){
   var doc=XDocument.Load(r);
   foreach(var node in doc.Descendants().Where(x=>x.Name.LocalName=="item"||x.Name.LocalName=="entry").Take(60)){
    var title=node.Elements().FirstOrDefault(x=>x.Name.LocalName=="title");
    var link=node.Elements().FirstOrDefault(x=>x.Name.LocalName=="link"&&((string)x.Attribute("rel")??"alternate")=="alternate");
    if(title==null||link==null)continue;
    var uri=PublicAddress((string)link.Attribute("href")??link.Value);
    if(uri==null)continue;
    result.Add(new Article{title=title.Value.Trim(),url=uri.AbsoluteUri,extra=uri.Host});
   }
  }
  return result;
 }
 static async Task<List<Article>> GetActivity(string user){
  if(!Regex.IsMatch(user,@"^[a-zA-Z0-9-]{1,39}$"))throw new ArgumentException();
  var json=await ReadPublic("https://api.github.com/users/"+user+"/events/public?per_page=50").ConfigureAwait(false);
  var posts=new JavaScriptSerializer().Deserialize<PublicEvent[]>(json);
  var rows=new List<Article>();
  foreach(var post in posts.Where(p=>p.repo!=null&&p.repo.name!=null)){
   DateTime time;
   var when=DateTime.TryParse(post.created_at,out time)?time.ToLocalTime().ToString("MMM d, HH:mm"):"";
   rows.Add(new Article{title=post.repo.name,url="https://github.com/"+post.repo.name,extra=Regex.Replace((post.type??"").Replace("Event",""),"(?!^)[A-Z]"," $0")+"   ·   "+when});
  }
  return rows;
 }
 void SourcePanel(StackPanel s,Window w,bool github){
  var key=github?"github.txt":"feed.txt";var path=Path.Combine(dataDir,key);
  var hint=github?"Public GitHub username":"HTTPS address for an RSS or Atom feed";
  var info=Txt(hint,14,muted);info.TextWrapping=TextWrapping.Wrap;info.Margin=new Thickness(4,3,0,8);s.Children.Add(info);
  var input=Input(hint);AutomationProperties.SetName(input,hint);input.MaxLength=768;
  if(File.Exists(path))input.Text=File.ReadAllText(path).Trim();
  s.Children.Add(Boxed(input,7));var tools=new Tiles{Columns=3};s.Children.Add(tools);
  var list=new StackPanel();var scroll=new ScrollViewer{Content=list,Height=Math.Max(135,Math.Min(375,Usable-300)),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};
  new WheelMotion(scroll);s.Children.Add(scroll);int version=0;
  Action load=async delegate{
   var q=input.Text.Trim();int token=++version;
   if(github?!Regex.IsMatch(q,@"^[A-Za-z0-9-]{1,39}$"):PublicAddress(q)==null){info.Text=hint;return;}
   info.Text="Loading…";list.Children.Clear();
   try{
    var results=github?await GetActivity(q):ParseFeed(await ReadPublic(q));
    if(fly!=w||version!=token)return;
    info.Text=results.Count==0?"No public items found":results.Count+" recent items   ·   "+DateTime.Now.ToString("HH:mm");
    foreach(var entry in results){
     var group=new StackPanel{Width=303};var title=Txt(entry.title,14);title.TextWrapping=TextWrapping.Wrap;title.MaxHeight=60;
     group.Children.Add(title);group.Children.Add(Txt(entry.extra,12,muted));
     var btn=Btn(group,()=>Run(entry.url));btn.ToolTip=entry.url;list.Children.Add(btn);
    }
    scroll.ScrollToTop();
   }catch{if(token==version)info.Text="Could not load. Check the address or try later.";}
  };
  input.KeyDown+=delegate(object o,System.Windows.Input.KeyEventArgs e){if(e.Key==System.Windows.Input.Key.Enter)load();};
  tools.Children.Add(Btn("Load",load,true));
  tools.Children.Add(Btn("Save",delegate{
   string q=input.Text.Trim();
   if(github?!Regex.IsMatch(q,@"^[A-Za-z0-9-]{1,39}$"):PublicAddress(q)==null){info.Text=hint;return;}
   if(!github&&PublicAddress(q).Query.Length>0){info.Text="Save only public feeds without query strings.";return;}
   StoreList(key,new[]{q});load();
  }));
  tools.Children.Add(Btn("Forget",delegate{version++;if(File.Exists(path))File.Delete(path);input.Clear();list.Children.Clear();info.Text=hint;}));
  if(input.Text.Length>0)w.Loaded+=delegate{load();};
 }
 public class Quota{public string name{get;set;} public Interval[] windows{get;set;}}
 public class Interval{public string label{get;set;}public double used{get;set;}public double? of{get;set;}public string resets_at{get;set;}}
 public class Quotas{public Quota[] accounts{get;set;}}
 static Quota[] ReadQuota(string json){
  var parser=new JavaScriptSerializer();
  if(json.TrimStart().StartsWith("["))return parser.Deserialize<Quota[]>(json);
  var many=parser.Deserialize<Quotas>(json);
  return many.accounts??new[]{parser.Deserialize<Quota>(json)};
 }
 void LimitsPanel(StackPanel s,Window w){
  string key="quota-source.txt",file=Path.Combine(dataDir,key);
  string location=File.Exists(file)?File.ReadAllText(file).Trim():"";
  var buttons=new Tiles{Columns=3};s.Children.Add(buttons);
  var hint=Txt("Choose a local JSON file with account usage.",14,muted);hint.TextWrapping=TextWrapping.Wrap;hint.Margin=new Thickness(4,6,0,6);s.Children.Add(hint);
  var list=new StackPanel();var scroll=new ScrollViewer{Content=list,Height=Math.Max(180,Math.Min(350,Usable-260)),VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(scroll);s.Children.Add(scroll);
  DateTime read=DateTime.MinValue;
  Action update=delegate{
   if(String.IsNullOrEmpty(location))return;
   try{
    var fi=new FileInfo(location);if(!fi.Exists||fi.Length>1048576)throw new InvalidDataException();
    if(read==fi.LastWriteTimeUtc)return;
    var accounts=ReadQuota(File.ReadAllText(location));list.Children.Clear();
    foreach(var account in accounts.Where(a=>a!=null&&a.windows!=null).Take(24)){
     Section(list,account.name??"Account");
     foreach(var window in account.windows.Where(n=>n!=null).Take(10)){
      double max=window.of??100;if(max<=0||window.used<0)continue;
      double left=Math.Max(0,100-window.used*100/max);
      var row=new StackPanel();row.Children.Add(Pair(Txt(window.label??"Budget",14),Txt(left.ToString("0.#")+"% left",14,Pale)));
      row.Children.Add(new ProgressBar{Maximum=100,Value=left,Height=6,Margin=new Thickness(0,6,0,6),Foreground=Pink,Background=rim});
      string reset=window.resets_at;long unix;
      if(long.TryParse(reset,out unix)&&unix>0&&unix<253402300800)reset=new DateTime(1970,1,1,0,0,0,DateTimeKind.Utc).AddSeconds(unix).ToLocalTime().ToString("g");
      row.Children.Add(Txt(window.used+" of "+max+(String.IsNullOrEmpty(reset)?"":"   ·   Resets "+reset),13,muted));
      list.Children.Add(Boxed(row,10));
     }
    }
    if(list.Children.Count==0)throw new InvalidDataException();
    read=fi.LastWriteTimeUtc;hint.Text=fi.Name+"   ·   Last updated "+fi.LastWriteTime.ToString("g");
   }catch{list.Children.Clear();read=DateTime.MinValue;hint.Text="Choose a valid usage JSON file up to 1 MB.";}
  };
  buttons.Children.Add(Btn("Choose file",delegate{
   var dlg=new Microsoft.Win32.OpenFileDialog{Filter="Usage JSON|*.json"};
   choosing=true;
   try{if(dlg.ShowDialog(w)==true&&!dlg.FileName.StartsWith(@"\\")){
    location=dlg.FileName;read=DateTime.MinValue;update();if(read!=DateTime.MinValue)StoreList(key,new[]{location});
   }}finally{choosing=false;}
  },true));
  buttons.Children.Add(Btn("Refresh",delegate{read=DateTime.MinValue;update();}));
  buttons.Children.Add(Btn("Forget",delegate{location="";if(File.Exists(file))File.Delete(file);list.Children.Clear();hint.Text="Source removed.";}));
  update();Later(w,update,4500);
 }
}
