param([string]$DotNet = 'dotnet')
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & $DotNet test tests/CooperativeLedger.Tests --configuration Release --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Application tests failed.' }
    if ($env:OS -eq 'Windows_NT') {
        & $DotNet run --project tests/CooperativeLedger.Desktop.Smoke --configuration Release
        if ($LASTEXITCODE -ne 0) { throw 'WPF smoke checks failed.' }
    }
} finally { Pop-Location }
