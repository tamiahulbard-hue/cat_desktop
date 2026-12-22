param([Parameter(Mandatory=$true)][string]$Directory)
$ErrorActionPreference='Stop'
$exe=(Resolve-Path -LiteralPath (Join-Path $Directory 'MiliDesk.exe')).Path
$a=Start-Process -FilePath $exe -ArgumentList '--smoke' -PassThru
Start-Sleep -Milliseconds 750
$b=Start-Process -FilePath $exe -ArgumentList '--smoke' -PassThru
if(!$a.WaitForExit(30000) -or !$b.WaitForExit(30000)){throw 'Smoke timeout'}
$log=Get-Content -LiteralPath (Join-Path $Directory 'smoke.log') -Raw -Encoding UTF8
Write-Output $log
if($a.ExitCode -or $b.ExitCode -or !$log.StartsWith('ok ') -or $log -match 'False'){throw 'Smoke failed'}
