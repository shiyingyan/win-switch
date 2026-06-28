Add-Type -AssemblyName System.Drawing
$out = "D:\code\tools\win-switch\src\WinSwitch\Assets\app.ico"
$size = 256
$bmp = New-Object System.Drawing.Bitmap($size, $size)
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
$g.Clear([System.Drawing.Color]::Transparent)

# rounded square background (macOS-switcher-like dark capsule)
$bg = New-Object System.Drawing.Drawing2D.LinearGradientBrush(
    (New-Object System.Drawing.Point(0,0)), (New-Object System.Drawing.Point(0,$size)),
    [System.Drawing.Color]::FromArgb(255,55,60,72), [System.Drawing.Color]::FromArgb(255,33,37,46))
$path = New-Object System.Drawing.Drawing2D.GraphicsPath
$r = 64
$path.AddArc(8,8,$r,$r,180,90)
$path.AddArc($size-8-$r,8,$r,$r,270,90)
$path.AddArc($size-8-$r,$size-8-$r,$r,$r,0,90)
$path.AddArc(8,$size-8-$r,$r,$r,90,90)
$path.CloseFigure()
$g.FillPath($bg, $path)

# two white arrows (left/right) representing switching
$white = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::White)
$g.TranslateTransform($size/2, $size/2)
$arrow = New-Object System.Drawing.Drawing2D.GraphicsPath
$arrow.AddPolygon(@(
    (New-Object System.Drawing.PointF(-70,-26)),(New-Object System.Drawing.PointF(-2,-26)),
    (New-Object System.Drawing.PointF(-2,-52)),(New-Object System.Drawing.PointF(40,0)),
    (New-Object System.Drawing.PointF(-2,52)),(New-Object System.Drawing.PointF(-2,26)),
    (New-Object System.Drawing.PointF(-70,26))))
$g.FillPath($white, $arrow)
$g.RotateTransform(180)
$g.FillPath($white, $arrow)
$g.ResetTransform()

$icon = [System.Drawing.Icon]::FromHandle($bmp.GetHicon())
$fs = [System.IO.File]::OpenWrite($out)
$icon.Save($fs)
$fs.Close()
$g.Dispose(); $bmp.Dispose()
Write-Host "Icon saved: $out"
