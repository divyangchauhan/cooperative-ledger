param()
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName PresentationCore, PresentationFramework, WindowsBase
$root = Split-Path $PSScriptRoot -Parent
$source = Join-Path $root 'src/CooperativeLedger.Desktop/Assets/Logo.xaml'
$drawing = [Windows.Markup.XamlReader]::Parse([IO.File]::ReadAllText($source))
$appAssets = Join-Path $root 'src/CooperativeLedger.Desktop/Assets'
$storeAssets = Join-Path $root 'packaging/Assets'
$listingAssets = Join-Path $root 'docs/store/assets'
New-Item -ItemType Directory -Force $storeAssets, $listingAssets | Out-Null
function Write-Logo([string]$Path, [int]$Width, [int]$Height, [double]$Inset = 0) {
    $visual = [Windows.Media.DrawingVisual]::new()
    $context = $visual.RenderOpen()
    $size = [Math]::Min($Width, $Height) * (1 - 2 * $Inset)
    $context.DrawImage($drawing, [Windows.Rect]::new(($Width-$size)/2, ($Height-$size)/2, $size, $size))
    $context.Close()
    $bitmap = [Windows.Media.Imaging.RenderTargetBitmap]::new($Width, $Height, 96, 96, [Windows.Media.PixelFormats]::Pbgra32)
    $bitmap.Render($visual)
    $encoder = [Windows.Media.Imaging.PngBitmapEncoder]::new()
    $encoder.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($bitmap))
    $stream = [IO.File]::Create($Path)
    try { $encoder.Save($stream) } finally { $stream.Dispose() }
}
Write-Logo "$appAssets/Logo.png" 256 256
Write-Logo "$listingAssets/AppIcon-300.png" 300 300
foreach ($scale in 100,125,150,200,400) {
    foreach ($entry in @(@('Square44x44Logo',44,44), @('Square150x150Logo',150,150), @('StoreLogo',50,50))) {
        Write-Logo "$storeAssets/$($entry[0]).scale-$scale.png" ([Math]::Ceiling($entry[1]*$scale/100)) ([Math]::Ceiling($entry[2]*$scale/100)) 0.08
    }
}
foreach ($size in 16,24,32,48,256) {
    Write-Logo "$storeAssets/Square44x44Logo.targetsize-${size}_altform-unplated.png" $size $size
}
$sizes = @(16,20,24,32,40,48,64,128,256)
$frames = foreach ($size in $sizes) {
    $temp = Join-Path ([IO.Path]::GetTempPath()) ([Guid]::NewGuid().ToString() + '.png')
    try { Write-Logo $temp $size $size; ,([IO.File]::ReadAllBytes($temp)) }
    finally { Remove-Item -LiteralPath $temp -ErrorAction SilentlyContinue }
}
$writer = [IO.BinaryWriter]::new([IO.File]::Create("$appAssets/App.ico"))
try {
    $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]$sizes.Count)
    $offset = 6 + 16 * $sizes.Count
    for ($i = 0; $i -lt $sizes.Count; $i++) {
        $dimension = if ($sizes[$i] -eq 256) { 0 } else { $sizes[$i] }
        $writer.Write([byte]$dimension); $writer.Write([byte]$dimension)
        $writer.Write([uint16]0); $writer.Write([uint16]1); $writer.Write([uint16]32)
        $writer.Write([uint32]$frames[$i].Length); $writer.Write([uint32]$offset)
        $offset += $frames[$i].Length
    }
    foreach ($frame in $frames) { $writer.Write([byte[]]$frame) }
} finally { $writer.Dispose() }
Write-Output 'Generated application icon, package logos and 300px Store icon from Logo.xaml.'
