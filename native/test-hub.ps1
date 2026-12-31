. "$PSScriptRoot/test-common.ps1"
$checks=[ordered]@{
 'Notifications'='Windows center'
 'Weather'='Find city'
 'More'='Pick screen color'
 'Pocket'='Make QR'
 'Feeds'='Forget'
 'GitHub'='Load'
 'Wallpaper'='Browse'
 'Limits'='Choose file'
 'Drives'='Refresh'
}
foreach($page in $checks.Keys){
 try{
  Move-LevaPointer 826 628 150
  Start-Process -FilePath "$PSScriptRoot/Leva.exe" -WindowStyle Hidden -ArgumentList "--panel $page" -Wait
  Start-Sleep -Milliseconds 900
  $h=[LCheck]::ByName("Leva · $page")
  if($h -eq [IntPtr]::Zero){throw "Missing $page"}
  $root=[Windows.Automation.AutomationElement]::FromHandle($h)
  if(!(Find-ControlElement $checks[$page])){throw "Missing action for $page"}
  "$page passed"
 }finally{Finish-PanelCheck}
}
