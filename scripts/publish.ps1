param([ValidatePattern('^[0-9]+\.[0-9]+\.[0-9]+$')][string]$Version)
. "$PSScriptRoot\common.ps1"
$buildVersion=([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.Version
if($buildVersion -notmatch '^\d+\.\d+\.\d+$' -or ($Version -and $Version -ne $buildVersion)){throw 'Version mismatch'}
$root = (New-Item -ItemType Directory -Force -Path .\artifacts).FullName
if($Version){$root=(New-Item -ItemType Directory -Force -Path (Join-Path $root $Version)).FullName}
$stage = (New-Item -ItemType Directory -Path (Join-Path $root ([guid]::NewGuid().ToString()))).FullName
$name = 'MiliDesk-win-x64'
$out = Join-Path $stage $name
Invoke-DotNetChecked publish .\src\MiliDesk.App\MiliDesk.App.csproj -c Release -r win-x64 --self-contained true --no-restore '--property:PublishTrimmed=false' '--property:DebugType=None' '--property:DebugSymbols=false' -o $out
Copy-Item -LiteralPath 'LICENSE','THIRD_PARTY_NOTICES.md','README.md','README.en.md','PRIVACY.md','SECURITY.md','CHANGELOG.md','CONTRIBUTING.md' -Destination $out
$docs = (New-Item -ItemType Directory -Path (Join-Path $out 'docs')).FullName
Get-ChildItem -LiteralPath 'docs' -File | Where-Object { $_.Extension -in '.png','.gif','.md' } | Copy-Item -Destination $docs
Copy-Item -LiteralPath 'licenses' -Destination $out -Recurse
$required = @('README.md','README.en.md','docs\ACCEPTANCE-3.0.md','PRIVACY.md','SECURITY.md','MiliDesk.exe','MiliDesk.dll','coreclr.dll','PresentationFramework.dll','e_sqlite3.dll','Microsoft.Data.Sqlite.dll','LICENSE','THIRD_PARTY_NOTICES.md','licenses\Apache-2.0.txt','licenses\WPF.txt','assets\LICENSE.md','assets\mili.ico','assets\stories.json','assets\furniture.json','assets\community\index.json','assets\cats\mili\actions.json','assets\audio\pet.wav','assets\audio\bell.wav','assets\audio\eat.wav','assets\audio\land.wav')
$required+=@('assets\studio\cake.png','assets\workshop\snowdrop.milipack','assets\studio\day.png','assets\studio\night.png','assets\studio\rain.png')
foreach($id in 0..2){$required+="assets\studio\bed$id.png"}
foreach($id in 1..8){$required+="assets\studio\wear$id.png"}
foreach($id in 0..5){$required+="assets\studio\map$id.png";$required+="assets\studio\toy$id.png"; $required+="assets\studio\portrait$id.png"}
foreach($id in 0..6){$required+="assets\studio\nav$id.png"}
foreach($id in 6..11){$required+="assets\studio\portrait$id.png"}
foreach($id in 0,1,2,10,11,12,20,21,22,30,31,32,40,41,50,51,52){$required+="assets\studio\find$id.png"}
foreach($id in 8..79){$required+="assets\studio\decor$id.png"}
foreach($id in 2..11){$required+="assets\workshop\friend$id.milipack"}
foreach($id in 0..10){$required+="assets\studio\item$id.png"}
foreach($id in 1..11){foreach($light in 'day','night','rain'){$required+="assets\studio\room$id$light.png"}}
foreach($fx in 'Sprout','Butterfly','Sun','Moon','Glow','Leaf','Snow','Umbrella','Puddle','Lantern','Cake','Pumpkin','Stocking','Print'){foreach($i in 0..3){$required+="assets\studio\fx$fx$i.png"}}
$actions = Get-Content -LiteralPath "$out\assets\cats\mili\actions.json" -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($action in $actions) {
    foreach ($frame in $action.frames) { $required += "assets\cats\mili\$frame" }
}
foreach ($item in $required) {
    if (!(Test-Path -LiteralPath (Join-Path $out $item) -PathType Leaf)) { throw "Missing $item" }
}
$files = Get-ChildItem -LiteralPath $out -Recurse -File -Force
foreach ($file in $files) {
    if ($file.Name -match '(\.db.*|\.sqlite[0-9]*|\.log|\.bak|\.bin|\.pfx|\.key|\.pem|\.user|\.env.*|\.trx|\.pdb)$') { throw "Unexpected file $file" }
    if ($file.Extension -in '.md','.json','.txt','.config','.xml' -and (Select-String -LiteralPath $file.FullName -Pattern 'sk-[a-zA-Z0-9_\-]{20,}|Bearer\s+[A-Za-z0-9._-]{18,}' -Quiet)) { throw "Review $file" }
}
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip=Join-Path $stage "$name.zip"
$writer=[IO.Compression.ZipFile]::Open($zip,[IO.Compression.ZipArchiveMode]::Create)
try {
    foreach ($file in $files) {
        $entry = $file.FullName.Substring($stage.Length+1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($writer,$file.FullName,$entry,[IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $writer.Dispose() }
$archive=[IO.Compression.ZipFile]::OpenRead($zip)
try {
    if ($archive.Entries.Count -lt $files.Count) { throw 'Incomplete ZIP' }
    foreach ($item in $required) {
        if (!$archive.GetEntry("$name/$($item.Replace('\','/'))")) {throw "Missing in zip: $item"}
    }
} finally { $archive.Dispose() }
$sha=(Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash
"$sha  $name.zip" | Set-Content -LiteralPath "$zip.sha256" -Encoding ASCII
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$setup=Join-Path $stage 'MiliDesk-Setup.exe'
$stamp=Join-Path $stage 'BuildInfo.cs'
"[assembly: System.Reflection.AssemblyVersion(`"$buildVersion.0`")]" | Set-Content -LiteralPath $stamp -Encoding ASCII
& $compiler /nologo /target:winexe /platform:x64 /optimize+ /codepage:65001 /reference:System.IO.Compression.dll /reference:System.Windows.Forms.dll /reference:Microsoft.CSharp.dll "/resource:$zip,payload" "/win32icon:assets\mili.ico" "/out:$setup" scripts\Setup.cs $stamp
if($LASTEXITCODE -ne 0){ throw 'Setup failed' }
if([Reflection.AssemblyName]::GetAssemblyName($setup).Version.ToString(3) -ne $buildVersion){throw 'Setup version mismatch'}
$setupHash=(Get-FileHash -LiteralPath $setup -Algorithm SHA256).Hash
"$setupHash  MiliDesk-Setup.exe" | Set-Content -LiteralPath "$setup.sha256" -Encoding ASCII
$previous=Join-Path $stage 'previous'
foreach ($item in @($name,"$name.zip","$name.zip.sha256","MiliDesk-Setup.exe","MiliDesk-Setup.exe.sha256")) {
    $target=Join-Path $root $item
    if (Test-Path -LiteralPath $target) {
        $resolved=(Resolve-Path -LiteralPath $target).Path
        if ((Split-Path $resolved -Parent) -ne $root -or ((Get-Item -LiteralPath $resolved).Attributes -band [IO.FileAttributes]::ReparsePoint)) {throw 'Unexpected destination'}
        New-Item -ItemType Directory -Force -Path $previous | Out-Null
        Move-Item -LiteralPath $resolved -Destination $previous
    }
    Move-Item -LiteralPath (Join-Path $stage $item) -Destination $root
}
Write-Output "$sha  $root\$name.zip"
