#Requires -Version 7.2
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Work,
    [Parameter(Mandatory)][string]$GameRoot,
    [Parameter(Mandatory)][string]$Unity,
    [Parameter(Mandatory)][string]$ReferenceUnity,
    [string]$KksRoot="$PSScriptRoot\..\Reference",
    [string]$TomLab=$KksRoot,
    [string]$Author='',
    [string]$Build='',
    [string]$Dest=''
)
Set-StrictMode -Version Latest
$ErrorActionPreference='Stop'
$Work=[IO.Path]::GetFullPath($Work)
if(Test-Path -LiteralPath $Work){throw 'Use a fresh scratch folder outside the source and the game'}
if(!$Dest){$Dest=Join-Path $Work 'Validated'}
if(Test-Path -LiteralPath $Dest){throw 'Choose a fresh release destination'}
if([bool]$Author -ne [bool]$Build){throw 'Both -Build and -Author are required to reuse a full shader build'}
$config=@{Work=$Work;GameRoot=$GameRoot;Unity=$Unity;ReferenceUnity=$ReferenceUnity;KksRoot=$KksRoot;TomLab=$TomLab}
function Run([string]$Step,[string]$Case='series',[string]$Content=''){
    & "$PSScriptRoot/Run.ps1" @config -Step $Step -Case $Case -Content $Content | Out-Host
    $set=@(Get-ChildItem -LiteralPath "$Work/Results" -Directory -Filter "*-$Step")
    if($set.Count -ne 1){throw "Missing result for $Step"}
    return $set[0].FullName
}
$referenceFile="$KksRoot/Build/LightAB83/lilToon_KKS_v1.0.5.zipmod"
if((Get-FileHash -LiteralPath $referenceFile).Hash -ne '5e0b66272affeffb021dd3c3296a1875a124a9ad36d5188406f4201e74cba9cf'){
    throw 'Wrong reference zipmod'
}
if(!$Build){
    $Build=Run Build
    $Author="$Work/Author"
}
$recompiled=Run Runtime -Content $Build
$stage="$Work/QA"
python -B "$PSScriptRoot/package.py" $KksRoot $Build $stage
if($LASTEXITCODE){throw "Packaging failed"}
$common='series,effects,passes,normals,layers,mixed,queues,light,probes,defaults'
$player=Run Player -Content $stage -Case "persistWrite,persistRead,switching,nativehair,matrix,plugin,events,native,encoding,$common"
$reference=Run Ref19 -Case $common
$chain=Run Chain -Content $stage
python -B "$PSScriptRoot/report.py" --root $KksRoot --build $Build --author $Author --stage $stage --player $player --reference $reference --chain $chain --tomlab $TomLab --recompiled $recompiled --dest $Dest
if($LASTEXITCODE){throw 'Distribution blocked'}
