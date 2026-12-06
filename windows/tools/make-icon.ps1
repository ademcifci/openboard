# Draws the OpenBoard app icon and writes every icon file the Windows app uses.
# The artwork is the Mac app's standard icon (the "Columns" style, light look) from
# mac-reference/Sources/OpenBoard/AppIconArt.swift: a white tile with three black rounded bars, on a 100 x 100 grid
# scaled to 58 % of the tile. Run from Windows PowerShell:  powershell -File tools\make-icon.ps1
param([switch]$Dark)   # the Mac app's dark look: black tile, white bars

$ErrorActionPreference = "Stop"
Add-Type -AssemblyName System.Drawing
$assets = Join-Path (Split-Path $PSScriptRoot -Parent) "OpenBoard.Win\Assets"

function New-RoundedRect([single]$x, [single]$y, [single]$w, [single]$h, [single]$r) {
    $d = [Math]::Min($r * 2, [Math]::Min($w, $h))
    $p = New-Object System.Drawing.Drawing2D.GraphicsPath
    $p.AddArc($x, $y, $d, $d, 180, 90)
    $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90)
    $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure()
    return $p
}

# Draws the tile with its top-left corner at ($left, $top), $side pixels wide.
function Draw-Tile($g, [single]$left, [single]$top, [single]$side) {
    $light = -not $Dark
    $top1 = if ($light) { [System.Drawing.Color]::FromArgb(255, 255, 255, 255) } else { [System.Drawing.Color]::FromArgb(255, 41, 41, 41) }
    $top2 = if ($light) { [System.Drawing.Color]::FromArgb(255, 232, 232, 232) } else { [System.Drawing.Color]::FromArgb(255, 10, 10, 10) }
    $ink = if ($light) { [System.Drawing.Color]::FromArgb(255, 15, 15, 15) } else { [System.Drawing.Color]::White }
    $edgeColor = if ($light) { [System.Drawing.Color]::FromArgb(26, 0, 0, 0) } else { [System.Drawing.Color]::FromArgb(31, 255, 255, 255) }

    $tile = New-RoundedRect $left $top $side $side ($side * 0.225)
    $rect = New-Object System.Drawing.RectangleF($left, $top, $side, $side)
    $fill = New-Object System.Drawing.Drawing2D.LinearGradientBrush($rect, $top1, $top2, 90)
    $g.FillPath($fill, $tile)
    $edgeWidth = [Math]::Max($side * 0.008, 0.5)
    $pen = New-Object System.Drawing.Pen($edgeColor, $edgeWidth)
    $inset = $edgeWidth / 2
    $g.DrawPath($pen, (New-RoundedRect ($left + $inset) ($top + $inset) ($side - $edgeWidth) ($side - $edgeWidth) ($side * 0.225 - $inset)))

    # The three bars, in the 100-unit grid of AppIconGlyph, centered in a box 58 % of the tile.
    $glyph = $side * 0.58
    $scale = $glyph / 100
    $gx = $left + ($side - $glyph) / 2
    $gy = $top + ($side - $glyph) / 2
    $inkBrush = New-Object System.Drawing.SolidBrush($ink)
    foreach ($bar in @(@(12, 12, 21, 76), @(39.5, 12, 21, 52), @(67, 12, 21, 30))) {
        $path = New-RoundedRect ($gx + $bar[0] * $scale) ($gy + $bar[1] * $scale) ($bar[2] * $scale) ($bar[3] * $scale) (8 * $scale)
        $g.FillPath($inkBrush, $path)
    }
}

# A transparent canvas of $width x $height with the tile (height * $fill tall) centered on it, as PNG bytes.
function New-Png([int]$width, [int]$height, [double]$fill = 1.0) {
    $bmp = New-Object System.Drawing.Bitmap($width, $height, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.PixelOffsetMode = [System.Drawing.Drawing2D.PixelOffsetMode]::HighQuality
    $g.Clear([System.Drawing.Color]::Transparent)
    $side = [Math]::Min($width, $height) * $fill
    Draw-Tile $g (($width - $side) / 2) (($height - $side) / 2) $side
    $g.Dispose()
    $stream = New-Object System.IO.MemoryStream
    $bmp.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $bmp.Dispose()
    return , $stream.ToArray()
}

function Save-Png([string]$name, [int]$width, [int]$height, [double]$fill = 1.0) {
    [System.IO.File]::WriteAllBytes((Join-Path $assets $name), (New-Png $width $height $fill))
    Write-Host "wrote $name (${width}x${height})"
}

# The .ico: PNG images at the sizes Windows asks for.
$sizes = 16, 24, 32, 48, 64, 128, 256
$images = foreach ($s in $sizes) { , (New-Png $s $s) }
$ms = New-Object System.IO.MemoryStream
$w = New-Object System.IO.BinaryWriter($ms)
$w.Write([uint16]0); $w.Write([uint16]1); $w.Write([uint16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]
    $w.Write([byte]($s % 256)); $w.Write([byte]($s % 256)); $w.Write([byte]0); $w.Write([byte]0)
    $w.Write([uint16]1); $w.Write([uint16]32)
    $w.Write([uint32]$images[$i].Length); $w.Write([uint32]$offset)
    $offset += $images[$i].Length
}
foreach ($img in $images) { $w.Write($img) }
[System.IO.File]::WriteAllBytes((Join-Path $assets "AppIcon.ico"), $ms.ToArray())
Write-Host "wrote AppIcon.ico ($($sizes -join ', ') px)"

Save-Png "Square44x44Logo.scale-200.png" 88 88
Save-Png "Square44x44Logo.targetsize-24_altform-unplated.png" 24 24
Save-Png "Square44x44Logo.targetsize-48_altform-lightunplated.png" 48 48
Save-Png "Square150x150Logo.scale-200.png" 300 300
Save-Png "StoreLogo.png" 50 50
Save-Png "LockScreenLogo.scale-200.png" 48 48
Save-Png "Wide310x150Logo.scale-200.png" 620 300 0.8
Save-Png "SplashScreen.scale-200.png" 1240 600 0.5
