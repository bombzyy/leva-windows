. "$PSScriptRoot/test-common.ps1"
$label='Leva tray test '+[guid]::NewGuid().ToString('N').Substring(0,6)
$flag=Join-Path $env:TEMP ($label+'.txt')
$fixture=Start-Job -ArgumentList $label,$flag -ScriptBlock {
 param($label,$flag)
 Add-Type -AssemblyName System.Windows.Forms
 $icon=New-Object System.Windows.Forms.NotifyIcon
 $icon.Icon=[Drawing.SystemIcons]::Information
 $icon.Text=$label
 $icon.add_MouseClick({param($source,$eventArgs) Add-Content -LiteralPath $flag -Value $eventArgs.Button.ToString()})
 $icon.add_MouseDoubleClick({param($source,$eventArgs) Add-Content -LiteralPath $flag -Value "Double"})
 $menu=New-Object System.Windows.Forms.ContextMenuStrip
 [void]$menu.Items.Add("Leva test")
 $menu.add_Opened({Add-Content -LiteralPath $flag -Value "Menu";$menu.Close()})
 $icon.ContextMenuStrip=$menu
 $timer=New-Object Windows.Forms.Timer
 $timer.Interval=400
 $timer.add_Tick({if(!(Test-Path -LiteralPath $flag) -or (Get-Date) -gt $deadline){[Windows.Forms.Application]::ExitThread()}})
 $deadline=(Get-Date).AddSeconds(45)
 try{
  $icon.Visible=$true;Set-Content -LiteralPath $flag -Value "Ready"
  $timer.Start();[Windows.Forms.Application]::Run()
 }finally{$icon.Visible=$false;$icon.Dispose();$menu.Dispose()}
}
try{
 foreach($i in 1..50){if(Test-Path -LiteralPath $flag){break};Start-Sleep -Milliseconds 200}
 if(!(Test-Path -LiteralPath $flag)){Receive-Job $fixture;throw "Fixture unavailable"}
 foreach($action in 'Open','Menu'){
  Move-LevaPointer 620 610 180
  if([LCheck]::ByName('Leva · Tray') -eq [IntPtr]::Zero){[void][LCheck]::PostMessage($bar,0x8041,3,0)}
  Start-Sleep -Milliseconds 650
  $h=[LCheck]::ByName('Leva · Tray')
  if($h -eq [IntPtr]::Zero){throw "Tray did not appear"}
  $root=[Windows.Automation.AutomationElement]::FromHandle($h)
  $el=$null
  foreach($i in 1..30){$el=Find-ControlElement ("Tray app "+$label);if($el){break};Start-Sleep -Milliseconds 220}
  if(!$el){throw "Fixture not found"}
  $field=(Find-ControlElement 'Filter tray icons').GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
  $field.SetValue($label);Start-Sleep -Milliseconds 300
  if($action -eq "Open"){
   Press-ControlButton ("Pin to pill "+$label)
   if(!(Find-ControlElement ("Remove from pill "+$label))){throw "Pin did not stick"}
   Press-ControlButton ("Remove from pill "+$label)
   if(!(Find-ControlElement ("Pin to pill "+$label))){throw "Unpin failed"}
   "Pin and unpin passed"
  }
  if($action -eq "Open"){Press-ControlButton ("Tray app "+$label)}else{Press-ControlButton "···"}
  Start-Sleep -Milliseconds 2700
  $events=Get-Content -LiteralPath $flag
  "Test $action events $events"
  if($action -eq "Open" -and !($events -match 'Left|Double')){throw 'No activation from fixture'}
  if($action -eq "Menu" -and !($events -match 'Right|Menu')){throw 'No menu event'}
  Start-Sleep -Milliseconds 1900
  if($action -eq "Open"){
   Move-LevaPointer 650 600 120
   Start-PanelCheck;Press-ControlButton 'Background apps'
   if(!(Find-ControlElement ("Background app "+$label))){throw "Unpinned app missing"}
   "Unpinned background app passed"
   Move-LevaPointer 1200 160 850
  }
 }
}finally{
 if(Test-Path -LiteralPath $flag){Remove-Item -LiteralPath $flag}
 Wait-Job $fixture -Timeout 3|Out-Null
 Stop-Job $fixture;Remove-Job $fixture;Finish-PanelCheck
}
