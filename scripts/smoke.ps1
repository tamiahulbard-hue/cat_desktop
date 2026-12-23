param([Parameter(Mandatory=$true)][string]$Directory)
$ErrorActionPreference='Stop'
$exe=(Resolve-Path -LiteralPath (Join-Path $Directory 'MiliDesk.exe')).Path
function Invoke-WindowTest([string]$ProfileId,[string]$Expected){
    $arguments=@('--smoke',$ProfileId)
    $a=Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    Start-Sleep -Milliseconds 750
    $b=Start-Process -FilePath $exe -ArgumentList $arguments -PassThru
    if(!$a.WaitForExit(30000) -or !$b.WaitForExit(30000)){throw 'Smoke timeout'}
    $log=Get-Content -LiteralPath (Join-Path $Directory 'smoke.log') -Raw -Encoding UTF8
    Write-Output $log
    if($a.ExitCode -or $b.ExitCode -or !$log.StartsWith('ok ') -or $log -match 'False' -or !$log.Contains($Expected)){throw "Smoke failed $log"}
}
foreach ($mode in @('fresh','upgrade')){
    $id=[guid]::NewGuid().ToString('N')
    $folder=Join-Path $Directory "test-$id"
    $legacy=Join-Path $folder 'mili.db'
    if($mode -eq 'upgrade'){
        python "$PSScriptRoot/seed.py" $folder
        if($LASTEXITCODE){throw 'Seed failed'}
        $hash=(Get-FileHash -LiteralPath $legacy).Hash
    }
    Write-Output $mode
    Invoke-WindowTest $id 'kinds=12'
    Invoke-WindowTest $id 'restart=true'
    $save=Get-Content -LiteralPath (Join-Path $folder 'pets.json') -Raw -Encoding UTF8
    if($save.Contains('test-private-field')){throw 'Unexpected migrated data'}
    if($mode -eq 'upgrade' -and ((Get-FileHash -LiteralPath $legacy).Hash -ne $hash -or !$save.Contains('"LegacyId":100'))){throw 'Legacy migration failed'}
}
