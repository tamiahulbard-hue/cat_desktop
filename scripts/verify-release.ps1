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
$smoke=& "$PSScriptRoot\smoke.ps1" -Directory $dir
$smoke
Add-Content -LiteralPath (Join-Path $root 'TEST-REPORT.md') -Encoding utf8 -Value ("`n## Windows smoke`n`n"+($smoke -join "`n`n"))
