param([string]$prints = (Join-Path $PSScriptRoot '..\previas'))
# Monta as folhas de prévia dos ataques a partir de ataques.txt (gerado por ataques.js).
$aqui = $PSScriptRoot; $pas = (Resolve-Path (Join-Path $aqui '..\ataques')).Path
$prints = (Resolve-Path $prints).Path
$fundo = @{ jade = '38,62,52'; obs = '40,32,44'; pan = '40,50,32'; ceu = '24,28,52' }
$nomeBioma = @{ jade = 'Veios de Jade (21-40)'; obs = 'Obsidiana (41-60)'; pan = 'Pantano Toxico (61-80)'; ceu = 'Ceu Estrelado (81-100)' }
$linhas = Get-Content (Join-Path $aqui 'ataques.txt') -Encoding UTF8
foreach ($b in 'jade', 'obs', 'pan', 'ceu') {
    $mobs = @(); $chefes = @()
    foreach ($l in $linhas) {
        $p = $l.Split('|'); if ($p[3] -ne $b) { continue }
        $id = [IO.Path]::GetFileNameWithoutExtension($p[0]); $n = [int]($id -replace '[a-z]', '')
        $item = "$(Join-Path $pas $p[0])|$($p[1])|$($p[2])|$($fundo[$b])"
        if ($n % 10 -eq 0) { $chefes += $item } else { $mobs += $item }
    }
    $mobs | & (Join-Path $aqui 'compor.ps1') (Join-Path $prints "ataques_mobs_$b.png") "Ataques dos bichos - $($nomeBioma[$b])   (aviso -> golpe -> depois)" 2 3 1100 330
    $chefes | & (Join-Path $aqui 'compor.ps1') (Join-Path $prints "ataques_chefes_$b.png") "Chefe e guardiao - $($nomeBioma[$b])   (4 ataques: perto, 2 especiais, furia abaixo de 50%)" 2 2 1150 360
}
