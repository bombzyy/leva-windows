. "$PSScriptRoot/test-common.ps1"
if(!('StartMonitor' -as [type])){
Add-Type @"
using System;using System.Diagnostics;using System.Runtime.InteropServices;using System.Threading;
public static class StartMonitor{
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out int pid);
 [DllImport("user32.dll")]static extern short GetAsyncKeyState(int key);
 [DllImport("user32.dll")]static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
 public static bool Tap(byte k,int hold){
  keybd_event(k,(byte)(k==91?91:92),1,UIntPtr.Zero);
  Thread.Sleep(hold);keybd_event(k,(byte)(k==91?91:92),3,UIntPtr.Zero);
  var elapsed=Stopwatch.StartNew();int old=-1;
  while(elapsed.ElapsedMilliseconds<700){
   int pid;GetWindowThreadProcessId(GetForegroundWindow(),out pid);
   if(pid!=old&&pid!=0){
    old=pid;try{using(var p=Process.GetProcessById(pid))if(p.ProcessName=="StartMenuExperienceHost")return false;}catch{}
   }
   Thread.Sleep(4);
  }
  return GetAsyncKeyState(k)>=0;
 }
}
"@
}
try{
 Move-LevaPointer 990 600 200
 for($i=0;$i -lt 8;$i++){
  $key=if($i -lt 4){91}else{92}
  $ok=[StartMonitor]::Tap($key,30+($i%3)*40)
  $open=[LCheck]::ByName('Leva · Start') -ne [IntPtr]::Zero
  "$key open=$open shellClearAndKeyReleased=$ok"
  if(!$ok -or $open -ne (($i%2) -eq 0)){throw "Win toggle failed on tap $i"}
 }
}finally{Finish-PanelCheck}
