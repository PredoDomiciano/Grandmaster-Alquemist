$m = $PSScriptRoot
$a = (Resolve-Path (Join-Path $m "../../../Assets/Sprites/Inimigos")).Path
$prints = (Resolve-Path (Join-Path $m "../previas")).Path
$cav = '60,52,45'; $jad = '38,62,52'; $obs = '40,32,44'; $pan = '40,50,32'; $ceu = '24,28,52'
$n = (Resolve-Path (Join-Path $m "../sprites")).Path

$mobs = @(
 "$a\Javali\andar_0.png|Javali  (já existe)|Andares 1–9 · sozinho · investida em linha reta|$cav"
 "$a\Morcego\voar_0.png|Morcego de Jade  (já existe)|Andares 1–9 · bando · voa em volta e dá rasante|$cav"
 "$a\Slime\pousar_0.png|Slime de Sangue  (já existe)|Andares 11–19 · sozinho · salta e se divide em 2|$cav"
 "$a\Lobo\andar_0.png|Lobo da Névoa  (já existe)|Andares 11–19 · matilha · uiva, rodeia e dá bote|$cav"
 "$n\21_golem_jade.png|Golem de Jade|Andares 21–29 · sozinho · lento e duro; soco que racha o chão em linha|$jad"
 "$n\22_lesma_cristal.png|Lesma de Cristal|Andares 21–29 · bando · rastro que deixa lento; atira lascas de cristal|$jad"
 "$n\31_louva_deus_jade.png|Louva-a-deus de Jade|Andares 31–39 · sozinho · fica parado camuflado e dá bote com as foices|$jad"
 "$n\32_vespa_esmeralda.png|Vespa Esmeralda|Andares 31–39 · enxame · zigue-zague e ferroada com veneno leve|$jad"
 "$n\41_salamandra_lava.png|Salamandra de Lava|Andares 41–49 · sozinho · cospe bola de fogo; chão fica em brasa|$obs"
 "$n\42_rato_brasa.png|Rato de Brasa|Andares 41–49 · bando · muito rápido; solta faíscas ao morrer|$obs"
 "$n\51_caranguejo_obsidiana.png|Caranguejo de Obsidiana|Andares 51–59 · sozinho · anda de lado; a carapaça bloqueia golpes de frente|$obs"
 "$n\52_espirito_chama.png|Espírito de Chama|Andares 51–59 · bando · flutua atrás da jogadora e queima ao tocar|$obs"
 "$n\61_sapo_venenoso.png|Sapo Venenoso|Andares 61–69 · sozinho · língua de longe e cusparada que vira poça tóxica|$pan"
 "$n\62_aranha_pantano.png|Aranha do Pântano|Andares 61–69 · bando · atira teia que prende por um instante|$pan"
 "$n\71_afogado.png|Afogado do Pântano|Andares 71–79 · sozinho · surge da lama perto da jogadora e agarra; volta a afundar|$pan"
 "$n\72_fogo_fatuo.png|Fogo-fátuo|Andares 71–79 · bando · some e reaparece; o toque drena Qi|$pan"
 "$n\81_raposa_ilusoria.png|Raposa Ilusória|Andares 81–89 · sozinho · cria cópias falsas de si; só a de olho brilhante apanha|$ceu"
 "$n\82_pardal_trovao.png|Pardal do Trovão|Andares 81–89 · bando · mergulha soltando um raio|$ceu"
 "$n\91_grou_celeste.png|Grou Celeste|Andares 91–99 · sozinho · plana sobre a sala e solta penas-lâmina; foge voando ao apanhar|$ceu"
 "$n\92_jiangshi.png|Jiangshi (cadáver saltitante)|Andares 91–99 · bando · pula em linha reta; o talismã cai e ele para|$ceu"
)
$chefes = @(
 "$a\Pangolim\andar_0.png|Andar 10 · Pangolim Couraça-de-Bronze|(já existe) rola como bola e quica nas paredes|$cav"
 "$n\30_tigre_branco.png|Andar 30 · Tigre Branco|Rugido que atordoa, salto com garras e investida de vento|$jad"
 "$n\50_taotie.png|Andar 50 · Taotie, a Fera Devoradora|Inspira forte e puxa a jogadora para a bocarra; engole rochas e cospe lava|$obs"
 "$n\70_centopeia.png|Andar 70 · Centopeia Gigante|Corre pela arena em curvas, cava e sai do chão, deixa trilha de veneno|$pan"
 "$n\90_qilin_trovao.png|Andar 90 · Qilin do Trovão|Galopa sobre nuvens soltando raios em linha; o chifre chama raios marcados; tempestade na fúria|$ceu"
)
$guardioes = @(
 "$a\Escorpiao\andar_0.png|Andar 20 · Escorpião Rei de Jade|(já existe) se enterra, espinhos no chão e ferrão|$cav"
 "$n\40_tartaruga_negra.png|Andar 40 · Tartaruga Negra da Montanha|Casco de jade (só apanha nas costas); a serpente da cauda ataca sozinha|$jad"
 "$n\60_passaro_vermelhao.png|Andar 60 · Pássaro Vermelhão|Voa sobre a arena, chuva de penas de fogo; renasce uma vez das cinzas|$obs"
 "$n\80_serpente_nove_cabecas.png|Andar 80 · Serpente de Nove Cabeças|Botes, sopro tóxico em cone e chuva de veneno; na fúria, nove botes em leque|$pan"
 "$n\100_dragao_azul.png|Andar 100 · Dragão Azul Celeste|Guardião final da mina: voa entre as nuvens, sopro de trovão, pérola que cura|$ceu"
)
$mobs | & "$m\compor.ps1" -saida "$prints\bestiario_mobs.png" -titulo "Bestiário da mina · mobs comuns (2 por faixa de 10 andares)" -colunas 4 -celW 380 -celH 300
$chefes | & "$m\compor.ps1" -saida "$prints\bestiario_chefes.png" -titulo "Chefes dos andares 10, 30, 50, 70 e 90" -colunas 5 -celW 400 -celH 380
$guardioes | & "$m\compor.ps1" -saida "$prints\bestiario_guardioes.png" -titulo "Guardiões dos reinos · andares 20, 40, 60, 80 e 100" -colunas 5 -celW 400 -celH 380
