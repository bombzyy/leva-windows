[CmdletBinding()]
param([string]$OutputDirectory = (Split-Path -Parent $PSScriptRoot))
$ErrorActionPreference='Stop'
$files=@('Leva.exe','Setup.ps1','GUIDE.md','QRCoder-License.txt') | ForEach-Object { Join-Path $PSScriptRoot $_ }
$output=Join-Path $OutputDirectory 'Leva-Windows-x64.zip'
$work=Join-Path $env:TEMP ('Leva-verify-'+[Guid]::NewGuid())
New-Item -ItemType Directory -Path $work | Out-Null
$candidate=Join-Path $work 'candidate.zip'
$test=Join-Path $work 'extract'
Compress-Archive -LiteralPath $files -DestinationPath $candidate
Expand-Archive -LiteralPath $candidate -DestinationPath $test
foreach($file in $files){
 $copy=Join-Path $test (Split-Path $file -Leaf)
 if((Get-FileHash -LiteralPath $file).Hash -ne (Get-FileHash -LiteralPath $copy).Hash){throw "Mismatch in $copy"}
}
$proc=Start-Process -FilePath (Join-Path $test 'Leva.exe') -ArgumentList '--test' -WindowStyle Hidden -PassThru -Wait
$log=Get-Content -LiteralPath (Join-Path $test 'session.log') -Raw
if($proc.ExitCode -or $log -notmatch 'Wave and zero-height tests passed' -or $log -notmatch 'Panel smoke test finished' -or $log -match 'Exception'){
 throw "Extracted executable failed. Check $test"
}
Copy-Item -LiteralPath $candidate -Destination $output -Force
if((Get-FileHash -LiteralPath $candidate).Hash -ne (Get-FileHash -LiteralPath $output).Hash){throw 'Published ZIP mismatch'}
Write-Output "Verified $output"
