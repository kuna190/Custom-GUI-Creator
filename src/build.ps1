param(
  [string]$Prism="$env:APPDATA\PrismLauncher",
  [string]$Jdk="",
  [string]$Clients="",
  [string]$Game="",
  [switch]$OnlyMod, [switch]$SkipMod
)
$ErrorActionPreference="Stop"
if($Clients){$Clients=(Resolve-Path -LiteralPath $Clients).Path}
Set-Location $PSScriptRoot
. "$PSScriptRoot\Targets.ps1"
$build=[IO.Path]::GetFullPath("$PSScriptRoot\..\build")
$env:DOTNET_CLI_HOME=$build
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$env:DOTNET_NOLOGO='1'
$utf8=New-Object System.Text.UTF8Encoding($false)
New-Item -ItemType Directory -Force $build | Out-Null
if($Game -and $Game -notin $Targets.Game){throw "Unsupported Minecraft version: $Game"}
if(!$SkipMod){
  if(!$Jdk){$Jdk=Get-ChildItem 'C:\Program Files\Java' -Directory -Filter 'jdk-21*' | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName}
  $lib=Join-Path $Prism "libraries"
  $jars = @()
  foreach ($rel in @('net\fabricmc\sponge-mixin','org\ow2\asm\asm','com\mojang\brigadier','com\mojang\datafixerupper','com\google\guava\guava','com\google\code\gson\gson','org\slf4j\slf4j-api','com\mojang\logging')) {
    $jars += Get-ChildItem -LiteralPath "$lib\$rel" -Recurse -Filter "*.jar" | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
  }
  $metadata=[IO.File]::ReadAllText("$PSScriptRoot\mod\fabric.mod.json")
  $mixins=[IO.File]::ReadAllText("$PSScriptRoot\mod\kadr.mixins.json")
  $layout=[IO.File]::ReadAllLines("$PSScriptRoot\gui.txt")
  foreach($target in $Targets) {
    $mcVersion=$target.Game
    if($Game -and $Game -ne $mcVersion){continue}
    $client=Find-CreatorClient $mcVersion $Prism $Clients
    $classes="$build\classes\$mcVersion"
    New-Item -ItemType Directory -Force $classes | Out-Null
    $mod=Join-Path $build $target.File
    $sources=@('mod\pl\kadr\Playback.java','mod\pl\kadr\Timeline.java',"mod\pl\kadr\mixin\$($target.Mixin).java")
    Write-Host "Building $mcVersion ($($target.Mixin), Java $($target.Java))"
    & "$Jdk\bin\javac.exe" -J-XX:ActiveProcessorCount=2 -proc:none --release $target.Java -encoding UTF-8 -classpath ((@($client)+$jars) -join ';') -d $classes $sources
    if ($LASTEXITCODE) {throw "javac failed for $mcVersion"}
    $gui=$layout
    if($mcVersion -eq '1.20.1'){
        $gui=@($layout | Where-Object { !$_.StartsWith('crafter|') } | ForEach-Object {$_.Replace('container/villager|','container/villager2|')})
    }
    [IO.File]::WriteAllLines("$classes\gui.txt",[string[]]$gui,$utf8)
    [IO.File]::WriteAllText("$classes\layers.txt",$target.Layers,$utf8)
    [IO.File]::WriteAllText("$classes\fabric.mod.json",$metadata.Replace('@JAVA@',$target.Java).Replace('@GAME@',$mcVersion),$utf8)
    [IO.File]::WriteAllText("$classes\kadr.mixins.json",$mixins.Replace('@JAVA@',$target.Java).Replace('@MIXIN@',$target.Mixin),$utf8)
    & "$Jdk\bin\jar.exe" --create --date=2026-01-01T00:00:00Z --file $mod -C $classes pl -C $classes fabric.mod.json -C $classes kadr.mixins.json -C $classes gui.txt -C $classes layers.txt -C .. LICENSE
    if ($LASTEXITCODE) {throw "jar failed for $mcVersion"}
  }
}
if($OnlyMod){ return }
$resources=@(Get-CreatorResources $build)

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
$code = @("App.cs","GameTarget.cs","Studio.cs","Media.cs","Video.cs","Engine.cs","Demo.cs","Pack.cs","Trim.cs","GuiPage.cs","GuiLayout.cs","Workspace.cs","Project.cs")
Invoke-CreatorCompile /target:winexe "/out:$build\Custom-GUI-Creator.exe" /win32manifest:app.manifest "/win32icon:$build\Custom-GUI-Creator.ico" "/resource:$build\Custom-GUI-Creator.ico,app.ico" @resources "/resource:gui.txt,gui.txt" "/resource:Studio.xaml,studio.xaml" "/resource:Help.xaml,help.xaml" @code
Get-Item "$build\Custom-GUI-Creator.exe" | Select-Object Name,Length,LastWriteTime
