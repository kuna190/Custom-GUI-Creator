param(
  [string]$Prism="$env:APPDATA\PrismLauncher",
  [string]$Jdk="",
  [string]$Java17="",
  [string]$Clients="",
  [string]$Game=""
)
$ErrorActionPreference='Stop'
. "$PSScriptRoot\..\Targets.ps1"
if(!$Jdk){$Jdk=Get-ChildItem 'C:\Program Files\Java' -Directory -Filter 'jdk-21*' | Sort-Object Name -Descending | Select-Object -First 1 -ExpandProperty FullName}
if($Clients){$Clients=(Resolve-Path -LiteralPath $Clients).Path}
if($Game -and $Game -notin $Targets.Game){throw "Unsupported Minecraft version: $Game"}
$lib=Join-Path $Prism "libraries"
$root=[IO.Path]::GetFullPath("$PSScriptRoot\..\..\check")
$lines=@('-XX:ActiveProcessorCount=2','-Xmx768m','-Djava.awt.headless=true','-Dfabric.log.disableAnsi=true','-cp')
function Write-CreatorArgs([string]$name,[string]$path){
    $argsText=$lines+@('"'+$path.Replace('\','/')+'"')
    [IO.File]::WriteAllLines("$test\$name.args",[string[]]$argsText)
}
foreach($target in $Targets){
    $version=$target.Game
    if($Game -and $Game -ne $version){continue}
    $Client=Find-CreatorClient $version $Prism $Clients
    $regular="$lib\com\mojang\minecraft\$version\minecraft-$version-client.jar"
    $test="$root\fabric\$version"
    $cache="$test\.fabric\remappedJars\minecraft-$version-0.19.3"
    New-Item -ItemType Directory -Force $cache | Out-Null
    Copy-Item -LiteralPath $Client -Destination "$cache\client-intermediary.jar" -Force
    $jar="$root\targets\$version\$($target.File)"
    New-Item -ItemType Directory -Force "$test\mods" | Out-Null
    Copy-Item -LiteralPath $jar -Destination "$test\mods" -Force
    $cp=@($test)
    if($Clients -and (Test-Path -LiteralPath "$Clients\$version\classpath.txt")){
        $cp+=Get-Content -LiteralPath "$Clients\$version\classpath.txt" -Encoding UTF8
        $regular="$Clients\$version\client.jar"
    }else{
        $mc=Get-Content -LiteralPath "$Prism\meta\net.minecraft\$version.json" -Raw | ConvertFrom-Json
        $lwjgl=($mc.requires | Where-Object uid -eq 'org.lwjgl3').suggests
        if(!$lwjgl){$lwjgl='3.3.3'}
        foreach($descriptor in @('net.fabricmc.fabric-loader\0.19.3',"net.fabricmc.intermediary\$version","net.minecraft\$version","org.lwjgl3\$lwjgl")){
            $meta=Get-Content -LiteralPath "$Prism\meta\$descriptor.json" -Raw |ConvertFrom-Json
            foreach($item in $meta.libraries) {
                if($item.name -match 'natives-|:linux-|^ca.weblite:|^org.ow2.asm:asm:9.6$'){continue}
                $parts=$item.name.Split(':')
                $group=$parts[0].Replace('.','\')
                $art=$parts[1];$ver=$parts[2]
                $path="$lib\$group\$art\$ver\$art-$ver.jar"
                if(Test-Path -LiteralPath $path){$cp+=$path}
            }
        }
    }
    $prod=($cp+@($regular))-join ';'
    $direct=($cp+@($Client,$jar))-join ';'
    Write-CreatorArgs 'prod' $prod
    Write-CreatorArgs 'direct' $direct
    $probe=switch($version){'1.20.1'{'Pack1201'} '1.20.4'{'Pack1204'} default{'PackModern'}}
    $runtime=if($target.Java -eq '17' -and $Java17){"$Java17\bin\java.exe"}else{"$Jdk\bin\java.exe"}
    Set-Location $test
    & "$Jdk\bin\javac.exe" -J-XX:ActiveProcessorCount=2 -proc:none --release $target.Java -encoding UTF-8 -classpath $direct -d . "$PSScriptRoot\KnotTest.java" "$PSScriptRoot\ResourceTest.java" "$PSScriptRoot\$probe.java"
    if ($LASTEXITCODE){throw "Failed to compile probes for $version"}
    & $runtime '@prod.args' KnotTest $version
    if($LASTEXITCODE){throw "Fabric mixin test failed for $version"}
    Set-Location $root
    & $runtime "@$test\direct.args" ResourceTest $version
    if($LASTEXITCODE){throw "Resource test failed for $version"}
}
