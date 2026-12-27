param([string]$FFmpeg="ffmpeg.exe")
$ErrorActionPreference='Stop'
$root=[IO.Path]::GetFullPath("$PSScriptRoot\..\..")
$env:DOTNET_CLI_HOME="$root\build"
$env:DOTNET_NOLOGO='1'
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
Set-Location "$root\check"
if(!(Test-Path proba.png)){& $FFmpeg -hide_banner -loglevel error -i proba.mp4 -frames:v 1 -y proba.png}
if(!(Test-Path orient.mp4)){& $FFmpeg -hide_banner -loglevel error -i proba.mp4 -c copy -metadata:s:v:0 rotate=90 -y orient.mp4}
if(!(Test-Path dlugi.mp4)){& $FFmpeg -hide_banner -loglevel error -f lavfi -i "testsrc2=size=480x270:rate=25:duration=14" -c:v libx264 -threads 2 -pix_fmt yuv420p -y dlugi.mp4}
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('mscorlib','System','System.Core','System.Xml','System.Drawing','System.Xaml','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase')|ForEach-Object { "/reference:$f\$_.dll" }
$sdk=Get-ChildItem 'C:\Program Files\dotnet\sdk' -Directory| Sort-Object LastWriteTime -Descending|Select-Object -First 1 -ExpandProperty FullName
& dotnet "$sdk\Roslyn\bincore\csc.dll" /nologo /noconfig /nostdlib+ /target:exe /platform:x64 /codepage:65001 "/out:$root\build\ExeSmoke.exe" $refs "$PSScriptRoot\ExeSmoke.cs"
if($LASTEXITCODE){throw 'EXE test compile failed'}
& "$root\build\ExeSmoke.exe" "$root\build\Custom-GUI-Creator.exe"
if($LASTEXITCODE){throw 'EXE test failed'}
