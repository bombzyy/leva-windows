param([string]$binary="Leva.exe")
$ErrorActionPreference="Stop"
Add-Type -AssemblyName PresentationCore,PresentationFramework,WindowsBase
$assembly=[Reflection.Assembly]::LoadFrom((Join-Path $PSScriptRoot $binary))
$type=$assembly.GetType("Leva")
$flags=[Reflection.BindingFlags]'NonPublic,Static'
function Invoke-ModuleCheck($name,$arguments){$type.GetMethod($name,$flags).Invoke($null,$arguments)}
$data=[Text.Encoding]::UTF8.GetBytes("Synthetic notification")
$sealed=[byte[]](Invoke-ModuleCheck ProtectNotices @($data,$true))
$decoded=[byte[]](Invoke-ModuleCheck ProtectNotices @($sealed,$false))
if([Text.Encoding]::UTF8.GetString($decoded) -ne "Synthetic notification"){throw 'Encryption round-trip failed'}
if((Invoke-ModuleCheck SuggestedCode @("Your test verification code is 123456")) -ne "123456"){throw 'Code missing'}
if((Invoke-ModuleCheck SuggestedCode @("Receipt 123456")) -ne ""){throw 'Unexpected code'}
"Local protection and synthetic code checks passed"
$task=Invoke-ModuleCheck Cities @('London')
$cities=$task.GetAwaiter().GetResult()
if(!$cities.Count){throw "No city"}
$forecast=(Invoke-ModuleCheck Forecast @($cities[0])).GetAwaiter().GetResult()
if($forecast.daily.time.Count -ne 7 -or !$forecast.current){throw 'Forecast check failed'}
"Weather live lookup and seven day forecast passed"
$type.GetMethod("LoadQrAssembly",$flags).Invoke($null,$null)
$qr=[byte[]](Invoke-ModuleCheck MakeQr @("https://example.org/"))
if($qr.Length -lt 100 -or [BitConverter]::ToString($qr,0,8) -ne '89-50-4E-47-0D-0A-1A-0A'){throw "QR is not a PNG"}
"Embedded QR PNG passed"
$instance=[Reflection.BindingFlags]'NonPublic,Instance'
$rootDir=Join-Path $env:TEMP ("Leva-Inbox-"+[guid]::NewGuid())
New-Item -ItemType Directory -Path $rootDir |Out-Null
$testFile=Join-Path $rootDir 'synthetic.bin'
try{
 $first=[Activator]::CreateInstance($type,$true)
 $type.GetField("archivePath",$instance).SetValue($first,$testFile)
 $type.GetMethod("NotifyLeva",$instance).Invoke($first,@("Synthetic reminder 4592"))
 if(!(Test-Path -LiteralPath $testFile)){throw 'Archive file missing'}
 $second=[Activator]::CreateInstance($type,$true)
 $type.GetField("archivePath",$instance).SetValue($second,$testFile)
 $type.GetMethod("InitInbox",$instance).Invoke($second,$null)
 $items=$type.GetField('inbox',$instance).GetValue($second)
 if($items.Count -ne 1 -or $items[0].body -ne "Synthetic reminder 4592"){throw 'Archive recovery failed'}
 'Synthetic notification save and restart passed'
}finally{
 if(Test-Path -LiteralPath $testFile){Remove-Item -LiteralPath $testFile}
 if(!(Get-ChildItem -LiteralPath $rootDir)){Remove-Item -LiteralPath $rootDir}
}
$xml='<rss><channel><item><title>Local test</title><link>https://example.org/test</link></item><item><title>Bad</title><link>file:///C:/foo</link></item></channel></rss>'
$posts=@(Invoke-ModuleCheck ParseFeed @($xml))
if($posts.Count -ne 1 -or $posts[0].title -ne 'Local test'){throw 'RSS parser failed'}
$atom='<feed xmlns="http://www.w3.org/2005/Atom"><entry><title>Example</title><link href="https://example.org/"/></entry></feed>'
if(@(Invoke-ModuleCheck ParseFeed @($atom)).Count -ne 1){throw "Atom parsing failed"}
$json='{"accounts":[{"name":"Demo","windows":[{"label":"Credits","used":40,"of":200,"resets_at":1800000000}]}]}'
$accounts=@(Invoke-ModuleCheck ReadQuota @($json))
if($accounts[0].windows[0].of -ne 200){throw "Quota parsing failed"}
"RSS, Atom, invalid link and quota fixtures passed"
$activity=(Invoke-ModuleCheck GetActivity @("microsoft")).GetAwaiter().GetResult()
"Public GitHub API returned "+$activity.Count+" events"
