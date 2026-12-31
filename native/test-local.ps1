param([string]$binary="Leva.exe")
$ErrorActionPreference="Stop"
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot $binary))
$type=$assembly.GetType("Leva")
function Invoke-PrivateStatic($name,$arg){
 $method=$type.GetMethod($name,[Reflection.BindingFlags]"NonPublic,Static")
 $method.Invoke($null,[object[]]@($arg))
}
$drawing=New-Object Windows.Media.DrawingVisual
$ctx=$drawing.RenderOpen()
$ctx.DrawRectangle([Windows.Media.Brushes]::White,$null,[Windows.Rect]::new(0,0,640,120))
$word=[Windows.Media.FormattedText]::new("HELLO 4826",[Globalization.CultureInfo]::InvariantCulture,[Windows.FlowDirection]::LeftToRight,[Windows.Media.Typeface]::new("Segoe UI"),58,[Windows.Media.Brushes]::Black)
$ctx.DrawText($word,[Windows.Point]::new(32,16));$ctx.Close()
$bitmap=[Windows.Media.Imaging.RenderTargetBitmap]::new(640,120,96,96,[Windows.Media.PixelFormats]::Pbgra32)
$bitmap.Render($drawing);$bitmap.Freeze()
$old=[Threading.SynchronizationContext]::Current
try{
 [Threading.SynchronizationContext]::SetSynchronizationContext($null)
 $work=Invoke-PrivateStatic ReadImageText $bitmap
 if(!$work.Wait(12000)){throw "OCR timeout"}
 if($work.Result -notmatch "4826"){throw "OCR fixture failed $($work.Result)"}
 "OCR passed"
}finally{[Threading.SynchronizationContext]::SetSynchronizationContext($old)}

$count=@(Invoke-PrivateStatic SearchFiles "png").Count
"Indexed file rows $count"
if($count -eq 0){throw 'Expected indexed images on this machine'}
$flags=[Reflection.BindingFlags]"NonPublic,Static"
$parse=$type.GetMethod("NewPlan",$flags)
$day=[datetime]::new(2026,12,30)
$plan=$parse.Invoke($null,@("18:30 Sample",$day,$false))
if(!$plan.timed -or $plan.date.Hour -ne 18 -or $plan.date.Minute -ne 30 -or $plan.title -ne "Sample"){throw 'Time parsing'}
if($parse.Invoke($null,@("25:61 Invalid",$day,$false))){throw "Invalid time accepted"}
$natural=$parse.Invoke($null,@("Test at 3:15 pm tomorrow",$day,$false))
if($natural.title -ne 'Test' -or $natural.date -ne [DateTime]::Today.AddDays(1).AddHours(15).AddMinutes(15)){throw "Natural reminder failed"}
$habit=$parse.Invoke($null,@("Read",$day,$true))
[void]$habit.completed.Add("20261230")
$restored=$habit.GetType().GetMethod("Read").Invoke($null,@($habit.Record()))
if(!$restored.completed.Contains("20261230") -or !$restored.On($day.AddDays(1)) -or $restored.On($day.AddDays(-1))){throw "Habit persistence"}
$ics="BEGIN:VEVENT`r`nDTSTART;VALUE=DATE:20261230`r`nSUMMARY:Leva`r`nEND:VEVENT`r`nBEGIN:VEVENT`r`nDTSTART:20270101T143000Z`r`nSUMMARY:New Year`r`nEND:VEVENT"
$events=@(Invoke-PrivateStatic ImportCalendar $ics)
if($events.Count -ne 2 -or $events[0].timed -or !$events[1].timed -or !$events[1].notified){throw "Calendar import"}
"Planner checks passed"
