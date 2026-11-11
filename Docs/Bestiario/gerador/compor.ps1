param([string]$saida, [string]$titulo, [int]$colunas = 4, [int]$esc = 4, [int]$celW = 360, [int]$celH = 330)
# Monta uma folha de prévia: lê linhas "arquivo|nome|linha2|corDeFundo(r,g,b)" da entrada.
Add-Type -AssemblyName System.Drawing
$itens = @($input | Where-Object { $_ -and -not $_.StartsWith('#') })
$linhas = [math]::Ceiling($itens.Count / $colunas)
$W = $colunas * $celW + 20; $H = $linhas * $celH + 70
$bmp = New-Object System.Drawing.Bitmap $W, $H
$g = [System.Drawing.Graphics]::FromImage($bmp)
$g.Clear([System.Drawing.Color]::FromArgb(28, 24, 22))
$g.TextRenderingHint = 'AntiAliasGridFit'
$fT = New-Object System.Drawing.Font 'Segoe UI', 22, ([System.Drawing.FontStyle]::Bold)
$fN = New-Object System.Drawing.Font 'Segoe UI', 13, ([System.Drawing.FontStyle]::Bold)
$fS = New-Object System.Drawing.Font 'Segoe UI', 10.5
$ouro = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(240, 200, 110))
$cinza = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb(205, 198, 188))
$g.DrawString($titulo, $fT, $ouro, 14, 12)
for ($i = 0; $i -lt $itens.Count; $i++) {
    $p = $itens[$i].Split('|'); $cx = 10 + ($i % $colunas) * $celW; $cy = 60 + [math]::Floor($i / $colunas) * $celH
    $rgb = $p[3].Split(','); $fundo = New-Object System.Drawing.SolidBrush ([System.Drawing.Color]::FromArgb([int]$rgb[0], [int]$rgb[1], [int]$rgb[2]))
    $g.FillRectangle($fundo, $cx + 4, $cy + 4, $celW - 8, $celH - 8)
    $im = [System.Drawing.Image]::FromFile($p[0])
    $k = $esc; while (($im.Width * $k -gt $celW - 24) -or ($im.Height * $k -gt $celH - 90)) { $k-- }
    $g.InterpolationMode = 'NearestNeighbor'; $g.PixelOffsetMode = 'Half'
    $g.DrawImage($im, [int]($cx + ($celW - $im.Width * $k) / 2), [int]($cy + 14 + ($celH - 90 - $im.Height * $k) / 2), $im.Width * $k, $im.Height * $k)
    $im.Dispose()
    $g.DrawString($p[1], $fN, $ouro, $cx + 12, $cy + $celH - 74)
    $r = New-Object System.Drawing.RectangleF ($cx + 12), ($cy + $celH - 50), ($celW - 24), 46
    $g.DrawString($p[2], $fS, $cinza, $r)
}
$bmp.Save($saida, [System.Drawing.Imaging.ImageFormat]::Png); "ok $W x $H"
