. "$PSScriptRoot\common.ps1"
Invoke-DotNetChecked restore .\MiliDesk.slnx --locked-mode
Invoke-DotNetChecked build .\MiliDesk.slnx -c Release --no-restore
