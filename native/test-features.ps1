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

foreach($page in 'Screen time','Stopwatch','Planner','Displays','Personalize','Clips','Windows','Performance'){
 try{
 Open-Page $page
 if($page -eq "Screen time"){
 if(!(Find-ControlElement "Clear history")){throw "Screen time missing"}
 }
 if($page -eq "Stopwatch"){
 if(!(Find-ControlElement "Lap") -or !(Find-ControlElement "Reset")){throw "Stopwatch missing"}
 }
 if($page -eq "Planner"){
 foreach($label in "Add task","Daily habit","Import ICS"){if(!(Find-ControlElement $label)){throw "Missing $label"}}
 }
 if($page -eq "Displays"){
 foreach($i in 1..20){if((Read-Page) -match 'No DDC|Monitor brightness'){break};Start-Sleep -Milliseconds 400}
 $state=(Read-Page) -match 'No DDC|Monitor brightness'
 if(!$state){throw "Display query failed"}
 $state
 }
 if($page -eq "Performance"){
 foreach($i in 1..20){if((Read-Page) -match 'GB free'){break};Start-Sleep -Milliseconds 600}
 if(@((Read-Page) -match '%$').Count -lt 2){throw "Missing counters"}
 if(!((Read-Page) -match 'GB free')){throw "Storage missing"}
 }
 if($page -eq "Personalize"){
 if(!(Find-ControlElement "Move Quiet down")){throw "Quick settings missing"}
 if(!(Find-ControlElement "Pin application")){throw "Dock settings missing"}
 }
 if($page -eq "Clips"){
 foreach($name in "History","Open image","Paste image","Take a snip"){if(!(Find-ControlElement $name)){throw "Missing $name"}}
 }
 if($page -eq "Windows"){
 if(!((Read-Page) -match '^Switch to ')){throw "Windows missing"}
 $box=Find-ControlElement "Filter windows"
 $field=$box.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern)
 $field.SetValue('xyz-no-match-x');Start-Sleep -Milliseconds 300
 if(!(Find-ControlElement 'No matching windows')){throw 'Filter failed'}
 $field.SetValue('');Start-Sleep -Milliseconds 300
 if(!((Read-Page) -match '^Switch to ')){throw 'Filter reset failed'}
 }
 "$page passed"
 }finally{Finish-PanelCheck}
}
