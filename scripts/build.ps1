param([string]$DotNet = 'dotnet', [string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Build Cooperative Ledger on Windows.' }
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    & $DotNet build CooperativeLedger.slnx --configuration $Configuration --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
} finally { Pop-Location }
