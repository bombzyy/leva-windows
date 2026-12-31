$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$qr="$env:LOCALAPPDATA\LevaFlow\QR-1.6.0"
$hash="D84BFFE9DECF1FA2B8755610407959F998209029C3B6B95A1B282CEB9983A36F"
if(!(Test-Path "$qr\pkg.zip")){
 New-Item -ItemType Directory -Force -Path $qr|Out-Null
 Invoke-WebRequest https://api.nuget.org/v3-flatcontainer/qrcoder/1.6.0/qrcoder.1.6.0.nupkg -OutFile "$qr\pkg.zip"
}
if((Get-FileHash "$qr\pkg.zip").Hash -ne $hash){throw 'Unexpected QR package hash'}
Expand-Archive "$qr\pkg.zip" -DestinationPath $qr -Force
$sdk="$env:LOCALAPPDATA\LevaFlow\SDK-26100.9457"
if(!(Test-Path "$sdk\ref\netstandard2.0\Windows.Foundation.UniversalApiContract.winmd")){
 New-Item -ItemType Directory -Path $sdk -Force|Out-Null
 Invoke-WebRequest "https://api.nuget.org/v3-flatcontainer/microsoft.windows.sdk.contracts/10.0.26100.9457/microsoft.windows.sdk.contracts.10.0.26100.9457.nupkg" -OutFile "$sdk\contracts.zip"
 Expand-Archive -LiteralPath "$sdk\contracts.zip" -DestinationPath $sdk -Force
}
& "$f\csc.exe" /nologo /platform:x64 /r:System.Runtime.dll /r:System.Runtime.WindowsRuntime.dll /r:System.Runtime.InteropServices.WindowsRuntime.dll /r:"$sdk\ref\netstandard2.0\Windows.Foundation.FoundationContract.winmd" /r:"$sdk\ref\netstandard2.0\Windows.Foundation.UniversalApiContract.winmd" /r:"C:\Program Files (x86)\Windows Kits\10\UnionMetadata\Facade\Windows.WinMD" /target:winexe /optimize+ /out:Leva.exe /r:"$f\WPF\WindowsBase.dll" /r:"$f\WPF\PresentationCore.dll" /r:"$f\WPF\PresentationFramework.dll" /r:System.Xaml.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll /r:System.Management.dll /r:Microsoft.CSharp.dll Leva.cs Panels.cs Flow.cs Motion.cs Controls.cs Wireless.cs AudioRoutes.cs Connections.cs Mixer.cs /r:System.Data.dll LauncherTools.cs Media.cs Workspace.cs Performance.cs Clips.cs Discovery.cs Personalize.cs Planner.cs Displays.cs Desktop.cs Usage.cs Capture.cs TrayPanel.cs Archive.cs Weather.cs Pocket.cs Sources.cs Extras.cs StartKey.cs TrayPill.cs /r:System.Xml.Linq.dll "/resource:$qr\lib\net40\QRCoder.dll,QRCoder.dll" "/resource:QRCoder-License.txt,QRCoder-License.txt" /r:"$qr\lib\net40\QRCoder.dll" /r:"$f\WPF\UIAutomationClient.dll" /r:"$f\WPF\UIAutomationTypes.dll" /r:System.Security.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll
exit $LASTEXITCODE



