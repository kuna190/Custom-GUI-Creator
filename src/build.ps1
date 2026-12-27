param(
  [string]$Prism="$env:APPDATA\PrismLauncher",
  [string]$Jdk="",
  [string]$Client="",
  [switch]$OnlyMod, [switch]$SkipMod
)
$ErrorActionPreference="Stop"
Set-Location $PSScriptRoot
$build=[IO.Path]::GetFullPath("$PSScriptRoot\..\build")
$env:DOTNET_CLI_HOME=$build
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_NOLOGO='1'
$mod=Join-Path $build "Custom-GUI-Creator-1.2.0-Fabric-1.21.10.jar"
New-Item -ItemType Directory -Force "$build\classes" | Out-Null
if(!$SkipMod){
  if(!$Jdk){$Jdk=Get-ChildItem 'C:\Program Files\Java' -Directory -Filter 'jdk-21*' | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName}
  if(!$Client){
    $Client = Get-ChildItem "$Prism\instances\*\minecraft\.fabric\remappedJars\minecraft-1.21.10-*\client-intermediary.jar" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
  }
  if(!$Client){throw 'Set -Client to the 1.21.10 client-intermediary.jar created by Fabric.'}
  $lib=Join-Path $Prism "libraries"
  $jars = @($Client)
  foreach ($rel in @('net\fabricmc\sponge-mixin','org\ow2\asm\asm','com\mojang\brigadier','com\mojang\datafixerupper','com\google\guava\guava','com\google\code\gson\gson','org\slf4j\slf4j-api','com\mojang\logging')) {
    $jars += Get-ChildItem -LiteralPath "$lib\$rel" -Recurse -Filter "*.jar" | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
  }
  $src = Get-ChildItem -Path .\mod -Recurse -Filter "*.java" | ForEach-Object FullName
  & "$Jdk\bin\javac.exe" -J-XX:ActiveProcessorCount=2 -proc:none --release 21 -encoding UTF-8 -classpath ($jars -join ';') -d "$build\classes" $src
  if ($LASTEXITCODE) {throw 'javac failed'}
  & "$Jdk\bin\jar.exe" --create --file $mod -C "$build\classes" pl -C mod fabric.mod.json -C mod kadr.mixins.json -C .. LICENSE -C . gui.txt
  if ($LASTEXITCODE) {throw 'jar failed'}
}
if($OnlyMod){ return }
$framework="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$refs=@('mscorlib','System','System.Core','System.Xml','System.Drawing','System.Xaml','System.IO.Compression','System.IO.Compression.FileSystem','WPF\PresentationFramework','WPF\PresentationCore','WPF\WindowsBase') | ForEach-Object { "/reference:$framework\$_.dll" }
$sdk=Get-ChildItem "C:\Program Files\dotnet\sdk" -Directory | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
$compiler="$sdk\Roslyn\bincore\csc.dll"
function Invoke-CreatorCompile {
  & dotnet $compiler /noconfig /nostdlib+ /nologo /langversion:latest /optimize+ /deterministic+ /codepage:65001 /platform:x64 $refs @args
  if ($LASTEXITCODE) {throw 'C# compile failed'}
}
Invoke-CreatorCompile /target:exe "/out:$build\IconGen.exe" IconGen.cs
& "$build\IconGen.exe" "$build\Custom-GUI-Creator.ico"
if($LASTEXITCODE){throw 'Icon generation failed'}
$code = @("App.cs","Studio.cs","Media.cs","Video.cs","Engine.cs","Demo.cs","Pack.cs","Trim.cs","GuiPage.cs","GuiLayout.cs","Workspace.cs","Project.cs")
Invoke-CreatorCompile /target:winexe "/out:$build\Custom-GUI-Creator.exe" /win32manifest:app.manifest "/win32icon:$build\Custom-GUI-Creator.ico" "/resource:$build\Custom-GUI-Creator.ico,app.ico" "/resource:$mod,fabric.jar" "/resource:gui.txt,gui.txt" "/resource:Studio.xaml,studio.xaml" "/resource:Help.xaml,help.xaml" @code
Get-Item "$build\Custom-GUI-Creator.exe" | Select-Object Name,Length,LastWriteTime
