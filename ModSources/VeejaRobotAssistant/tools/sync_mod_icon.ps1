# Export the 30px tModLoader settings icon from the text-free badge artwork.
param([switch]$Check)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$root = Split-Path -Parent $PSScriptRoot
$target = Join-Path $root 'icon_small.png'
$source = [System.Drawing.Bitmap]::new((Join-Path $PSScriptRoot 'robot_badge.png'))
$frame = [System.Drawing.Bitmap]::new((Join-Path $PSScriptRoot '../../../branding/mini-frame.png'))
$small = [System.Drawing.Bitmap]::new(30, 30)
try {
    if ($frame.Size -ne $small.Size) { throw 'Expected a 30x30 Veeja frame' }
    if ($source.Width -ne 120 -or $source.Height -ne 120) { throw 'Expected a 120x120 robot_badge.png' }
    $graphics = [System.Drawing.Graphics]::FromImage($small)
    try {
        $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
        $graphics.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::Half
        $graphics.Clear([System.Drawing.Color]::FromArgb(30, 0, 106))
        $graphics.DrawImage($source, [System.Drawing.Rectangle]::new(0,1,28,26))
    } finally { $graphics.Dispose() }
    # Copy the shared brand pixels verbatim, including the original edge alpha.
    for ($y = 0; $y -lt 30; $y++) {
        for ($x = 0; $x -lt 30; $x++) {
            $pixel = $frame.GetPixel($x, $y)
            if ($pixel.A) { $small.SetPixel($x, $y, $pixel) }
        }
    }
    if (!$Check) { $small.Save($target, [System.Drawing.Imaging.ImageFormat]::Png) }
    $actual = [System.Drawing.Bitmap]::new($target)
    try {
        if ($actual.Size -ne $small.Size) { throw 'Expected a 30x30 icon_small.png' }
        for ($y = 0; $y -lt 30; $y++) {
            for ($x = 0; $x -lt 30; $x++) {
                if ($actual.GetPixel($x,$y) -ne $small.GetPixel($x,$y)) {
                    throw 'Mod icons differ. Run tools/sync_mod_icon.ps1'
                }
            }
        }
    } finally { $actual.Dispose() }
    Write-Output 'PASS: icon_small.png matches robot artwork and Veeja frame'
} finally {
    $frame.Dispose()
    $source.Dispose()
    $small.Dispose()
}
