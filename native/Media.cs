using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using System.Threading.Tasks;
using Windows.Media.Control;
partial class Leva {
 GlobalSystemMediaTransportControlsSessionManager media;
 async void MediaCard(StackPanel parent,Window window){
  if(testing)return;
  var area=new StackPanel();
  parent.Children.Add(area);
  try{
   if(media==null)media=await GlobalSystemMediaTransportControlsSessionManager.RequestAsync().AsTask();
   if(fly!=window||media==null)return;
   GlobalSystemMediaTransportControlsSession session=null;
   var title=Txt("Now playing",15);
   var artist=Txt("",12,muted);
   var text=new StackPanel{VerticalAlignment=VerticalAlignment.Center};
   text.Children.Add(title);text.Children.Add(artist);
   var controls=new StackPanel{Orientation=Orientation.Horizontal};
   var play=Symbol("\uE768",17,Pale);
   Func<int,Task> send=async command=>{
    if(session==null)return;
    try{
     if(command<0)await session.TrySkipPreviousAsync().AsTask();
     else if(command>0)await session.TrySkipNextAsync().AsTask();
     else await session.TryTogglePlayPauseAsync().AsTask();
    }catch{artist.Text="Player unavailable";}
   };
   var prev=Btn(Symbol("\uE892",15,Brushes.White),async delegate{await send(-1);});
   var toggle=Btn(play,async delegate{await send(0);});
   var next=Btn(Symbol("\uE893",15,Brushes.White),async delegate{await send(1);});
   controls.Children.Add(prev);controls.Children.Add(toggle);controls.Children.Add(next);
   var contents=new StackPanel();contents.Children.Add(Pair(text,controls));
   var seek=new Slider{Height=20,Minimum=0,Maximum=1,IsMoveToPointEnabled=true,Visibility=Visibility.Collapsed,ToolTip="Seek"};
   System.Windows.Automation.AutomationProperties.SetName(seek,"Seek");
   bool setting=false;var wait=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(190)};
   GlobalSystemMediaTransportControlsSession pending=null;
   seek.ValueChanged+=delegate{if(setting)return;pending=session;wait.Stop();wait.Start();};
   wait.Tick+=async delegate{
    wait.Stop();
    if(fly!=window||pending==null||pending!=session)return;
    try{await pending.TryChangePlaybackPositionAsync(TimeSpan.FromSeconds(seek.Value).Ticks).AsTask();}catch{artist.Text="Seeking unavailable";}
   };
   window.Closed+=delegate{wait.Stop();};contents.Children.Add(seek);
   var block=Boxed(contents,9);area.Children.Add(block);
   bool reading=false;
   Action update=async delegate{
    if(reading||fly!=window)return;
    reading=true;
    try{
     session=media.GetCurrentSession();
     block.Visibility=session==null?Visibility.Collapsed:Visibility.Visible;
     if(session==null)return;
     var info=session.GetPlaybackInfo();
     play.Text=info.PlaybackStatus==GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing?"\uE769":"\uE768";
     if(!seek.IsMouseCaptureWithin&&!wait.IsEnabled){
      setting=true;
      try{
       var timing=session.GetTimelineProperties();
       seek.Visibility=info.Controls.IsPlaybackPositionEnabled&&timing.EndTime>timing.StartTime?Visibility.Visible:Visibility.Collapsed;
       if(seek.Visibility==Visibility.Visible){
        seek.Minimum=timing.StartTime.TotalSeconds;seek.Maximum=timing.EndTime.TotalSeconds;
        seek.Value=timing.Position.TotalSeconds;
       }
      }catch{seek.Visibility=Visibility.Collapsed;}finally{setting=false;}
     }
     prev.IsEnabled=info.Controls.IsPreviousEnabled;
     next.IsEnabled=info.Controls.IsNextEnabled;toggle.IsEnabled=info.Controls.IsPlayPauseToggleEnabled;
     var track=await session.TryGetMediaPropertiesAsync().AsTask();
     if(track==null||fly!=window)return;
     title.Text=track.Title;artist.Text=track.Artist;
    }catch{block.Visibility=Visibility.Collapsed;}finally{reading=false;}
   };
   update();Later(window,update,1500);
  }catch{area.Visibility=Visibility.Collapsed;}
 }
}
