param([string]$escola, [string]$saida, [string]$titulo, [int]$largura = 1440)
# Monta a folha de uma escola: uma técnica por linha (3 quadros lado a lado), com nome e explicação embaixo.
# Lê Docs/Escolas/previas/quadros/lista.json (gerado por escolas.js).
Add-Type -AssemblyName System.Drawing
$lista = Get-Content -Raw -Encoding UTF8 (Join-Path $PSScriptRoot '..\previas\quadros\lista.json') | ConvertFrom-Json
$itens = @($lista | Where-Object { $_.escola -eq $escola })
$W = $largura + 40
$alturas = @(); foreach ($it in $itens) { $im = [System.Drawing.Image]::FromFile($it.arq); $k = [math]::Floor(($largura - 20) / $im.Width); $alturas += $im.Height * $k + 96; $im.Dispose() }
$H = 76 + ($alturas | Measure-Object -Sum).Sum + 10
$bmp = New-Object System.Drawing.Bitmap $W, $H
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::FromArgb(28, 24, 22))
$g.TextRenderingHint = 'AntiAliasGridFit'
$fT = New-Object System.Drawing.Font 'Segoe UI', 24, ([System.Drawing.FontStyle]::Bold)
$fN = New-Object System.Drawing.Font 'Segoe UI', 15, ([System.Drawing.FontStyle]::Bold)
$fS = New-Object System.Drawing.Font 'Segoe UI', 12
$fQ = New-Object System.Drawing.Font 'Segoe UI', 11, ([System.Drawing.FontStyle]::Bold)
$ouro = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(240, 200, 110))
$cinza = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(215, 208, 198))
$fundo = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(44, 38, 34))
$g.DrawString($titulo, $fT, $ouro, 18, 14)
$y = 70
for ($i = 0; $i -lt $itens.Count; $i++) {
    $it = $itens[$i]; $hc = $alturas[$i]
    $g.FillRectangle($fundo, 14, $y, $W - 28, $hc - 8)
    $im = [System.Drawing.Image]::FromFile($it.arq); $k = [math]::Floor(($largura - 20) / $im.Width)
    $g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
    $x0 = [int](($W - $im.Width * $k) / 2)
    $g.DrawImage($im, $x0, $y + 8, $im.Width * $k, $im.Height * $k)
    # números dos quadros
    $wq = ($im.Width - 8) / 3
    for ($q = 0; $q -lt 3; $q++) { $g.DrawString("$($q + 1)", $fQ, $ouro, $x0 + ($q * ($wq + 4)) * $k + 6, $y + 12) }
    $im.Dispose()
    $g.DrawString($it.titulo, $fN, $ouro, 26, $y + $hc - 88)
    $r = New-Object System.Drawing.RectangleF 26, ($y + $hc - 60), ($W - 60), 52
    $g.DrawString($it.desc, $fS, $cinza, $r)
    $y += $hc
}
$bmp.Save($saida, [System.Drawing.Imaging.ImageFormat]::Png); "ok $W x $H"
