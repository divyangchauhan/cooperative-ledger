param(
    [string]$DotNet = 'dotnet',
    [ValidateSet('win-x86','win-x64')][string[]]$Runtime = @('win-x64','win-x86'),
    [string]$IdentityPath,
    [string]$SdkBin
)
$ErrorActionPreference = 'Stop'
if ($env:OS -ne 'Windows_NT') { throw 'Package Cooperative Ledger on Windows.' }
$root = Split-Path $PSScriptRoot -Parent
if (!$IdentityPath) { $IdentityPath = Join-Path $root 'packaging/identity.json' }
$identity = Get-Content -LiteralPath $IdentityPath -Raw | ConvertFrom-Json
foreach ($field in 'Name','Publisher','PublisherDisplayName','DisplayName') {
    if ([string]::IsNullOrWhiteSpace($identity.$field) -or $identity.$field -match 'REPLACE|TODO') { throw "Missing Partner Center identity field: $field" }
}
if ($identity.Name -notmatch '^[A-Za-z0-9.-]{3,50}$' -or !$identity.Publisher.StartsWith('CN=')) { throw 'Invalid package identity.' }
if (!$SdkBin) {
    $sdkRoot = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits/10/bin'
    $SdkBin = Get-ChildItem $sdkRoot -Directory | Where-Object { $_.Name -match '^10\.0\.\d+\.0$' } |
        Sort-Object { [version]$_.Name } -Descending | ForEach-Object { Join-Path $_.FullName 'x64' } |
        Where-Object { (Test-Path "$_/makeappx.exe") -and (Test-Path "$_/makepri.exe") } | Select-Object -First 1
}
if (!$SdkBin -or !(Test-Path "$SdkBin/makeappx.exe") -or !(Test-Path "$SdkBin/makepri.exe")) { throw 'Install the Windows SDK packaging tools or supply -SdkBin.' }
[xml]$project = Get-Content "$root/src/CooperativeLedger.Desktop/CooperativeLedger.Desktop.csproj"
$appVersion = [version]$project.Project.PropertyGroup.Version
if ($appVersion.Major -lt 1 -or $appVersion.Revision -gt 0) { throw 'Use a three-part application version with a nonzero major for Store packaging.' }
$version = "$($appVersion.Major).$($appVersion.Minor).$($appVersion.Build).0"
foreach ($part in $version.Split('.')) { if ([int]$part -gt 65535) { throw 'Version parts must be at most 65535.' } }
$run = Join-Path $root ('artifacts/msix/' + (Get-Date -Format 'yyyyMMdd-HHmmss') + '-' + [Guid]::NewGuid().ToString('N').Substring(0,6))
$packages = Join-Path $run 'packages'
New-Item -ItemType Directory -Force $packages | Out-Null
Push-Location $root
try {
    foreach ($rid in ($Runtime | Select-Object -Unique)) {
        $arch = $rid.Replace('win-','')
        $stage = Join-Path $run $rid
        & $DotNet publish src/CooperativeLedger.Desktop -c Release -r $rid --self-contained true -o $stage --nologo -p:RestoreLockedMode=true -p:DebugType=None -p:DebugSymbols=false
        if ($LASTEXITCODE -ne 0) { throw "Publish failed for $rid." }
        Copy-Item "$root/packaging/Assets" $stage -Recurse
        # Base files also support tools that do not resolve scale qualifiers.
        foreach ($name in 'StoreLogo','Square44x44Logo','Square150x150Logo') {
            Copy-Item "$stage/Assets/$name.scale-100.png" "$stage/Assets/$name.png"
        }
        [xml]$manifest = Get-Content "$root/packaging/AppxManifest.xml"
        $manifest.Package.Identity.Name = $identity.Name
        $manifest.Package.Identity.Publisher = $identity.Publisher
        $manifest.Package.Identity.Version = $version
        $manifest.Package.Identity.ProcessorArchitecture = $arch
        $manifest.Package.Properties.DisplayName = $identity.DisplayName
        $manifest.Package.Properties.PublisherDisplayName = $identity.PublisherDisplayName
        $manifest.Package.Applications.Application.VisualElements.DisplayName = $identity.DisplayName
        $manifest.Save("$stage/AppxManifest.xml")
        $config = Join-Path $run "pri-$arch.xml"
        & "$SdkBin/makepri.exe" createconfig /cf $config /dq en-US /o
        if ($LASTEXITCODE -ne 0) { throw 'MakePri configuration failed.' }
        [xml]$priConfig = Get-Content $config
        $priConfig.resources.index.startIndexAt = 'Assets'
        $priConfig.resources.RemoveChild($priConfig.resources.packaging) | Out-Null
        $priConfig.Save($config)
        & "$SdkBin/makepri.exe" new /pr $stage /cf $config /mn "$stage/AppxManifest.xml" /of "$stage/resources.pri" /o
        if ($LASTEXITCODE -ne 0) { throw 'MakePri resource indexing failed.' }
        $privateFiles = Get-ChildItem $stage -Recurse -File | Where-Object { $_.Name -match '\.(sqlite|sqlite3|db)(-wal|-shm|-journal)?$|\.(xlsx|pfx|pdb)$|CREDENTIALS' }
        if ($privateFiles) { throw 'The staging folder contains data, credentials, certificates or debug symbols.' }
        $package = Join-Path $packages "CooperativeLedger-$version-$arch.msix"
        & "$SdkBin/makeappx.exe" pack /d $stage /p $package /o /h SHA256
        if ($LASTEXITCODE -ne 0) { throw "MakeAppx validation failed for $rid." }
    }
    $bundle = Join-Path $run "CooperativeLedger-$version.msixbundle"
    & "$SdkBin/makeappx.exe" bundle /d $packages /p $bundle /bv $version /o
    if ($LASTEXITCODE -ne 0) { throw 'MakeAppx bundle validation failed.' }
    Get-FileHash $bundle, "$packages/*.msix" -Algorithm SHA256 | Select-Object Path,Hash | ConvertTo-Json | Set-Content "$run/SHA256.json"
    Write-Output "Unsigned Store upload: $bundle"
    Write-Output 'The Store signs uploads. For local install tests, sign a separate copy with a trusted development certificate.'
} finally { Pop-Location }
