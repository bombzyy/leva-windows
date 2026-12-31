using System;
using System.Windows.Interop;
using System.Runtime.InteropServices;
using System.Windows.Threading;
partial class Leva {
 delegate IntPtr WinShortcut(int code,IntPtr message,IntPtr data);
 [DllImport(u,SetLastError=true)]static extern IntPtr SetWindowsHookEx(int kind,WinShortcut callback,IntPtr module,uint thread);
 [DllImport(u)]static extern IntPtr CallNextHookEx(IntPtr handle,int code,IntPtr message,IntPtr data);
 [DllImport(u)]static extern bool UnhookWindowsHookEx(IntPtr handle);
 [DllImport("kernel32.dll")]static extern IntPtr GetModuleHandle(string name);
 IntPtr shortcutHandle;
 WinShortcut shortcut;
 int heldWin;
 bool chord;
 const uint marker=0x4C455641;
 void InstallShortcut(){
  shortcut=WinPressed;
  shortcutHandle=SetWindowsHookEx(13,shortcut,GetModuleHandle(null),0);
  Log("Start shortcut registered="+(shortcutHandle!=IntPtr.Zero));
 }
 IntPtr WinPressed(int code,IntPtr message,IntPtr data){
  if(code>=0&&!shuttingDown&&Marshal.ReadInt32(data,16)!=marker){
   int key=Marshal.ReadInt32(data);
   bool up=(Marshal.ReadInt32(data,8)&128)!=0;
   if(key==91||key==92){
    if(!up){
     if(heldWin==0){
      heldWin=key;
      chord=GetAsyncKeyState(16)<0||GetAsyncKeyState(17)<0||GetAsyncKeyState(18)<0;
     }else if(heldWin!=key)chord=true;
    }else if(heldWin==key){
     heldWin=0;
     if(!chord&&!choosing&&!snipping&&tiles.Count>0){
      // Mask Start only for a standalone release. Let Windows process all chords.
      var tag=new UIntPtr(marker);
      keybd_event(0xE8,0,0,tag);keybd_event(0xE8,0,2,tag);
      keybd_event((byte)key,(byte)Marshal.ReadInt32(data,4),3,tag);
      Dispatcher.BeginInvoke(new Action(ToggleLauncher),DispatcherPriority.Input);
      return new IntPtr(1);
     }
    }
   }else if(heldWin!=0)chord=true;
  }
  return CallNextHookEx(shortcutHandle,code,message,data);
 }
 void ToggleLauncher(){
  if(shuttingDown||choosing||snipping||tiles.Count==0)return;
  if(fly!=null&&fly.Title=="Leva · Start"){
   if(collapsing){collapsing=false;sheet.IsHitTestVisible=true;leaveAt=0;tracking=false;StartFrames();}
   else Fold();
   return;
  }
  dismissedTitle=null;
  OpenPanel("Start",tiles[0].x);
  if(fly!=null)SetForegroundWindow(new WindowInteropHelper(fly).Handle);
 }
}
