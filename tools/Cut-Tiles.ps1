<#
.SYNOPSIS
    Cuts a picture lying over a longitude/latitude box into web map tiles, {z}/{x}/{y}.<format> - a
    small stand-in for gdal2tiles, so the help's sample tile folder can be made again.

.DESCRIPTION
    Rows are numbered from the bottom (TMS) by default, as gdal2tiles numbers them; -Xyz counts from
    the top. Each tile is cut from the picture in Web Mercator, as a map would draw it; tiles the
    picture does not reach are not written. JPG tiles get a white background.

    Used for help\VL.Mapsui\plan tiles (HowTo Show tiles from a folder), from plan.png, 2026-12-06:
        .\tools\Cut-Tiles.ps1 -Picture help\VL.Mapsui\plan.png -West 135.752 -South 34.982 `
            -East 135.764 -North 34.99 -MinZoom 14 -MaxZoom 16 -Out "help\VL.Mapsui\plan tiles"
    The sample is JPG on purpose: Test-VLPackage fails any {z}\{x}\{y}.png under help\, because that
    is what a tile CACHE writing into the repository looks like (NOTES 2026-08-14).
#>
param(
    [Parameter(Mandatory)][string]$Picture,
    [Parameter(Mandatory)][double]$West, [Parameter(Mandatory)][double]$South,
    [Parameter(Mandatory)][double]$East, [Parameter(Mandatory)][double]$North,
    [int]$MinZoom = 14, [int]$MaxZoom = 16,
    [Parameter(Mandatory)][string]$Out,
    [ValidateSet('jpg', 'png')][string]$Format = 'jpg',
    [switch]$Xyz
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
# .NET resolves a relative path against the process folder, not PowerShell's location
if (-not [IO.Path]::IsPathRooted($Out)) { $Out = Join-Path (Get-Location).Path $Out }

$R = 6378137.0
function MercX([double]$lon) { $R * $lon * [math]::PI / 180 }
function MercY([double]$lat) { $R * [math]::Log([math]::Tan([math]::PI / 4 + $lat * [math]::PI / 360)) }
$half = [math]::PI * $R

$img = [Drawing.Image]::FromFile((Resolve-Path $Picture).Path)
try {
    $x0 = MercX $West; $x1 = MercX $East; $y0 = MercY $South; $y1 = MercY $North
    $written = 0
    for ($z = $MinZoom; $z -le $MaxZoom; $z++) {
        $n = [math]::Pow(2, $z); $size = 2 * $half / $n
        $c0 = [math]::Floor(($x0 + $half) / $size); $c1 = [math]::Floor(($x1 + $half) / $size)
        $r0 = [math]::Floor(($half - $y1) / $size); $r1 = [math]::Floor(($half - $y0) / $size)   # rows from the top
        for ($c = $c0; $c -le $c1; $c++) {
            for ($r = $r0; $r -le $r1; $r++) {
                # the tile in metres, then where the picture falls in its 256 px
                $tx = -$half + $c * $size; $ty = $half - $r * $size
                $px = 256 / $size
                $left = ($x0 - $tx) * $px; $top = ($ty - $y1) * $px
                $w = ($x1 - $x0) * $px; $h = ($y1 - $y0) * $px
                $bmp = New-Object Drawing.Bitmap 256, 256
                $g = [Drawing.Graphics]::FromImage($bmp)
                $g.InterpolationMode = 'HighQualityBicubic'
                $g.Clear($(if ($Format -eq 'jpg') { [Drawing.Color]::White } else { [Drawing.Color]::Transparent }))
                $g.DrawImage($img, [Drawing.RectangleF]::new([single]$left, [single]$top, [single]$w, [single]$h))
                $g.Dispose()
                $row = if ($Xyz) { $r } else { $n - 1 - $r }
                $dir = Join-Path $Out (Join-Path $z $c)
                New-Item -ItemType Directory -Force $dir | Out-Null
                $file = Join-Path $dir "$row.$Format"
                if ($Format -eq 'jpg') { $bmp.Save($file, [Drawing.Imaging.ImageFormat]::Jpeg) } else { $bmp.Save($file, [Drawing.Imaging.ImageFormat]::Png) }
                $bmp.Dispose(); $written++
            }
        }
    }
    "wrote $written tiles, zooms $MinZoom to $MaxZoom, rows $(if ($Xyz) { 'from the top (XYZ)' } else { 'from the bottom (TMS)' }), into $Out"
}
finally { $img.Dispose() }
