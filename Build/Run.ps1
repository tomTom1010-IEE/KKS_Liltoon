#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Work,
    [Parameter(Mandatory)][string]$TomLab,
    [string]$KksRoot="$PSScriptRoot\..\..\..\..\KoikatsuSunshineModdingTools-main",
    [string]$GameRoot='D:\Program Files\Koikatu',
    [string]$Unity='D:\Document\ue\5.6.2f1\Editor\Unity.exe',
    [ValidateSet('Helper','Runtime','Stage','Quick','Build','Play','Player','Check','Ref19','Chain')][string]$Step='Build',
    [string]$ReferenceUnity='D:\Document\ue\20194f1\Editor\Unity.exe',
    [string]$Filter='',
    [long]$PlayerMask=65535,
    [switch]$BatchPlayer,
    [switch]$SingleThreaded,
    [string]$Case='series',
    [string]$Content=''
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$src=(Resolve-Path "$PSScriptRoot\..").Path
$Work=[IO.Path]::GetFullPath($Work).TrimEnd('\')
$KksRoot=(Resolve-Path $KksRoot).Path
$TomLab=(Resolve-Path $TomLab).Path
$Unity=(Resolve-Path $Unity).Path
$GameRoot=(Resolve-Path $GameRoot).Path
$exclude=@($KksRoot,$TomLab,$GameRoot,$src)
if(Test-Path "$src/../../ProjectSettings/ProjectVersion.txt"){$exclude+=(Resolve-Path "$src/../..").Path}
foreach($path in $exclude){
    if($Work -eq $path -or $Work.StartsWith("$path\",[StringComparison]::OrdinalIgnoreCase)){throw "Use an isolated work directory"}
}
if($Work -match '\\(Assets|BepInEx|UserData|mods)(\\|$)' -or $Case -cnotmatch '^[a-zA-Z0-9_,-]+$' -or $Filter -cnotmatch '^[a-zA-Z0-9_,]*$'){throw 'Invalid run parameters'}
$run="$Work\Results\$(Get-Date -Format yyyyMMdd-HHmmss-fff)-$Step"
$runtime="$Work\Runtime"
$author="$Work\Author"
$lab="$Work\PlayerLab"
$bundle='chara/tom/liltoon/shaders/liltoon.unity3d'
[void][IO.Directory]::CreateDirectory($run)
Write-Host "P2 $run"
function Stage($from,$to) {
    $dst=[IO.Path]::GetFullPath($to)
    if(!$dst.StartsWith("$Work\",[StringComparison]::OrdinalIgnoreCase)){throw $dst}
    [void][IO.Directory]::CreateDirectory((Split-Path $dst))
    if(!(Test-Path -LiteralPath $dst) -or (Get-FileHash -LiteralPath $from).Hash -ne (Get-FileHash -LiteralPath $dst).Hash){
        [IO.File]::Copy($from,$dst,$true)
    }
}
function Init($path,$key) {
    if((Test-Path -LiteralPath $path) -and !(Test-Path -LiteralPath "$path\.ltkk-$key")){throw "Not owned: $path"}
    $lock="$path\Temp\UnityLockfile"
    if(Test-Path -LiteralPath $lock){
        try { [IO.File]::Open($lock,'Open','ReadWrite','None').Dispose() }
        catch { throw "Already open: $path" }
    }
    [void][IO.Directory]::CreateDirectory($path)
    [void][IO.File]::Open("$path\.ltkk-$key",[IO.FileMode]::OpenOrCreate).Dispose()
    Stage "$TomLab\FeatureCheck56\ProjectSettings\ProjectVersion.txt" "$path\ProjectSettings\ProjectVersion.txt"
    Stage "$src\Build\Editor\KKBuildSettings.cs" "$path\Assets\Editor\KKBuildSettings.cs"
}
function Launch($proj,$entry,$log,$tag) {
    $parent=[Diagnostics.Process]::GetCurrentProcess()
    $mask=$parent.ProcessorAffinity
    $argv=@('-batchmode','-force-d3d11','-projectPath',('"'+$proj+'"'),'-executeMethod',$entry,'-logFile',('"'+$log+'"'))
    if($entry -ne 'PlayerLab.Play'){$argv+='-quit'}
    try {
        if(($mask.ToInt64() -band 65535) -eq 65535){$parent.ProcessorAffinity=[intptr]65535}
        $proc=Start-Process $Unity -WindowStyle Hidden -ArgumentList $argv -WorkingDirectory $proj -PassThru
    } finally {$parent.ProcessorAffinity=$mask}
    Write-Host "$tag PID $($proc.Id)"
    if(!$proc.WaitForExit(7200000)){
        $proc.Kill()
        $proc.WaitForExit()
        throw "Unity timeout: $log"
    }
    $lines=@(Select-String -LiteralPath $log -Pattern '\[P2\]|error CS\d+|Shader error in|Exception:|Aborting batchmode|Crash!!!|more than 32 textures|too many texture' | ForEach-Object Line)
    $lines|Select-Object -Last 12|ForEach-Object {$_.Substring(0,[Math]::Min($_.Length,380))}
    if($proc.ExitCode -ne 0 -or !($lines -match "\[P2\] $tag PASS") -or ($lines -match 'Shader error in|error CS\d+|Crash!!!|Aborting batchmode|more than 32 textures|too many texture')){
        throw "Failed $tag code $($proc.ExitCode) log $log"
    }
}
if($Step -eq 'Helper'){
    $h="$Work\Helper"
    Init $h helper
    Stage "$src\Build\Editor\Helper.cs" "$h\Assets\Editor\Helper.cs"
    Stage "$src\Shaders\LTKKPack.shader" "$h\Assets\LTKKPack.shader"
    foreach($t in 'LiquidPatternRG','LiquidNormalPacked'){
        Stage "$KksRoot\Assets\Mods\liltoon\Texture\KKS\Skin\$t.png" "$h\Assets\$t.png"
    }
    Launch $h 'Helper.Build' "$run\helper.log" 'Helper'
    Stage "$h\Bundles\ltkkpack.unity3d" "$run\ltkkpack.unity3d"
    return
}
if ($Step -in 'Build','Stage','Quick','Runtime') {
    $cecil=Join-Path (Split-Path $Unity) 'Data\Managed\Mono.Cecil.dll'
    if($Step -eq 'Runtime'){
        & "$src/Build/BuildRuntime.ps1" -Out $run -Pack "$src/Inputs/ltkkpack.unity3d" -GameRoot $GameRoot -Cecil $cecil
        foreach($f in 'manifest.xml','liltoon.unity3d','origin.json','defaults.json','slots.csv'){
            Stage "$Content/$f" "$run/$f"
        }
        return
    }
    Init $author build
    & "$src/Build/BuildRuntime.ps1" -Out $runtime -Pack "$src/Inputs/ltkkpack.unity3d" -GameRoot $GameRoot -Cecil $cecil
    Stage "$runtime\LilToon.KK.Runtime.dll" "$author\Assets\Plugins\LilToon.KK.Runtime.dll"
    Stage "$src\Build\Editor\Port.cs" "$author\Assets\Editor\Port.cs"
    $argsStage=@()
    if($Step -eq 'Quick'){$argsStage+='--quick'}
    python -B "$src\Build\stage.py" $KksRoot $author @argsStage
    if($LASTEXITCODE){throw "Staging failed"}
    if($Step -eq 'Stage'){return}
    try{
        $env:LTKK_FILTER=$Filter
        Launch $author 'Port.Build' "$run\build.log" 'Build'
    }finally{$env:LTKK_FILTER=$null}
    foreach($file in 'defaults.json','manifest.xml','slots.csv','origin.json'){Stage "$author\Input\$file" "$run\$file"}
    foreach($file in 'LilToon.KK.Runtime.dll','KK_LilToon.dll','checks.json'){Stage "$runtime\$file" "$run\$file"}
    Stage "$author\Output\$bundle" "$run\liltoon.unity3d"
    return
}
if($Step -eq 'Chain'){
    $lab="$Work\ChainLab"
    Init $lab test
    Stage "$src\Build\Editor\PlayerLab.cs" "$lab\Assets\Editor\PlayerLab.cs"
    Stage "$src\Build\ChainCheck.cs" "$lab\Assets\ChainCheck.cs"
    Launch $lab 'PlayerLab.Player' "$run\standalone.log" 'Player'
    $managed="$lab\Player\Series_Data\Managed"
    if(Get-ChildItem $managed -Filter '*liltoon*.dll'){throw 'The clean host must not link the runtime'}
    $files=@('KK_LilToon.dll','LilToon.KK.Runtime.dll')
    Get-FileHash "$src\Build\ChainCheck.cs","$src\Build\Editor\PlayerLab.cs","$Content\liltoon.unity3d" |
        Select-Object @{n='file';e={Split-Path $_.Path -Leaf}},Hash | Export-Csv "$run\inputs.csv"
    foreach($process in 'Koikatu','CharaStudio','OtherPlayer'){
        $target="$run\$process"
        $base="$target\BepInEx"
        foreach($name in 'BepInEx','BepInEx.Preloader','0Harmony','Mono.Cecil','MonoMod.Utils','MonoMod.RuntimeDetour'){
            Stage "$GameRoot\BepInEx\core\$name.dll" "$base\core\$name.dll"
        }
        foreach($file in $files){Stage "$Content\$file" "$base\plugins\LilToonKK\$file"}
        Get-FileHash "$base\plugins\LilToonKK\*.dll"|Select-Object @{n='file';e={Split-Path $_.Path -Leaf}},Hash |
            Export-Csv "$target\plugin.csv"
        $env:LTKK_CHAIN=$target
        $env:LTKK_BUNDLE=(Resolve-Path "$Content\liltoon.unity3d").Path
        try{
            $log="$target\run.log"
            $argsPlayer=@('-screen-fullscreen','0','-screen-width','640','-screen-height','480','-logFile',('"'+$log+'"'))
            $proc=Start-Process "$lab\Player\Series.exe" -WindowStyle Hidden -ArgumentList $argsPlayer -WorkingDirectory $target -PassThru
            if(!$proc.WaitForExit(120000)){$proc.Kill();$proc.WaitForExit();throw 'Host timeout'}
            Select-String -Path $log -Pattern '\[Chain\]|Exception:' |Select-Object -Last 8 |ForEach-Object Line
            if($proc.ExitCode -ne 0 -or (Get-Content "$target\complete.txt" -Raw) -cne 'PASS'){throw "Host failed: $target"}
        }finally{$env:LTKK_CHAIN=$null;$env:LTKK_BUNDLE=$null}
    }
    return
}
if($Step -eq 'Ref19'){
    $lab="$Work\Ref19"
    $Unity=(Resolve-Path $ReferenceUnity).Path
    if((Test-Path $lab) -and !(Test-Path "$lab\.ltkk-ref")){throw 'Not a reference workspace'}
    [void][IO.Directory]::CreateDirectory($lab)
    [void][IO.File]::Open("$lab\.ltkk-ref",[IO.FileMode]::OpenOrCreate).Dispose()
    Stage "$KksRoot\ProjectSettings\ProjectVersion.txt" "$lab\ProjectSettings\ProjectVersion.txt"
    $archive=[IO.Compression.ZipFile]::OpenRead("$KksRoot\Build\LightAB83\lilToon_KKS_v1.0.5.zipmod")
    try{
        [IO.Compression.ZipFileExtensions]::ExtractToFile($archive.GetEntry("abdata/$bundle"),"$lab\liltoon.unity3d",$true)
    }finally{$archive.Dispose()}
}else{
    Init $lab test
    $Content=(Resolve-Path -LiteralPath $Content).Path
    Stage "$Content/LilToon.KK.Runtime.dll" "$lab/Assets/Plugins/LilToon.KK.Runtime.dll"
    Stage "$Content/liltoon.unity3d" "$lab/liltoon.unity3d"
    $runtime=$Content
}
Stage "$src/Build/Editor/PlayerLab.cs" "$lab/Assets/Editor/PlayerLab.cs"
Stage "$src/Tests/Defaults.shader" "$lab/Assets/Resources/LTKKDefaults.shader"
foreach($f in Get-ChildItem "$src/Tests" -File -Filter '*.cs'){
    Stage $f.FullName "$lab/Assets/$($f.Name)"
}
function Stamp($paths) {
    $lines=foreach($path in $paths) {
        $f=Get-Item -LiteralPath $path
        "$($f.Name):$((Get-FileHash $f.FullName).Hash)"
    }
    ($lines|Sort-Object) -join ","
}
$inputs=Stamp @((Get-ChildItem "$src/Tests" -File).FullName; "$src/Build/Editor/PlayerLab.cs")
$managed="$lab/Player/Series_Data/Managed"
if($Step -eq 'Player'){
    Launch $lab 'PlayerLab.Player' "$run\standalone.log" 'Player'
    Set-Content "$lab/Player/inputs.txt" ($inputs+";"+(Stamp "$managed/Assembly-CSharp.dll")) -NoNewline
}
if($Step -in 'Player','Check'){
    if((Get-Content "$lab/Player/inputs.txt" -Raw) -cne ($inputs+";"+(Stamp "$managed/Assembly-CSharp.dll")) -or
       (Get-FileHash "$managed/LilToon.KK.Runtime.dll").Hash -ne (Get-FileHash "$runtime/LilToon.KK.Runtime.dll").Hash) {
        throw "Rebuild the test player (-Step Player): stale tests or runtime"
    }
    Stage "$lab/Player/inputs.txt" "$run/inputs.txt"
    $zipmod=@(Get-ChildItem -LiteralPath $runtime -Filter '*.zipmod' -File)
    if($zipmod.Count -gt 1){throw "Ambiguous archives"}
    if($zipmod.Count){Get-FileHash $zipmod[0].FullName | Select-Object Hash |Export-Csv "$run/archive.csv"}
}
Set-Content "$run/tests.txt" $inputs -NoNewline
foreach($part in $Case.Split(',')){
    $target="$run\$part"
    if(Test-Path $target){throw 'Duplicate case'}
    [void][IO.Directory]::CreateDirectory($target)
    $env:LTKK_OUTPUT=$target
    $env:LTKK_GAME=$GameRoot
    $env:LTKK_CASE=$part
    $env:LTKK_RUNTIME=$runtime
    $env:LTKK_BUNDLE="$lab\liltoon.unity3d"
    try{
        if($Step -in 'Player','Check'){
            $exe="$lab\Player\Series.exe"
            $argv=@('-screen-fullscreen','0','-screen-width','640','-screen-height','480','-logFile',('"'+$target+'\run.log"'))
            if($BatchPlayer){$argv+='-batchmode'}
            if($SingleThreaded){$argv+='-force-gfx-direct'}
            $parent=[Diagnostics.Process]::GetCurrentProcess()
            $mask=$parent.ProcessorAffinity
            try {
                if($PlayerMask -and ($mask.ToInt64() -band $PlayerMask) -eq $PlayerMask){$parent.ProcessorAffinity=[intptr]$PlayerMask}
                $proc=Start-Process -FilePath $exe -WindowStyle Hidden -ArgumentList $argv -WorkingDirectory (Split-Path $exe) -PassThru
            }finally{$parent.ProcessorAffinity=$mask}
            if(!$proc.WaitForExit(600000)){$proc.Kill();$proc.WaitForExit();throw "Player timeout"}
            Select-String -Path "$target\run.log" -Pattern '\[P2\]|Shader error|Exception:' |Select-Object -Last 8 |ForEach-Object Line
            if($proc.ExitCode -ne 0){throw "Runtime failed: $($proc.ExitCode)"}
            if($zipmod.Count -and !(Select-String -Path "$target\run.log" -SimpleMatch 'KK streamed offset=' -Quiet)){
                throw "Failed archive path: $part"
            }
        }else{Launch $lab 'PlayerLab.Play' "$target\run.log" 'Play'}
        if((Get-Content -LiteralPath "$target\complete.txt" -Raw) -cne 'PASS'){throw "Incomplete $part"}
        Get-FileHash -LiteralPath "$lab\liltoon.unity3d" |Select-Object Hash |Export-Csv "$target\bundle.csv"
        if($Step -ne 'Ref19'){
            Get-FileHash "$lab\Assets\Plugins\LilToon.KK.Runtime.dll","$runtime\KK_LilToon.dll" |
                Select-Object @{n='file';e={Split-Path $_.Path -Leaf}},Hash |Export-Csv "$target\plugin.csv"
        }
    }finally{
        foreach($key in 'OUTPUT','GAME','CASE','RUNTIME','BUNDLE'){[Environment]::SetEnvironmentVariable("LTKK_$key",$null)}
    }
}
