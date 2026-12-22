param([Parameter(Mandatory=$true)][ValidatePattern('^\d+\.\d+\.\d+$')][string]$Version)
. "$PSScriptRoot\common.ps1"
$root=(Resolve-Path -LiteralPath "artifacts\$Version").Path
$setup=Join-Path $root "MiliDesk-Setup.exe"
$ui=Join-Path $root "MiliDesk-win-x64\MiliDesk.exe"
$product=(Get-Item -LiteralPath $ui).VersionInfo.ProductVersion
if (!$product.StartsWith($Version+'+')){throw 'Incorrect ProductVersion'}
if ($env:SourceRevisionId -and $product -ne "$Version+$env:SourceRevisionId"){throw 'Different commit'}
if ([Reflection.AssemblyName]::GetAssemblyName($setup).Version.ToString(3) -ne $Version){throw 'Incorrect installer version'}
$prior=@(Get-ChildItem -LiteralPath $root -Directory -Filter 'setup-test-*' | ForEach-Object FullName)
$check=Start-Process -FilePath $setup -ArgumentList '--verify' -WindowStyle Hidden -PassThru
if (!$check.WaitForExit(60000) -or $check.ExitCode -ne 0){throw 'Installer validation failed'}
$copy=@(Get-ChildItem -LiteralPath $root -Directory -Filter 'setup-test-*'|Where-Object {$_.FullName -notin $prior})
if ($copy.Count -ne 1){throw 'No distinct verification folder'}
$dir=$copy[0].FullName
python scripts\verify.py $root $dir $product
if ($LASTEXITCODE){throw 'Archive or test failures'}
$exe=Join-Path $dir 'MiliDesk.exe'
$a=Start-Process -FilePath $exe -ArgumentList '--smoke' -PassThru
Start-Sleep -Milliseconds 850
$b=Start-Process -FilePath $exe -ArgumentList '--smoke' -PassThru
if (!$a.WaitForExit(50000) -or !$b.WaitForExit(50000) -or $a.ExitCode -ne 0 -or $b.ExitCode -ne 0){throw 'Smoke process failed'}
$smoke=Get-Content -LiteralPath "$dir\smoke.log" -Encoding UTF8 -Raw
Write-Output $smoke
$report=Join-Path $root TEST-REPORT.md
Add-Content -LiteralPath $report -Encoding UTF8 -Value ("`n## Windows smoke`n`n"+$smoke)
foreach($key in 'aligned','visible','second','corner','inactive','pass','menu','room','diary','read','done','todoOpen','rabbit','workshop','editor','reset','family','hub','adoption','effects','theatre','gif','travel','grove','coat','community','world'){
    if ($smoke -notmatch ("\b"+$key+"=True\b")){throw "Failed smoke probe $key"}
}
if ($smoke -match 'occluded=True'){Add-Content -LiteralPath $report -Value 'Pointer test occluded, retest required'}
elseif ($smoke -notmatch 'body=True' -or $smoke -notmatch 'recovered=True'){throw 'Hit or recovery failed'}
Add-Content -LiteralPath $report -Encoding UTF8 -Value 'See docs/PROGRESS.md and docs/MANUAL_TESTS.md for remaining hardware checks.'
