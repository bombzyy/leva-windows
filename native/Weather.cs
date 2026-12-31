using System;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using Path=System.IO.Path;
using Tiles=System.Windows.Controls.Primitives.UniformGrid;
partial class Leva {
 public class Place{public string name {get;set;} public string admin1 {get;set;} public string country {get;set;} public double latitude {get;set;} public double longitude {get;set;} }
 public class Matches{public Place[] results {get;set;} }
 public class NowWeather{public double temperature_2m {get;set;} public double apparent_temperature {get;set;} public double wind_speed_10m {get;set;} public int weather_code {get;set;} public int relative_humidity_2m {get;set;} }
 public class DaysWeather{public string[] time {get;set;} public int[] weather_code {get;set;} public double[] temperature_2m_max {get;set;} public double[] temperature_2m_min {get;set;} public int?[] precipitation_probability_max {get;set;} }
 public class Outlook{public NowWeather current {get;set;} public DaysWeather daily {get;set;} }
 public class Sky{public Place city {get;set;} public Outlook forecast {get;set;} public long fetched {get;set;} public bool imperial {get;set;} }
 static readonly HttpClient web=new HttpClient{Timeout=TimeSpan.FromSeconds(12),MaxResponseContentBufferSize=1024*1024};
 static readonly CultureInfo invariant=CultureInfo.InvariantCulture;
 static async Task<T> JsonRequest<T>(string url){
  string response=await web.GetStringAsync(url).ConfigureAwait(false);
  return new JavaScriptSerializer().Deserialize<T>(response);
 }
 static async Task<Place[]> Cities(string name){
  var res=await JsonRequest<Matches>("https://geocoding-api.open-meteo.com/v1/search?count=6&language=en&name="+Uri.EscapeDataString(name.Trim())).ConfigureAwait(false);
  return res.results??new Place[0];
 }
 static async Task<Outlook> Forecast(Place p){
  var data=await JsonRequest<Outlook>("https://api.open-meteo.com/v1/forecast?latitude="+p.latitude.ToString("0.####",invariant)+"&longitude="+p.longitude.ToString("0.####",invariant)+"&current=temperature_2m,apparent_temperature,weather_code,relative_humidity_2m,wind_speed_10m&daily=temperature_2m_max,temperature_2m_min,weather_code,precipitation_probability_max&timezone=auto&forecast_days=7").ConfigureAwait(false);
  if(data.current==null||data.daily==null||data.daily.time==null||data.daily.time.Length!=7)throw new InvalidDataException();
  return data;
 }
 static string SkyLabel(int code){
  if(code==0)return "Clear";if(code==1)return "Mostly clear";if(code==2)return "Partly cloudy";if(code==3)return "Overcast";
  if(code==45||code==48)return "Fog";if(code>=51&&code<60)return "Drizzle";if(code>=60&&code<70)return "Rain";
  if(code>=71&&code<80||code==85||code==86)return "Snow";if(code>=80&&code<85)return "Showers";if(code>=95)return "Thunderstorms";return "Mixed";
 }
 string SkyDegrees(double c){return Math.Round(sky.imperial?c*1.8+32:c).ToString("0")+"°"+(sky.imperial?"F":"C");}
 string weatherFile=Path.Combine(dataDir,"forecast.json");
 Sky sky=new Sky();
 void InitSky(){
  try{if(File.Exists(weatherFile))sky=new JavaScriptSerializer().Deserialize<Sky>(File.ReadAllText(weatherFile))??new Sky();}catch{sky=new Sky();}
 }
 string WeatherTitle(){
  return sky.forecast==null||sky.forecast.current==null||DateTime.UtcNow.Ticks-sky.fetched>TimeSpan.TicksPerHour*3?"Weather":SkyDegrees(sky.forecast.current.temperature_2m);
 }
 void WeatherPanel(StackPanel s,Window w){
  var filter=Input("City name");filter.MaxLength=80;AutomationProperties.SetName(filter,"City name");
  var info=Txt("Enter a city to search Open-Meteo.",13,muted);info.Margin=new Thickness(5,6,0,6);info.TextWrapping=TextWrapping.Wrap;
  var body=new StackPanel();var sc=new ScrollViewer{Height=Math.Max(160,Math.Min(378,Usable-300)),Content=body,VerticalScrollBarVisibility=ScrollBarVisibility.Hidden};new WheelMotion(sc);
  var footer=new Tiles{Columns=3};int token=0;
  Action save=delegate{
   try{Directory.CreateDirectory(dataDir);File.WriteAllText(weatherFile,new JavaScriptSerializer().Serialize(sky));}catch{info.Text="Unable to save weather here.";}
  };
  Action draw=delegate{
   body.Children.Clear();sc.ScrollToTop();
   if(sky.city==null||sky.forecast==null){
    var help=Txt("Type a city above and select a result for a seven-day forecast. Only city searches and selected coordinates go to Open-Meteo.",15);help.TextWrapping=TextWrapping.Wrap;
    body.Children.Add(Boxed(help));return;
   }
   var n=sky.forecast.current;var d=sky.forecast.daily;
   var wrap=new StackPanel();
   wrap.Children.Add(Pair(Txt(sky.city.name,19),Txt(SkyDegrees(n.temperature_2m),32,Pale)));
   wrap.Children.Add(Txt(SkyLabel(n.weather_code)+"   ·   Feels like "+SkyDegrees(n.apparent_temperature),15));
   wrap.Children.Add(Txt(n.relative_humidity_2m+"% humidity    ·    "+Math.Round(n.wind_speed_10m*(sky.imperial?.621371:1))+(sky.imperial?" mph":" km/h")+" wind",13,muted));
   body.Children.Add(Boxed(wrap));
   for(int i=0;i<d.time.Length;i++){
    var row=new Grid();var date=DateTime.ParseExact(d.time[i],"yyyy-MM-dd",invariant);
    var value=Txt(SkyDegrees(d.temperature_2m_min[i])+"   "+SkyDegrees(d.temperature_2m_max[i]),13,Pale);
    var label=Txt(date.ToString("ddd")+"    "+SkyLabel(d.weather_code[i])+"   "+(d.precipitation_probability_max[i].HasValue?d.precipitation_probability_max[i]+"%":""),13);
    row=Pair(label,value);row.Margin=new Thickness(9,8,9,8);body.Children.Add(row);
   }
   info.Text="Updated "+new DateTime(sky.fetched,DateTimeKind.Utc).ToLocalTime().ToString("MMM d, HH:mm")+"   ·   Rain probability / low / high";
  };
  Action<Place> fetch=async p=>{
   if(p==null)return;
   int v=++token;info.Text="Updating forecast…";
   try{
    var result=await Forecast(p);if(v!=token||fly!=w)return;
    sky.city=p;sky.forecast=result;sky.fetched=DateTime.UtcNow.Ticks;filter.Clear();draw();save();
   }catch{if(v==token){draw();info.Text=sky.forecast!=null?"Refresh failed. Showing saved forecast.":"Forecast unavailable. Check connection and retry.";}}
  };
  Action search=async delegate{
   if(filter.Text.Trim().Length<2){info.Text="Type at least two letters.";return;}
   int v=++token;info.Text="Looking up cities…";
   try{
    var cities=await Cities(filter.Text);if(v!=token||fly!=w)return;
    body.Children.Clear();sc.ScrollToTop();info.Text=cities.Length>0?"Select a location":"No matching cities";
    foreach(var place in cities){
     string title=String.Join(", ",new[]{place.name,place.admin1,place.country}.Where(x=>!String.IsNullOrEmpty(x)).Distinct());
     var text=Txt(title,14);text.Width=300;
     var button=Btn(text,()=>fetch(place));AutomationProperties.SetName(button,title);body.Children.Add(button);
    }
   }catch{if(v==token)info.Text="City search unavailable. Retry later.";}
  };
  filter.KeyDown+=delegate(object o,System.Windows.Input.KeyEventArgs e){if(e.Key==System.Windows.Input.Key.Enter)search();};
  s.Children.Add(Pair(Boxed(filter,7),Btn("Find city",search,true)));s.Children.Add(info);s.Children.Add(sc);
  footer.Children.Add(Btn("Refresh",()=>fetch(sky.city)));
  footer.Children.Add(Btn("°C / °F",delegate{sky.imperial=!sky.imperial;draw();save();}));
  footer.Children.Add(Btn("Forget city",delegate{token++;sky=new Sky();if(File.Exists(weatherFile))File.Delete(weatherFile);filter.Clear();info.Text="Enter a city to search Open-Meteo.";draw();}));
  s.Children.Add(footer);s.Children.Add(Btn("Weather by Open-Meteo   ↗",()=>Run("https://open-meteo.com/")));
  draw();if(sky.city!=null&&DateTime.UtcNow.Ticks-sky.fetched>TimeSpan.TicksPerMinute*30)w.Loaded+=delegate{fetch(sky.city);};
 }
}
