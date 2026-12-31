. "$PSScriptRoot/test-common.ps1"
try{
 Start-PanelCheck;Press-ControlButton "Wi-Fi"
 foreach($i in 1..50){if(Find-Action Connected){break};Start-Sleep -Milliseconds 250}
 Read-Status|Select-Object -Unique
 $active=Find-Action Connected
 if(!$active){throw "Current network missing"}
 $active.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke();Start-Sleep -Milliseconds 300
 "Connected row opens: "+[bool](Find-ControlElement 'Disconnect')
 $other=Find-Action Join
 if($other){
 $other.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke();Start-Sleep -Milliseconds 300
 "Join form present: "+[bool](Find-ControlElement Connect)
 }
 Press-ControlButton '‹  Back';Press-ControlButton 'Wi-Fi'
 "Cache visible: "+[bool](Find-Action Connected)
 Press-ControlButton '‹  Back';Press-ControlButton Bluetooth
 Read-Status|Select-Object -Unique
 foreach($i in 1..20){
 if((Find-Action Connect) -or (Find-Action Disconnect)){break}
 Start-Sleep -Milliseconds 250
 }
 if(!(Find-Action Connect) -and !(Find-Action Disconnect)){throw "No paired headset action found on this machine"}
 "Direct headset action present"
 Press-ControlButton '‹  Back'
 foreach($page in 'Power','Sound'){
 Press-ControlButton $page;Read-Status|Select-Object -Unique;Press-ControlButton 'Refresh'
 if($page -eq 'Sound'){
 foreach($label in 'Choose output','Microphone','App volume'){
 if(!(Find-ControlElement $label)){throw "Missing $label after refresh"}
 }
 if(!(Find-Action Selected)){throw "Missing selected audio endpoint"}
 }
 Press-ControlButton '‹  Back'
 }
 if([LCheck]::ByName('Leva · Controls') -ne $h){throw "Controls panel changed"}
 "Same Leva panel throughout"
}finally{Finish-PanelCheck}


