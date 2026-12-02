param([Parameter(Mandatory)][string]$Destination)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
$source = (Resolve-Path (Join-Path $PSScriptRoot '../Themes')).Path
$target = $ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($Destination)
if (Test-Path -LiteralPath $target) { throw "Output already exists: $target" }
Copy-Item -LiteralPath $source -Destination $target -Recurse
foreach ($file in Get-ChildItem -LiteralPath $target -Recurse -Filter '*.png' -File) {
    if ($file.Directory.Parent.FullName -ne $target -or $file.Directory.Name -eq 'ORBIT BLOOM') { continue }
    if (!(Test-Path -LiteralPath ([IO.Path]::ChangeExtension($file.FullName, '.ico')))) { continue }
    if ($file.Name -eq 'Monitor.png') { continue }
    $image = [Drawing.Image]::FromFile($file.FullName)
    try {
        if ($image.Width -le 128 -and $image.Height -le 128) { continue }
        $scale = 128.0 / [Math]::Max($image.Width, $image.Height)
        $bitmap = [Drawing.Bitmap]::new([int]($image.Width*$scale), [int]($image.Height*$scale))
        try {
            $graphics = [Drawing.Graphics]::FromImage($bitmap)
            try {
                $graphics.InterpolationMode = 'HighQualityBicubic'
                $graphics.DrawImage($image, 0, 0, $bitmap.Width, $bitmap.Height)
            } finally { $graphics.Dispose() }
            $temp = $file.FullName + '.tmp'
            $bitmap.Save($temp, [Drawing.Imaging.ImageFormat]::Png)
        } finally { $bitmap.Dispose() }
    } finally { $image.Dispose() }
    if ((Get-Item -LiteralPath $temp).Length -lt $file.Length) {
        [IO.File]::Replace($temp, $file.FullName, [NullString]::Value)
    } else { Remove-Item -LiteralPath $temp }
}
