using System;
using System.IO;
using System.Data.OleDb;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Controls;
using Microsoft.Win32;
using Path=System.IO.Path;
partial class Leva {
 static void AddGames(List<Link> apps){
  try{
   var home=Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam","SteamPath",null) as string;
   if(String.IsNullOrEmpty(home))return;
   var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase){home};
   var index=Path.Combine(home,"steamapps","libraryfolders.vdf");
   if(File.Exists(index))foreach(Match m in Regex.Matches(File.ReadAllText(index),"\"path\"\\s+\"([^\"]+)\"")){
    var dir=m.Groups[1].Value.Replace(@"\\",@"\");if(Regex.IsMatch(dir,@"^[A-Za-z]:\\"))roots.Add(dir);
   }
   foreach(string root in roots){
    var folder=Path.Combine(root,"steamapps");if(!Directory.Exists(folder))continue;
    foreach(string f in Directory.EnumerateFiles(folder,"appmanifest_*.acf"))try{
     string text=File.ReadAllText(f);
     var id=Regex.Match(text,"\"appid\"\\s+\"([0-9]+)\"").Groups[1].Value;
     string name=Regex.Match(text,"\"name\"\\s+\"([^\"]+)\"").Groups[1].Value.Trim();
     if(id.Length==0||id=="228980"||name.Length==0||apps.Any(a=>a.name.Equals(name,StringComparison.OrdinalIgnoreCase)))continue;
     apps.Add(new Link{name=name,path="steam://rungameid/"+id});
    }catch(IOException){}
   }
  }catch(Exception e){Log("Steam catalog "+e.GetType().Name);}
 }
 static List<string> SearchFiles(string phrase){
  var results=new List<string>();
  if(phrase.Length<2||phrase.Length>90||!Regex.IsMatch(phrase,@"^[\p{L}\p{N} ._()+'-]+$"))return results;
  string term=phrase.Replace("'","''").Replace("_","[_]");
  using(var connection=new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';")){
   connection.Open();
   using(var cmd=connection.CreateCommand()){
    cmd.CommandText="SELECT TOP 18 System.ItemPathDisplay FROM SYSTEMINDEX WHERE scope='file:' AND System.FileName LIKE '%"+term+"%' ORDER BY System.DateModified DESC";
    cmd.CommandTimeout=4;
    using(var reader=cmd.ExecuteReader())while(reader.Read()){
     var path=reader[0] as string;
     if(path!=null&&Regex.IsMatch(path,@"^[a-zA-Z]:\\"))results.Add(path);
    }
   }
  }
  return results;
 }
 int lookup;
 async void ListFiles(StackPanel host,string phrase){
  int token=++lookup;var owner=fly;
  var info=Txt("Searching Windows index…",14,muted);host.Children.Add(info);
  if(phrase.Length<2){info.Text="Type files followed by at least two letters.";return;}
  try{
   await Task.Delay(260);
   if(token!=lookup||fly!=owner)return;
   var found=await Task.Run(()=>SearchFiles(phrase));
   if(token!=lookup||fly!=owner)return;
   info.Text=found.Count==0?"No indexed matches":"Indexed results   ·   "+found.Count;
   foreach(var path in found){
    var row=new StackPanel{Width=500};row.Children.Add(Txt(Path.GetFileName(path),15));
    row.Children.Add(Txt(Path.GetDirectoryName(path),12,muted));
    var btn=Btn(row,()=>Run(path));btn.ToolTip=path;host.Children.Add(btn);
   }
  }catch{info.Text="Windows Search index unavailable";}
 }
}
