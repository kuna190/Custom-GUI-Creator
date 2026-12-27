param([string]$Jdk="",[string]$FFmpeg="ffmpeg.exe")
$ErrorActionPreference="Stop"
Set-Location "$PSScriptRoot\.."
$root=Get-Location
$dir=[IO.Path]::GetFullPath("$root\..\check")
$build=[IO.Path]::GetFullPath("$root\..\build")
$env:DOTNET_CLI_HOME=$build
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_NOLOGO='1'
New-Item -ItemType Directory -Force $dir|Out-Null
if(!(Test-Path "$dir\proba.mp4")) {
    $ff=(Get-Command $FFmpeg).Source
    & $ff -hide_banner -loglevel error -f lavfi -i "testsrc2=size=480x270:rate=30:duration=2.5" -c:v libx264 -threads 2 -pix_fmt yuv420p -y "$dir\proba.mp4"
    & $ff -hide_banner -loglevel error -i "$dir\proba.mp4" -vf "fps=10,scale=240:-1" -y "$dir\proba.gif"
    & $ff -hide_banner -loglevel error -i "$dir\proba.mp4" -frames:v 1 -y "$dir\proba.jpg"
}
if(!(Test-Path "$dir\proba.png")){
    & $FFmpeg -hide_banner -loglevel error -i "$dir\proba.mp4" -frames:v 1 -y "$dir\proba.png"
    if($LASTEXITCODE){throw 'Failed to generate PNG sample'}
}
if(!(Test-Path "$dir\dlugi.mp4")) {
    & $FFmpeg -hide_banner -loglevel error -f lavfi -i "testsrc2=size=480x270:rate=25:duration=14" -c:v libx264 -threads 2 -pix_fmt yuv420p -y "$dir\dlugi.mp4"
    if($LASTEXITCODE){throw 'Failed to generate video sample'}
}
$f="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('mscorlib','System','System.Core','System.Xml','System.Drawing','System.Xaml','System.IO.Compression','System.IO.Compression.FileSystem','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase')|ForEach-Object { "/reference:$f\$_.dll" }
$sdk=Get-ChildItem 'C:\Program Files\dotnet\sdk' -Directory| Sort-Object LastWriteTime -Descending|Select-Object -First 1 -ExpandProperty FullName
$cs=Get-ChildItem -Filter '*.cs' | Where-Object Name -ne 'IconGen.cs' | ForEach-Object FullName
& dotnet "$sdk\Roslyn\bincore\csc.dll" /nologo /noconfig /nostdlib+ /target:exe /platform:x64 /main:Suite /codepage:65001 "/out:$build\Suite.exe" $refs "/resource:$build\Custom-GUI-Creator.ico,app.ico" "/resource:$build\Custom-GUI-Creator-1.2.0-Fabric-1.21.10.jar,fabric.jar" "/resource:gui.txt,gui.txt" "/resource:Studio.xaml,studio.xaml" "/resource:Help.xaml,help.xaml" $cs .\tests\Suite.cs
if($LASTEXITCODE){throw 'Test build failed'}
Set-Location $dir
& "$build\Suite.exe"
if($LASTEXITCODE){throw 'Test failed'}
if(!$Jdk){$Jdk=Get-ChildItem 'C:\Program Files\Java' -Directory -Filter 'jdk-21*' | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName}
$j=Join-Path $Jdk "bin"
& "$j\javac.exe" -J-XX:ActiveProcessorCount=2 -proc:none --release 21 -classpath "$build\Custom-GUI-Creator-1.2.0-Fabric-1.21.10.jar" -d "$dir" "$root\tests\TimelineTest.java"
if($LASTEXITCODE){throw 'Java test build failed'}
& "$j\java.exe" -XX:ActiveProcessorCount=2 -classpath "$dir;$build\Custom-GUI-Creator-1.2.0-Fabric-1.21.10.jar" TimelineTest gif.bin film.bin fast.bin Custom-GUI-Night.bin
if($LASTEXITCODE){throw 'Java test failed'}
