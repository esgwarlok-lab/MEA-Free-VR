# Generates assets\meavr.ico (PNG-compressed frames) and assets\meavr-256.png.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

$root = Split-Path -Parent $PSScriptRoot
$assets = Join-Path $root 'assets'
New-Item -ItemType Directory -Force -Path $assets | Out-Null

function New-RoundedPath {
    param([single]$X, [single]$Y, [single]$W, [single]$H, [single]$R)
    $path = [System.Drawing.Drawing2D.GraphicsPath]::new()
    $d = $R * 2
    $path.AddArc($X, $Y, [single]$d, [single]$d, 180, 90)
    $path.AddArc(($X + $W - $d), $Y, [single]$d, [single]$d, 270, 90)
    $path.AddArc(($X + $W - $d), ($Y + $H - $d), [single]$d, [single]$d, 0, 90)
    $path.AddArc($X, ($Y + $H - $d), [single]$d, [single]$d, 90, 90)
    $path.CloseFigure()
    return $path
}

function New-IconBitmap {
    param([int]$Size)

    $bmp = [System.Drawing.Bitmap]::new($Size, $Size, [System.Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.TextRenderingHint = [System.Drawing.Text.TextRenderingHint]::AntiAliasGridFit
    $g.Clear([System.Drawing.Color]::Transparent)

    $inset = [single]([Math]::Max(0.0, $Size * 0.035))
    $radius = [single]($Size * 0.21)
    $bgPath = New-RoundedPath $inset $inset ([single]($Size - 2 * $inset)) ([single]($Size - 2 * $inset)) $radius
    $gradient = [System.Drawing.Drawing2D.LinearGradientBrush]::new(
        [System.Drawing.Rectangle]::new(0, 0, $Size, $Size),
        [System.Drawing.Color]::FromArgb(255, 10, 20, 39),
        [System.Drawing.Color]::FromArgb(255, 25, 54, 96),
        90.0)
    $g.FillPath($gradient, $bgPath)
    $gradient.Dispose()

    $ringPen = [System.Drawing.Pen]::new([System.Drawing.Color]::FromArgb(95, 70, 217, 232), [single]([Math]::Max(1.0, $Size * 0.022)))
    $innerInset = [single]($Size * 0.095)
    $ringPath = New-RoundedPath $innerInset $innerInset ([single]($Size - 2 * $innerInset)) ([single]($Size - 2 * $innerInset)) ([single]($Size * 0.17))
    $g.DrawPath($ringPen, $ringPath)
    $ringPen.Dispose()
    $ringPath.Dispose()
    $bgPath.Dispose()

    $fontSize = [single]($Size * 0.43)
    $font = [System.Drawing.Font]::new('Segoe UI', $fontSize, [System.Drawing.FontStyle]::Bold, [System.Drawing.GraphicsUnit]::Pixel)
    $format = [System.Drawing.StringFormat]::new()
    $format.Alignment = [System.Drawing.StringAlignment]::Center
    $format.LineAlignment = [System.Drawing.StringAlignment]::Center
    $format.FormatFlags = [System.Drawing.StringFormatFlags]::NoWrap
    $textRect = [System.Drawing.RectangleF]::new(0, [single]($Size * -0.055), $Size, $Size)
    $g.DrawString('VR', $font, [System.Drawing.Brushes]::White, $textRect, $format)
    $format.Dispose()
    $font.Dispose()

    $barWidth = [single]($Size * 0.42)
    $barHeight = [single]([Math]::Max(1.5, $Size * 0.062))
    $barX = [single](($Size - $barWidth) / 2.0)
    $barY = [single]($Size * 0.715)
    $barBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 255, 122, 67))
    $g.FillRectangle($barBrush, $barX, $barY, $barWidth, $barHeight)
    $barBrush.Dispose()

    if ($Size -ge 48) {
        $dotSize = [single]($Size * 0.062)
        $dotBrush = [System.Drawing.SolidBrush]::new([System.Drawing.Color]::FromArgb(255, 70, 217, 232))
        $g.FillEllipse($dotBrush, [single]($Size * 0.715), [single](($Size * 0.715) - ($dotSize - $barHeight) / 2.0), $dotSize, $dotSize)
        $dotBrush.Dispose()
    }

    $g.Dispose()
    return $bmp
}

$sizes = @(256, 64, 48, 32, 16)
$frames = @()
foreach ($size in $sizes) {
    $bmp = New-IconBitmap $size
    $stream = [System.IO.MemoryStream]::new()
    $bmp.Save($stream, [System.Drawing.Imaging.ImageFormat]::Png)
    $bytes = $stream.ToArray()
    $stream.Dispose()
    if ($size -eq 256) {
        [System.IO.File]::WriteAllBytes((Join-Path $assets 'meavr-256.png'), $bytes)
    }
    $frames += [pscustomobject]@{ Size = $size; Bytes = $bytes }
    $bmp.Dispose()
}

$icoPath = Join-Path $assets 'meavr.ico'
$file = [System.IO.File]::Create($icoPath)
$writer = [System.IO.BinaryWriter]::new($file)
$writer.Write([uint16]0)                 # reserved
$writer.Write([uint16]1)                 # icon
$writer.Write([uint16]$frames.Count)
$offset = 6 + (16 * $frames.Count)
foreach ($frame in $frames) {
    $dimension = if ($frame.Size -ge 256) { 0 } else { $frame.Size }
    $writer.Write([byte]$dimension)
    $writer.Write([byte]$dimension)
    $writer.Write([byte]0)               # palette colors
    $writer.Write([byte]0)               # reserved
    $writer.Write([uint16]1)             # planes
    $writer.Write([uint16]32)            # bit depth
    $writer.Write([uint32]$frame.Bytes.Length)
    $writer.Write([uint32]$offset)
    $offset += $frame.Bytes.Length
}
foreach ($frame in $frames) {
    $writer.Write($frame.Bytes)
}
$writer.Flush()
$writer.Dispose()
$file.Dispose()

Write-Host "Icon written: $icoPath"
Write-Host "Preview image: $(Join-Path $assets 'meavr-256.png')"
