#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Out,
    [Parameter(Mandatory)][string]$Pack,
    [string]$GameRoot='D:\Program Files\Koikatu',
    [string]$Cecil='D:\Document\ue\5.6.2f1\Editor\Data\Managed\Mono.Cecil.dll'
)
$ErrorActionPreference='Stop'
$homeDir=(Resolve-Path "$PSScriptRoot\..").Path
$game=(Resolve-Path -LiteralPath $GameRoot).Path.TrimEnd('\')
$Out=[IO.Path]::GetFullPath($Out).TrimEnd('\')
if ($Out -match '(?i)\\(Assets|BepInEx|UserData|mods|Koikatu_Data|CharaStudio_Data)(\\|$)' -or
    $Out -eq $game -or $Out.StartsWith("$game\",[StringComparison]::OrdinalIgnoreCase)){throw 'Use a scratch output directory'}
$Pack=(Resolve-Path -LiteralPath $Pack).Path
[void][IO.Directory]::CreateDirectory($Out)
$be="$game\BepInEx\core"
$managed="$game\CharaStudio_Data\Managed"
$sdk=dotnet --version
$csc=Join-Path (Split-Path (Get-Command dotnet).Source) "sdk\$sdk\Roslyn\bincore\csc.dll"
$base=@('mscorlib','System','System.Core','UnityEngine') | ForEach-Object {"$managed\$_.dll"}
$shared=@("$be\BepInEx.dll","$be\0Harmony.dll")
$runtime="$Out\LilToon.KK.Runtime.dll"
$plugin="$Out\KK_LilToon.dll"
function Build([string]$folder,[string]$dst,[string[]]$libs,[string[]]$extra) {
    $files=(Get-ChildItem "$homeDir\$folder" -File -Filter '*.cs'|Sort-Object Name).FullName
    $refs=$libs|ForEach-Object {"/r:$_"}
    dotnet $csc /nologo /target:library /noconfig /nostdlib+ /langversion:7.3 /optimize+ /deterministic+ /warnaserror+ "/out:$dst" $refs $extra $files
    if($LASTEXITCODE){throw "Compile $folder failed"}
}
Build 'Runtime' $runtime $base @("/resource:$Pack,LilToon.KK.Pack")
Build 'Plugin' $plugin ($base+$shared+$runtime) @()
Add-Type -Path $Cecil
# Open the compiled files in memory, so Unity and subsequent builds do not inherit file locks.
function Module($file) {
    $rd=New-Object Mono.Cecil.ReaderParameters
    $rd.ReadingMode=[Mono.Cecil.ReadingMode]::Immediate
    $stream=[IO.MemoryStream]::new([IO.File]::ReadAllBytes($file))
    [Mono.Cecil.ModuleDefinition]::ReadModule($stream,$rd)
}
$report=[ordered]@{references=@{};host=@{};plugins=@();hashes=@{}}
$libs=@{}
foreach($f in ($base+$shared+$runtime+$plugin)) {
    $module=Module $f
    $libs[$module.Assembly.Name.Name]=$module
    $report.host[$module.Assembly.Name.Name]=$module.Assembly.Name.FullName
}
foreach($m in 'LilToon.KK.Runtime','KK_LilToon'){
    $lib=$libs[$m]
    $report.references[$m]=@()
    foreach($ref in $lib.AssemblyReferences){
        if(!$libs[$ref.Name] -or $libs[$ref.Name].Assembly.Name.FullName -cne $ref.FullName){throw "Incompatible host reference $ref"}
        $report.references[$m]+=$ref.Name
    }
    foreach($ty in $lib.Types){
        $attr=$ty.CustomAttributes|Where-Object {$_.AttributeType.FullName -eq 'BepInEx.BepInPlugin'}
        if(!$attr){continue}
        $processes=@($ty.CustomAttributes|Where-Object {$_.AttributeType.Name -eq 'BepInProcess'}|ForEach-Object {$_.ConstructorArguments[0].Value})
        if('Koikatu.exe' -notin $processes -or 'CharaStudio.exe' -notin $processes -or $processes.Count -ne 3){throw 'Wrong game hosts'}
        $report.plugins+=@([ordered]@{guid=$attr.ConstructorArguments[0].Value;version=$attr.ConstructorArguments[2].Value;processes=$processes})
    }
    $report.hashes[$m]=(Get-FileHash -LiteralPath "$Out\$m.dll").Hash
}
if($report.plugins.Count -ne 1 -or 'LilToon.KK.Pack' -notin $libs['LilToon.KK.Runtime'].Resources.Name){throw 'Broken artifact'}
$report.hashes["helpers"]=(Get-FileHash $Pack).Hash
$report.host['MaterialEditor']=(Module "$game\BepInEx\plugins\KK_Plugins\KK_MaterialEditor.dll").Assembly.Name.FullName
$report|ConvertTo-Json -Depth 6|Set-Content -LiteralPath "$Out\checks.json" -Encoding utf8
Write-Host "[P2] Runtime PASS"
