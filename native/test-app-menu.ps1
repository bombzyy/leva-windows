. "$PSScriptRoot/test-common.ps1"
$label='LevaFixture'+[Guid]::NewGuid().ToString("N").Substring(0,6)
$exe=Join-Path $env:TEMP "$label.exe"
$dir=Join-Path $env:TEMP $label
New-Item -ItemType Directory -Path $dir |Out-Null
$src=Join-Path $dir 'App.cs'
@"
using System;
using System.Windows.Forms;
class Fixture{
 [STAThread] static void Main(){
  var f=new Form{Text="$label",Width=320,Height=160};
  var timer=new Timer{Interval=22000};timer.Tick+=delegate{f.Close();};timer.Start();
  Application.Run(f);
 }
}
"@|Set-Content -LiteralPath $src
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe "/out:$exe" /r:System.Windows.Forms.dll $src
if($LASTEXITCODE){throw "Fixture build failed"}
$fixture=Start-Process -FilePath $exe -PassThru
try{
 Start-Sleep -Milliseconds 650
 Move-LevaPointer 650 862 1700
 Move-LevaPointer 650 600 100
 Start-PanelCheck
 $item=Find-ControlElement ("Running app "+$label)
 if(!$item){throw 'Fixture not listed in Running apps'}
 $b=$item.Current.BoundingRectangle
 $x=[int]($b.Left+$b.Width/2);$y=[int]($b.Top+$b.Height/2)
 Move-LevaPointer ($x/$ratio) ($y/$ratio) 150
 if(![LCheck]::On($x,$y,$h)){throw "Pointer mismatch"}
 [LCheck]::mouse_event(8,0,0,0,0);[LCheck]::mouse_event(16,0,0,0,0)
 Start-Sleep -Milliseconds 480
 $desktop=[Windows.Automation.AutomationElement]::RootElement
 $menuItem=$null
 foreach($candidate in $desktop.FindAll([Windows.Automation.TreeScope]::Children,[Windows.Automation.Condition]::TrueCondition)){
  if($candidate.Current.ProcessId -ne $root.Current.ProcessId){continue}
  $c=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,'End app')
  $menuItem=$candidate.FindFirst([Windows.Automation.TreeScope]::Descendants,$c)
  if($menuItem){break}
 }
 if(!$menuItem){throw 'No End app action'}
 $menuItem.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
 if(!$fixture.WaitForExit(2200)){throw 'Fixture still running'}
 Start-Sleep -Milliseconds 300
 [void][LCheck]::PostMessage($bar,0x8041,2,0)
 Start-Sleep -Milliseconds 900
 if([LCheck]::ByName('Leva · Controls') -eq [IntPtr]::Zero){throw 'Controls remained locked after End app'}
 'Running apps right-click, End app and reopening Controls passed'
}finally{
 if(!$fixture.HasExited){[void]$fixture.CloseMainWindow();[void]$fixture.WaitForExit(2000)}
 Finish-PanelCheck
 Remove-Item -LiteralPath $src
 if($fixture.HasExited){Remove-Item -LiteralPath $exe}
}
