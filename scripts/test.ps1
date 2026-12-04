param([string]$DotNet = 'dotnet')
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Run Cooperative Ledger verification on Windows.' }
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & $DotNet test tests/CooperativeLedger.Tests --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Application tests failed.' }
    & $DotNet run --project tests/CooperativeLedger.Desktop.Smoke --configuration Release
    if ($LASTEXITCODE -ne 0) { throw 'WPF smoke checks failed.' }
} finally { Pop-Location }
