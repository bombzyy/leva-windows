. "$PSScriptRoot/test-common.ps1"

function Open-Page($page){
 Start-Process -WindowStyle Hidden -FilePath "$PSScriptRoot/Leva.exe" -ArgumentList "--panel Start" -Wait;Start-Sleep -Milliseconds 850
 $h=[LCheck]::ByName('Leva · Start')
 if($h -eq [IntPtr]::Zero){throw 'No Start'}
 $script:root=[Windows.Automation.AutomationElement]::FromHandle($h)
 $condition=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::ControlTypeProperty,[Windows.Automation.ControlType]::Edit)
 $box=$root.FindFirst([Windows.Automation.TreeScope]::Descendants,$condition)
 $field=$box.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
 $field.SetValue($page);Start-Sleep -Milliseconds 300
 Press-ControlButton "Open   ·   $page"
 Start-Sleep -Milliseconds 650
 $h=[LCheck]::ByName("Leva · $page")
 if($h -eq [IntPtr]::Zero){throw "Missing $page"}
 $script:root=[Windows.Automation.AutomationElement]::FromHandle($h)
}
function Read-Page{
 $root.FindAll([Windows.Automation.TreeScope]::Descendants,[Windows.Automation.Condition]::TrueCondition)|ForEach-Object {$_.Current.Name}|Where-Object {$_}
}

try{
 Open-Page Clips;Press-ControlButton 'Take a snip';Start-Sleep -Milliseconds 550
 $handle=[LCheck]::ByName("Leva snip")
 if($handle -eq [IntPtr]::Zero -or ![LCheck]::On([int](500*$ratio),[int](440*$ratio),$handle)){throw 'Snip overlay not active'}
 Move-LevaPointer 500 440 120
 [LCheck]::mouse_event(2,0,0,0,0)
 try{Move-LevaPointer 730 535 180}finally{[LCheck]::mouse_event(4,0,0,0,0)}
 Start-Sleep -Milliseconds 900
 $handle=[LCheck]::ByName('Leva · Clips')
 if($handle -eq [IntPtr]::Zero){throw 'No preview'}
 $root=[Windows.Automation.AutomationElement]::FromHandle($handle)
 Read-Page|Where-Object {$_ -match 'Image preview|Copy image|New snip|Read text|Save to stash'}
 if(!(Find-ControlElement 'Copy image')){throw 'No snapshot'}
Press-ControlButton 'Markup'
$editor=[LCheck]::ByName('Leva markup')
if($editor -eq [IntPtr]::Zero){throw 'Markup missing'}
$root=[Windows.Automation.AutomationElement]::FromHandle($editor)
Press-ControlButton 'Highlight'
Press-ControlButton 'Undo'
Press-ControlButton 'Done'
if([LCheck]::ByName('Leva markup') -ne [IntPtr]::Zero){throw 'Editor failed to close'}
'Markup controls passed'
}finally{
 if([LCheck]::ByName('Leva markup') -ne [IntPtr]::Zero){[void][LCheck]::PostMessage([LCheck]::ByName('Leva markup'),16,0,0)}
 if([LCheck]::ByName('Leva snip') -ne [IntPtr]::Zero){[void][LCheck]::PostMessage([LCheck]::ByName('Leva snip'),16,0,0)}
 Finish-PanelCheck
}
Get-Content "$PSScriptRoot/session.log" -Tail 6
