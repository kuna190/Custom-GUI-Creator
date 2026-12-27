param(
  [string]$Prism="$env:APPDATA\PrismLauncher",
  [string]$Jdk="",
  [string]$Client=""
)
$ErrorActionPreference='Stop'
if(!$Jdk){$Jdk=Get-ChildItem 'C:\Program Files\Java' -Directory -Filter 'jdk-21*' | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName}
if(!$Client){
    $Client = Get-ChildItem "$Prism\instances\*\minecraft\.fabric\remappedJars\minecraft-1.21.10-*\client-intermediary.jar" -ErrorAction SilentlyContinue | Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
}
$lib=Join-Path $Prism "libraries"
$regular="$lib\com\mojang\minecraft\1.21.10\minecraft-1.21.10-client.jar"
$root=[IO.Path]::GetFullPath("$PSScriptRoot\..\..\check")
$test="$root\loader-check"
$cache="$test\.fabric\remappedJars\minecraft-1.21.10-0.19.3"
New-Item -ItemType Directory -Force $cache | Out-Null
Copy-Item -LiteralPath $Client -Destination "$cache\client-intermediary.jar" -Force
$jar="$root\Custom-GUI-Creator-1.2.0-Fabric-1.21.10.jar"
New-Item -ItemType Directory -Force "$test\mods" | Out-Null
Copy-Item -LiteralPath $jar -Destination "$test\mods" -Force
$cp=@($test)
foreach($descriptor in @('net.fabricmc.fabric-loader\0.19.3','net.fabricmc.intermediary\1.21.10','net.minecraft\1.21.10','org.lwjgl3\3.3.3')){
    $meta=Get-Content -LiteralPath "$Prism\meta\$descriptor.json" -Raw |ConvertFrom-Json
    foreach($item in $meta.libraries) {
        $parts=$item.name.Split(':')
        if($item.name -match 'natives-(linux|macos|windows-(x86|arm64))|:linux-|^ca.weblite:|^org.ow2.asm:asm:9.6$'){continue}
        $group=$parts[0].Replace('.','\')
        $art=$parts[1];$ver=$parts[2]
        $path="$lib\$group\$art\$ver\$art-$ver.jar"
        if(Test-Path -LiteralPath $path){$cp+=$path}
    }
}
Set-Location $test
$prod=($cp+@($regular))-join ';'
$direct=($cp+@($Client,$jar))-join ';'
$lines=@('-XX:ActiveProcessorCount=2','-Xmx512m','-Djava.awt.headless=true','-Dfabric.log.disableAnsi=true','-cp')
function Write-KadrArgs([string]$name,[string]$path){
    $argsText=$lines+@('"'+$path.Replace('\','/')+'"')
    [IO.File]::WriteAllLines("$test\$name.args",[string[]]$argsText)
}
Write-KadrArgs 'prod' $prod
Write-KadrArgs 'direct' $direct
& "$Jdk\bin\javac.exe" -J-XX:ActiveProcessorCount=2 -proc:none --release 21 -encoding UTF-8 -classpath $direct -d . "$PSScriptRoot\KnotTest.java" "$PSScriptRoot\ResourceTest.java"
if ($LASTEXITCODE){throw 'Failed to compile probes'}
& "$Jdk\bin\java.exe" '@prod.args' KnotTest
$knotExit=$LASTEXITCODE
Set-Location $root
& "$Jdk\bin\java.exe" "@$test\direct.args" ResourceTest
if ($knotExit -or $LASTEXITCODE){throw 'Fabric integration test failed'}
