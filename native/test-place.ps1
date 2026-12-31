. "$PSScriptRoot/test-common.ps1"
$fixture=Start-Job -ScriptBlock {
 Add-Type -AssemblyName System.Windows.Forms
 $form=New-Object Windows.Forms.Form
 $form.Text='LevaPlacementFixture'
 $form.Width=385;$form.Height=257
 $timer=New-Object Windows.Forms.Timer
 $timer.Interval=25000
 $timer.Add_Tick({$form.Close()});$timer.Start()
 [void]$form.ShowDialog()
}
try{
 foreach($i in 1..30){
 $target=[LCheck]::ByName("LevaPlacementFixture")
 if($target -ne [IntPtr]::Zero){break}
 Start-Sleep -Milliseconds 200
 }
 if($target -eq [IntPtr]::Zero){throw 'Fixture missing'}
 Move-LevaPointer 960 862 1750
 foreach($code in 17,18,32){[LCheck]::keybd_event($code,0,0,0)}
 foreach($code in 32,18,17){[LCheck]::keybd_event($code,0,2,0)}
 Start-Sleep -Milliseconds 850
 $h=[LCheck]::ByName("Leva · Windows")
 if($h -eq [IntPtr]::Zero){throw 'Shortcut unavailable'}
 $root=[Windows.Automation.AutomationElement]::FromHandle($h)
 $box=Find-ControlElement 'Filter windows'
 $box.GetCurrentPattern([Windows.Automation.ValuePattern]::Pattern).SetValue("LevaPlacementFixture")
 Start-Sleep -Milliseconds 400
 $el=Find-ControlElement 'Switch to LevaPlacementFixture'
 if(!$el){throw 'Fixture row missing'}
 $rect=$el.Current.BoundingRectangle
 Move-LevaPointer (($rect.X+40)/$ratio) (($rect.Y+50)/$ratio) 180
 if(![LCheck]::On([int]($rect.X+40),[int]($rect.Y+50),$h)){throw 'Pointer mismatch'}
 [LCheck]::mouse_event(8,0,0,0,0);[LCheck]::mouse_event(16,0,0,0,0)
 Start-Sleep -Milliseconds 400
 $desktop=[Windows.Automation.AutomationElement]::RootElement
 $windows=$desktop.FindAll([Windows.Automation.TreeScope]::Children,[Windows.Automation.Condition]::TrueCondition)
 $item=$null
 foreach($candidate in $windows){
  if($candidate.Current.ProcessId -ne $root.Current.ProcessId){continue}
  $c=New-Object Windows.Automation.PropertyCondition([Windows.Automation.AutomationElement]::NameProperty,'Left half')
  $item=$candidate.FindFirst([Windows.Automation.TreeScope]::Descendants,$c)
  if($item){break}
 }
 if(!$item){throw "Placement menu missing"}
 $item.GetCurrentPattern([Windows.Automation.InvokePattern]::Pattern).Invoke()
 Start-Sleep -Milliseconds 550
 $rect=[Windows.Automation.AutomationElement]::FromHandle($target).Current.BoundingRectangle
 if([math]::Abs($rect.X) -gt 12 -or [math]::Abs($rect.Width-(960*$ratio/1.25)) -gt 24){throw "Unexpected placement $rect"}
 "Switcher hotkey and left placement passed $rect"
}finally{
 if($target -and $target -ne [IntPtr]::Zero){[void][LCheck]::PostMessage($target,16,0,0)}
 Finish-PanelCheck
 Stop-Job $fixture;Remove-Job $fixture
}
