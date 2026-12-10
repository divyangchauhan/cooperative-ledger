param(
    [string]$DotNet = 'dotnet',
    [Parameter(Mandatory)][string]$Iscc
)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
if ($env:OS -ne 'Windows_NT') { throw 'Build the installer on Windows.' }
if (!(Test-Path -LiteralPath $Iscc)) { throw 'Supply the path to the Inno Setup 6 compiler with -Iscc.' }
[xml]$project = Get-Content "$root/src/CooperativeLedger.Desktop/CooperativeLedger.Desktop.csproj"
$version = [version]$project.Project.PropertyGroup.Version
if ($version.Revision -ge 0) { throw 'Use a three-part app version.' }
$run = Join-Path $root ('artifacts/installer/' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,6))
$publishRoot = Join-Path $run 'payload'
New-Item -ItemType Directory -Path $publishRoot -Force | Out-Null
Push-Location $root
try {
    foreach ($rid in 'win-x64','win-x86') {
        $stage = Join-Path $publishRoot $rid
        & $DotNet publish src/CooperativeLedger.Desktop -c Release -r $rid --self-contained true -o $stage --nologo -p:RestoreLockedMode=true -p:DebugType=None -p:DebugSymbols=false
        if ($LASTEXITCODE -ne 0) { throw "Publish failed for $rid." }
        $privateFiles = Get-ChildItem $stage -Recurse -File | Where-Object {
            $_.Name -match '\.(sqlite|sqlite3|db)(-wal|-shm|-journal)?$|\.(xlsx|pfx|pdb)$|CREDENTIALS|mock|demo|test' -or $_.Name -eq 'ledger-location.json'
        }
        if ($privateFiles) { throw ('Unexpected data or development files in installer: ' + ($privateFiles.Name -join ', ')) }
        $app = Get-Item "$stage/CooperativeLedger.Desktop.exe"
        if ($app.VersionInfo.FileVersion -ne "$version.0") { throw 'Published app version does not match the installer.' }
    }
    & $Iscc '/Q' "/DAppVersion=$version" "/DPublishRoot=$publishRoot" "/DArtifactDirectory=$run" "$root/packaging/installer.iss"
    if ($LASTEXITCODE -ne 0) { throw 'Installer compilation failed.' }
    $installer = Join-Path $run "CooperativeLedger-$version-Setup.exe"
    Get-FileHash $installer -Algorithm SHA256 | Select-Object Path,Hash | ConvertTo-Json | Set-Content "$run/SHA256.json"
    Write-Output "Windows installer: $installer"
    Write-Output 'This installer is unsigned. It contains the app and runtime, with no ledger or sample accounts.'
} finally { Pop-Location }
