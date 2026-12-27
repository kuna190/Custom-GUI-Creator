# Single table shared with the desktop editor. Entries are ordered newest first.
$CreatorVersion='1.3.0'
$Targets=@(foreach($row in Get-Content -LiteralPath "$PSScriptRoot\versions.txt" -Encoding UTF8) {
    if(!$row){continue}
    $columns=$row.Split('|')
    $gameId=$columns[0]
    [pscustomobject]@{
        Game=$gameId; Java=$columns[2]; Mixin=$columns[3]; Layers=[string]$columns[4]
        File="Custom-GUI-Creator-$CreatorVersion-Fabric-$gameId.jar"
    }
})
function Find-CreatorClient([string]$Game,[string]$Prism,[string]$Clients) {
    if($Clients){
        $path=Join-Path $Clients "$Game\client-intermediary.jar"
        if(Test-Path -LiteralPath $path){return $path}
    }
    $client=Get-ChildItem "$Prism\instances\*\minecraft\.fabric\remappedJars\minecraft-$Game-*\client-intermediary.jar" -ErrorAction SilentlyContinue |
        Sort-Object LastWriteTime -Descending | Select-Object -First 1 -ExpandProperty FullName
    if(!$client){throw "Missing Fabric client for $Game. Launch that version in Prism or supply -Clients with $Game\client-intermediary.jar."}
    return $client
}
function Get-CreatorResources([string]$BuildDir) {
    foreach($target in $Targets) {
        $path=Join-Path $BuildDir $target.File
        if(!(Test-Path -LiteralPath $path)){throw "Build the missing mod first: $path"}
        "/resource:$path,fabric-$($target.Game).jar"
    }
    "/resource:$PSScriptRoot\versions.txt,versions.txt"
}
