. "$PSScriptRoot\common.ps1"
Invoke-DotNetChecked test .\MiliDesk.slnx -c Release --no-build --logger trx --results-directory .\artifacts\tests
