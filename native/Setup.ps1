[CmdletBinding(SupportsShouldProcess)]
param([switch]$Remove,[switch]$Launch,[switch]$Preview)
$ErrorActionPreference='Stop'
$target=Join-Path $env:LOCALAPPDATA 'Programs\Leva'
$menu=Join-Path ([Environment]::GetFolderPath('Programs')) 'Leva'
if($Preview){
 $target=Join-Path $env:TEMP 'Leva-package-check\app'
 $menu=Join-Path $env:TEMP 'Leva-package-check\menu'
 if($Launch){throw 'Preview installs do not launch the shell.'}
}
$exe=Join-Path $target 'Leva.exe'
$marker=Join-Path $target 'leva.install'
$source=Join-Path $PSScriptRoot 'Leva.exe'
if((Test-Path -LiteralPath $exe) -and !(Test-Path -LiteralPath $marker)){throw "Another application already occupies $target."}
if($Remove -and !(Test-Path -LiteralPath $marker)){throw 'No Leva install marker.'}
if(!$Remove -and !(Test-Path -LiteralPath $source)){throw 'Extract the full package before installing.'}
if((Get-Process Leva -ErrorAction SilentlyContinue | Where-Object {$_.Path -eq $exe})){throw 'Exit the installed copy with Ctrl + Alt + F12 first.'}
$action=if($Remove){'Remove Leva shortcuts and binary'}else{'Install the current user copy of Leva'}
if(!$PSCmdlet.ShouldProcess($target,$action)){return}
if(!$Remove){
 New-Item -ItemType Directory -Force -Path $target,$menu | Out-Null
 Set-Content -LiteralPath $marker -Value 'Leva Flow Desktop'
 Copy-Item -LiteralPath $source -Destination $exe -Force
 if((Get-FileHash -LiteralPath $source).Hash -ne (Get-FileHash -LiteralPath $exe).Hash){throw 'Binary verification failed'}
 $shell=New-Object -ComObject WScript.Shell
}
foreach($label in 'Leva','Exit Leva'){
 $path=Join-Path $menu "$label.lnk"
 if($Remove){
  if(Test-Path -LiteralPath $path){Remove-Item -LiteralPath $path}
 }else{
  $link=$shell.CreateShortcut($path)
  $link.TargetPath=$exe
  $link.Arguments=if($label -eq 'Leva'){''}else{'--exit'}
  $link.WorkingDirectory=$target
  $link.Save()
  if($shell.CreateShortcut($path).TargetPath -ne $exe){throw 'Shortcut target differs from the package.'}
 }
}
if($Remove){
 if(Test-Path -LiteralPath $exe){Remove-Item -LiteralPath $exe}
 Remove-Item -LiteralPath $marker
 'Removed program and shortcuts. Local settings and saved files are preserved.'
}else{
 "Installed $exe"
 if($Launch){Start-Process -FilePath $exe}
}
