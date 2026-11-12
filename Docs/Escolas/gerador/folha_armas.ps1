param([string]$saida)
# Amplia a grade armas.png (3 armas × 7 fases) e escreve os nomes das linhas e colunas.
Add-Type -AssemblyName System.Drawing
$im = [System.Drawing.Image]::FromFile((Join-Path $PSScriptRoot '..\previas\quadros\armas.png'))
$k = 4; $cw = 62; $ch = 64; $esq = 150; $topo = 150
$W = $esq + $im.Width * $k + 30; $H = $topo + $im.Height * $k + 90
$bmp = New-Object System.Drawing.Bitmap $W, $H
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::FromArgb(28, 24, 22)); $g.TextRenderingHint = 'AntiAliasGridFit'
$fT = New-Object System.Drawing.Font 'Segoe UI', 24, ([System.Drawing.FontStyle]::Bold)
$fN = New-Object System.Drawing.Font 'Segoe UI', 15, ([System.Drawing.FontStyle]::Bold)
$fS = New-Object System.Drawing.Font 'Segoe UI', 12
$ouro = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(240, 200, 110))
$cinza = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(215, 208, 198))
$g.DrawString('Cor da arma no Houtian (reinos 1 a 5)', $fT, $ouro, 18, 14)
$g.DrawString('Cada reino interno tem o seu tom; o último reino do grande reino (Abertura de Meridianos) tem o azul mais forte. Xiantian e Divino virão depois, com a mesma regra.', $fS, $cinza, 20, 58)
$g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
$g.DrawImage($im, $esq, $topo, $im.Width * $k, $im.Height * $k)
$fases = 'Reino 1', 'Reino 2', 'Reino 3', 'Reino 4', 'Reino 5'
$nomes = 'Condensação de Qi', 'Condensação de Sangue', 'Transformação de Tendões', 'Forjamento de Ossos', 'Abertura de Meridianos'
for ($c = 0; $c -lt 5; $c++) { $x = $esq + $c * $cw * $k; $g.DrawString($fases[$c], $fN, $ouro, $x + 4, $topo - 58); $g.DrawString($nomes[$c], $fS, $cinza, $x + 4, $topo - 30) }
$armas = 'Espada', 'Punhos', 'Cajado'
for ($l = 0; $l -lt 3; $l++) { $g.DrawString($armas[$l], $fN, $ouro, 20, $topo + $l * $ch * $k + 110) }
$g.DrawString('A cor e o brilho valem para a arma (lâmina, punhos, joia do cajado) e para os efeitos das técnicas.', $fS, $cinza, 20, $H - 50)
$im.Dispose(); $bmp.Save($saida, [System.Drawing.Imaging.ImageFormat]::Png); "ok $W x $H"
