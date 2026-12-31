. "$PSScriptRoot/test-common.ps1"
try{
 Move-LevaPointer 635 560 140
 Start-PanelCheck
 foreach($page in 'Wi-Fi','Bluetooth','Sound','Power'){
  Press-ControlButton $page
  Start-Sleep -Milliseconds 280
  $left=(Find-ControlElement '‹  Back').Current.BoundingRectangle
  $title=(Find-ControlElement "$page detail heading").Current.BoundingRectangle
  $right=(Find-ControlElement 'Refresh').Current.BoundingRectangle
  if(!$title -or $title.Width -lt 20 -or $left.Right -ge $title.Left -or $title.Right -ge $right.Left){throw "Overlap on $page $left $title $right"}
  "$page gaps "+[int]($title.Left-$left.Right)+" / "+[int]($right.Left-$title.Right)
  Press-ControlButton '‹  Back'
  Start-Sleep -Milliseconds 180
 }
 Press-ControlButton "Background apps"
 Press-ControlButton "Running apps"
}finally{Finish-PanelCheck}
