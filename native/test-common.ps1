# Live smoke test for this computer at 125% scale with Leva running. Moves the pointer and checks inline panels.
if (-not ("LCheck" -as [type])) {
Add-Type @"
using System;
using System.Runtime.InteropServices;
public class LCheck{[DllImport("user32.dll")]public static extern void mouse_event(int code,int x,int y,int data,UIntPtr extra);public static IntPtr ByName(string t){return FindWindow(null,t);}
[DllImport("user32.dll",CharSet=CharSet.Unicode)]public static extern IntPtr FindWindow(string name,string title);
[DllImport("user32.dll")]public static extern void keybd_event(byte key,byte scan,uint flags,UIntPtr extra);
[DllImport("user32.dll")]public static extern bool PostMessage(IntPtr w,int msg,IntPtr a,IntPtr b);
[DllImport("user32.dll")]static extern IntPtr WindowFromPoint(long pos);
public static bool On(int x,int y,IntPtr w){return w==WindowFromPoint(((long)y<<32)+x);}
}
"@
}
$bar=[LCheck]::ByName('Leva Flow Desktop')
function Test-LevaPanel($title){
 Start-Sleep -Milliseconds 850
 $fly=[LCheck]::ByName("Leva · $title")
 "$title $fly"
 if($fly -ne 0){[void][LCheck]::PostMessage($fly,16,0,0);Start-Sleep -Milliseconds 250}
}
Add-Type -AssemblyName System.Windows.Forms
$ratio=[Windows.Forms.Screen]::PrimaryScreen.Bounds.Width/1536;$start=[Windows.Forms.Cursor]::Position

function Move-LevaPointer($x,$y,$ms){
 [Windows.Forms.Cursor]::Position=New-Object Drawing.Point([int]($ratio*$x),[int]($ratio*$y)); Start-Sleep -Milliseconds $ms
}
function Invoke-LevaClick($x){
 Move-LevaPointer $x 862 350
 Move-LevaPointer $x 830 70
 if(![LCheck]::On([int]($x*$ratio),[int](830*$ratio),$bar)){throw "bar missed $x"}
 [LCheck]::mouse_event(2,0,0,0,0);Start-Sleep -Milliseconds 45;[LCheck]::mouse_event(4,0,0,0,0)
}
function Show-LevaState($name,$ms){
 Start-Sleep -Milliseconds $ms
 "$name "+[LCheck]::ByName("Leva · $name")
}

Add-Type -AssemblyName UIAutomationClient,UIAutomationTypes
function Find-ControlElement($name){
 $c=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,$name)
 $root.FindFirst([Windows.Automation.TreeScope]::Descendants,$c)
}
function Press-ControlButton($name){
 $el=Find-ControlElement $name
 if(!$el){throw "Missing $name"}
 if(!$el.Current.IsEnabled){throw "Disabled $name"}
 $el.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
 Start-Sleep -Milliseconds 420
}
function Start-PanelCheck {
 Start-Process -WindowStyle Hidden -FilePath "$PSScriptRoot/Leva.exe" -ArgumentList "--panel Controls" -Wait;Start-Sleep -Milliseconds 900
 $script:h=[LCheck]::ByName('Leva · Controls')
 if($h -eq [IntPtr]::Zero){throw 'No controls'}
 $script:root=[Windows.Automation.AutomationElement]::FromHandle($h)
}
function Read-Status {
 $root.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.Condition]::TrueCondition)|ForEach-Object {$_.Current.Name}|Where-Object {$_ -match '^(Wi-Fi   ·|Bluetooth   ·|Paired   ·|Scanning for|No pairable|\d+ visible|\d+ nearby|Turn off$|Turn on$|Reading paired|Looking for|Could not read|Checking devices|Windows denied|Access denied|Bluetooth is off|Default audio output|Output muted|Available power plans|Refresh$|‹  Back|Cancel$|Operation failed|Windows radio control|Radio change denied)'}
}
function Finish-PanelCheck {Move-LevaPointer 1200 160 700;[Windows.Forms.Cursor]::Position=$start}

$ErrorActionPreference="Stop"
function Find-Action($label){
 $condition=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Button)
 $root.FindAll([Windows.Automation.TreeScope]::Descendants,$condition)|Where-Object {$_.Current.Name.EndsWith(" · "+$label)}|Select-Object -First 1
}

