# Genera el logo de GlucoPC: app.ico (16-256 px) y logo.png (1024 px)
# Diseño: cuadrado redondeado con degradado índigo -> cian, gota blanca con sombra suave
# y una línea de tendencia que "corta" la gota (mismo degradado que el fondo).
param([string]$outDir = (Join-Path $PSScriptRoot '..'))
Add-Type -AssemblyName System.Drawing

function Rnd([float]$x, [float]$y, [float]$w, [float]$h, [float]$r) {
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $d = $r * 2
    $p.AddArc($x, $y, $d, $d, 180, 90); $p.AddArc($x + $w - $d, $y, $d, $d, 270, 90)
    $p.AddArc($x + $w - $d, $y + $h - $d, $d, $d, 0, 90); $p.AddArc($x, $y + $h - $d, $d, $d, 90, 90)
    $p.CloseFigure(); return $p
}

function Drop([float]$cx, [float]$top, [float]$r) {
    # tear drop: tip at (cx, top), round body of radius r centred at (cx, top + 2.35 r)
    $p = New-Object Drawing.Drawing2D.GraphicsPath
    $cy = $top + 2.35 * $r
    $p.AddBezier($cx, $top, ($cx - 0.25 * $r), ($top + 0.75 * $r), ($cx - $r), ($cy - 0.85 * $r), ($cx - $r), $cy)
    $p.AddArc(($cx - $r), ($cy - $r), (2 * $r), (2 * $r), 180, -180)
    $p.AddBezier(($cx + $r), $cy, ($cx + $r), ($cy - 0.85 * $r), ($cx + 0.25 * $r), ($top + 0.75 * $r), $cx, $top)
    $p.CloseFigure(); return $p
}

function Render([int]$S, [bool]$detail) {
    $bmp = New-Object Drawing.Bitmap $S, $S, ([Drawing.Imaging.PixelFormat]::Format32bppArgb)
    $g = [Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = 'AntiAlias'; $g.PixelOffsetMode = 'HighQuality'; $g.Clear([Drawing.Color]::Transparent)
    $k = $S / 1024.0
    $rect = [Drawing.RectangleF]::new(0, 0, $S, $S)
    $c1 = [Drawing.Color]::FromArgb(255, 99, 91, 255)    # indigo
    $c2 = [Drawing.Color]::FromArgb(255, 6, 182, 212)    # cyan
    $grad = New-Object Drawing.Drawing2D.LinearGradientBrush $rect, $c1, $c2, 45.0

    $m = 40 * $k
    $bg = Rnd $m $m ($S - 2 * $m) ($S - 2 * $m) (220 * $k)
    $g.FillPath($grad, $bg)
    # soft highlight top-left
    $g.SetClip($bg)
    $hl = New-Object Drawing.Drawing2D.GraphicsPath
    $hl.AddEllipse((-200 * $k), (-260 * $k), (900 * $k), (760 * $k))
    $hb = New-Object Drawing.Drawing2D.PathGradientBrush $hl
    $hb.CenterColor = [Drawing.Color]::FromArgb(70, 255, 255, 255); $hb.SurroundColors = @([Drawing.Color]::FromArgb(0, 255, 255, 255))
    $g.FillPath($hb, $hl)
    $g.ResetClip()

    $r = 205 * $k
    $top = 178 * $k
    $q = 205.0 / 245.0
    # shadow (clipped to the background)
    $g.SetClip($bg)
    for ($i = 6; $i -ge 1; $i--) {
        $sh = Drop (512 * $k) ($top + (14 + $i * 4) * $k) ($r + $i * 3 * $k)
        $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::FromArgb(10, 10, 10, 60))), $sh)
    }
    $g.ResetClip()
    $drop = Drop (512 * $k) $top $r
    $g.FillPath((New-Object Drawing.SolidBrush ([Drawing.Color]::White)), $drop)

    if ($detail) {
        # trend / pulse line cut into the drop
        $pen = New-Object Drawing.Pen $grad, ([Math]::Max(1.6, 42 * $k))
        $pen.StartCap = 'Round'; $pen.EndCap = 'Round'; $pen.LineJoin = 'Round'
        $y = $top + 2.35 * $r + 10 * $k
        $pts = @(
            [Drawing.PointF]::new((512 - 167 * $q) * $k, $y),
            [Drawing.PointF]::new((512 - 87 * $q) * $k, $y),
            [Drawing.PointF]::new((512 - 44 * $q) * $k, ($y - 120 * $q * $k)),
            [Drawing.PointF]::new((512 + 28 * $q) * $k, ($y + 120 * $q * $k)),
            [Drawing.PointF]::new((512 + 78 * $q) * $k, ($y - 40 * $q * $k)),
            [Drawing.PointF]::new((512 + 167 * $q) * $k, ($y - 40 * $q * $k)))
        $g.DrawLines($pen, $pts)
    } else {
        # tiny sizes: a simple dot so the drop still reads as "glucose"
        $d = 120 * $k
        $g.FillEllipse($grad, (512 * $k - $d / 2), ($top + 2.35 * $r - $d / 2 + 20 * $k), $d, $d)
    }
    $g.Dispose()
    return $bmp
}

$big = Render 1024 $true
$big.Save((Join-Path $outDir 'logo.png'), [Drawing.Imaging.ImageFormat]::Png)

$sizes = 16, 20, 24, 32, 40, 48, 64, 128, 256
$pngs = foreach ($s in $sizes) {
    $b = Render $s ($s -ge 32)
    $ms = New-Object IO.MemoryStream; $b.Save($ms, [Drawing.Imaging.ImageFormat]::Png); ,($ms.ToArray())
}
$fs = New-Object IO.MemoryStream; $w = New-Object IO.BinaryWriter $fs
$w.Write([UInt16]0); $w.Write([UInt16]1); $w.Write([UInt16]$sizes.Count)
$offset = 6 + 16 * $sizes.Count
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $s = $sizes[$i]; $len = $pngs[$i].Length
    $w.Write([byte]($(if ($s -ge 256) {0} else {$s}))); $w.Write([byte]($(if ($s -ge 256) {0} else {$s})))
    $w.Write([byte]0); $w.Write([byte]0); $w.Write([UInt16]1); $w.Write([UInt16]32)
    $w.Write([UInt32]$len); $w.Write([UInt32]$offset); $offset += $len
}
foreach ($p in $pngs) { $w.Write($p) }
$w.Flush(); [IO.File]::WriteAllBytes((Join-Path $outDir 'app.ico'), $fs.ToArray())
Write-Host "Logo creado: app.ico y logo.png"
