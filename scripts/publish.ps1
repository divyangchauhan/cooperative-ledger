param([string]$DotNet = 'dotnet', [ValidateSet('win-x64','win-arm64')][string]$Runtime = 'win-x64')
$ErrorActionPreference = 'Stop'
Push-Location (Split-Path $PSScriptRoot -Parent)
try {
    $output = Join-Path (Get-Location) "artifacts/portable/$Runtime"
    & $DotNet publish src/CooperativeLedger.Desktop --configuration Release --runtime $Runtime --self-contained true --output $output --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Publish failed.' }
    $archive = Join-Path (Get-Location) "artifacts/CooperativeLedger-0.1.0-$Runtime.zip"
    Compress-Archive -Path "$output/*" -DestinationPath $archive -Force
    Write-Output "Portable application: $archive"
} finally { Pop-Location }
