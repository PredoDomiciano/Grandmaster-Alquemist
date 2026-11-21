# Grandmaster Alchemist — guia para o Claude

Jogo 2D top-down de fazenda + cultivo (xianxia) em Unity 6 (6000.5.0f1), TG da Fatec
de **Diogo** (Diogo Teodoro) e **Pedro** (Pedro Domiciano). Orientadora: Profa. Luciene
Cavalcanti (no artigo, só ela; não citar coorientadora). Repositório GitHub
`PredoDomiciano/Grandmaster-Alquemist-2026-06-22_11-25-56`, branch de trabalho `attgame`
(merge na `main` por PR).

## Como trabalhar com o Diogo

- **Responder sempre em português (pt-BR)**, inclusive as mensagens de andamento.
- **Nunca fazer commit/push** sem ele pedir naquela mensagem. Editar arquivos à vontade.
- Pode editar scripts, prefabs e cenas direto (sem pedir antes). Antes de mexer em
  prefab/cena, pedir para ele **sair do Play** (o Unity sobrescreve ao sair).
- Ele não é especialista em Unity/C#: explicar a causa em termos simples, dizer o que
  mudou e **como testar** (o que clicar, o que olhar). Passos pequenos.
- Pode desenhar arte que falte em pixel art por código (scripts de Editor `Arte*.cs`,
  PPU 16, Point, sem compressão, pivô na base) sem pedir. **Regra do Pedro para arte:**
  vista 3/4 (faces laterais, volume, luz de cima/esquerda, sombra de contato, contorno
  na cor escura do próprio objeto). Estilo chinês/xianxia. Para ícones, ele prefere
  aprovar um por um (mandar prévia antes de aplicar).
- A fonte do jogo (Teachers) **não tem caracteres chineses** — nada de 汉字 em texto de UI.
- Comentários de código em português, no tom dos existentes.
- O menu "Ferramentas" do Unity tem vários submenus (Casas Chinesas, Fazenda, Interiores,
  Itens, Masmorra, Pedreira, Vila); alguns itens regeram cenas inteiras — cuidado.

## Prazos do TG

- 03/11/2026 prévia com a professora · 09/11 entrega do documento · a partir de 17/11 bancas.
- O núcleo do TG é o **gerador procedural de masmorra** (comparação de técnicas e testes
  de 1000 gerações em `Assets/Scripts/Editor/TestesMasmorra.cs`, menus Ferramentas/Masmorra/1–5,
  CSVs em `TestesMasmorra/<data>/`). Mudanças de tamanho/largura dos andares alteram os números.

## Cenas

Ligações: fazenda (saída leste) ↔ vila (oeste); vila (leste) ↔ pedreira (oeste); vila (norte) ↔ Floresta. Menu Ferramentas/Vila/Refazer Mapas e Conexoes refaz tudo isso.

MainMenu, MainFarm (fazenda real), MainVillage (vila), Floresta (mata com bichos neutros e escola
de artes marciais, ao norte da vila), Mines (pedreira, portal para a
masmorra), Masmorra (andares gerados em tempo de execução). Fazenda/vila/pedreira/interiores
são montadas por geradores de Editor (`GeradorFazendaPrincipal`, `GeradorVilaPrincipal`,
`GeradorPedreira`, `GeradorInteriores`). Interiores ficam na mesma cena em coordenadas
distantes (ex.: casa da fazenda em (300,300)).

## Sistemas (onde está cada coisa)

**Build (.exe)** — menu Ferramentas/Build/Gerar .exe (Windows) = `Editor/GerarExecutavel.cs` (fora do Play; também por `Temp/gerar_exe.txt`; resultado em `Prints/build.txt`). Sai em `Desktop\Alchemist\Grandmaster Alchemist (Build)\Grandmaster Alchemist.exe`, com as cenas marcadas no Build Profiles (MainMenu primeiro). Primeiro build em 21/11: ok, 197 MB, 82 s. O .exe usa o mesmo `jogo.json` do Editor (mesmo companyName/productName). O build mexe sozinho em `UniversalRenderPipelineGlobalSettings.asset` (não precisa commitar).

**Save** — `Salvamento/EstadoMundo.cs`: estado em memória entre cenas (relógio, vitais,
solo/plantas da MainFarm, cultivo, dinheiro, conversas com NPCs) e `jogo.json`
(persistentDataPath) **só ao dormir** (`Interiores/CamaInterativa.cs`). Inventário salvo pelo
nome do asset via `RegistroItens` (Resources; menu Ferramentas/Itens/Atualizar Registro de
Itens — rodar após criar ItemData/CropData). Masmorra salva à parte em `masmorra.json`
(`Masmorra/PersistenciaMasmorra.cs`) o tempo todo. Menu Continuar/Novo Jogo: `MenuSalvamento.cs`.
Chegada entre cenas: `Ambiente/ChegadaEntreCenas.cs`. Morrer leva para a fazenda no dia seguinte às 6h (`PlayerHealth.AplicarNovoDia` passa o dia e chama `EstadoMundo.Capturar`; antes a cena nova lia o relógio antigo da memória e o dia não passava; corrigido em 19/11).

**Jogador** — `Player/`: hotbar com ferramentas (`ItemFerramenta`, assets em
Resources/Ferramentas, slots 1–5). Clique esquerdo usa o item na mão (`UsarItemDaMao`):
ferramenta → `ToolManager.UsarFerramenta`, espada → `PlayerCombat`, semente → plantar,
tomo/núcleo/cristal → consumir. **Não há mais atalhos de teclado para ferramentas.**
`PlayerActionArea`: ferramentas usam o bloco à frente dos pés (`ActionCenter`/`GetTargetCell`);
o golpe da espada usa `CalculateCombatCenter` (sai do corpo, raio ≥ 0,85).
`OrdemPelosPes` ordena a jogadora pelos pés; `MarcadorAlvo` mostra a célula alvo.
Ordem de desenho: uma só sorting layer; quase tudo do mundo na ordem 5, ordenado pelo Y do pivô (base).
`Ambiente/OrdenarPelaBase` aplica isso ao carregar a cena; objeto criado depois chama `OrdenarPelaBase.Ajustar(go)`.
Casas/loja/escola (colisor começa acima da base do desenho) ganham `OrdemPelaParede` (ordem decidida no meio da parede).
Arte dela: 16×32 px em células 20×36 (a mesma dos moradores), pivô no meio do corpo, pés 1 unidade abaixo. Hitbox só na base; ritmo da caminhada, respiração parada e quadros de dano/queda em `Editor/ArtePersonagem.cs` (menu Ferramentas/Itens/Ajustar Personagem).
**Personagem masculino** (modelo aprovado em 12/11, **só parado, sem animações e ainda não ligado ao jogo**): cabelo prateado com rabo de cavalo alto e fita vermelha, olhos verdes, manto vermelho com dourado; mesma célula 20×36 dela. Desenhado pixel a pixel em `Docs/Personagem/gerador/masculino.js` (`node` nele regera `Docs/Personagem/modelo/MCM Modelo.png`, `Assets/Sprites/MCMasc/MCM Modelo.png` — 4 sprites: frente, direita, costas, esquerda — e `Prints/previa_personagem_masculino.png`). **Andar e correr dele** (**aprovados em 14/11**; ainda sem clipes, prefab nem Animator): `Docs/Personagem/gerador/animacoes.js` desmonta o modelo em peças e gera 4 quadros por vista em células 32×40 (corpo no mesmo centro da 20×36) → `Docs/Personagem/animacoes/MCM walking|running Down|Right|Up|Left.png`, `Assets/Sprites/MCMasc/Walking` e `Running` (8 folhas, 4 sprites de 32×40 cada; o `.meta` só é criado na primeira vez, não apagar) e prévias `Prints/previa_masculino_andar_correr.png`/`.gif`. **Para mudar ou criar animações dele, ler antes `Docs/Personagem/README.md`** (como o gerador funciona, opções de `quadroFC`/`quadroLado`, o que já foi recusado e por quê); `Docs/Personagem/gerador/ampliar.js` amplia quadros para conferir pixel a pixel. **Demais animações dele** (14/11, **aguardando aprovação do Pedro**): `Docs/Personagem/gerador/animacoes_acoes.js` gera o mesmo conjunto dela (parado, dano, queda, segurando, machado, enxada, picareta, regador, ataque, poses de pesca em `Resources/Pesca/PosesMasc`) com as mesmas folhas/recortes/pivôs em `Assets/Sprites/MCMasc/<pasta>`; prévias `Prints/previa_masculino_*.png`.
**Escolha do personagem**: Novo Jogo abre `Interface/TelaCriarPersonagem.cs` (nome, fazenda, coisa favorita e aparência, no estilo da criação do Stardew; salva em `EstadoMundo` `nome`/`nomeFazenda`/`favorito`/`skin`). A skin (`Player/SkinJogador.cs`, assets em `Resources/Skins`, montados pelo menu **Ferramentas/Itens/Montar Skins do Personagem** = `Editor/ArteSkins.cs`; rodar de novo após regerar as folhas) é aplicada por `Player/AparenciaJogador.cs`, que no `LateUpdate` troca cada quadro dela pelo par dele — Animator, clipes e prefab continuam os dela. 3 skins (16/11): **masculino** (`Sprites/MCMasc`), **feminina** de cabelo prateado (`Sprites/MCFemPrata`, prefixo MCFP, geradas pelo `Docs/Personagem/gerador/feminina_acoes.js`, que grava as 40 folhas no formato da jogadora e as poses de pesca em `Resources/Pesca/PosesFemPrata`) e **clássica** (a jogadora de sempre, "Andarilha", sem trocas). Poses das escolas por skin em `SkinJogador.PastaPoses` (`Resources/Escolas/PosesMasc`, `PosesFemPrata` ou `Poses`; o `Docs/Escolas/gerador/poses_jogo.js` gera as três). Testes: `montar` confere as duas skins (131/131 quadros com par nas duas, 16/11); no Play, `vestir fem|masc|classica` troca a skin na hora e `folhas fem` desenha cada animação dela e da skin lado a lado. Gotcha: a `OrdemPelosPes` (ordem 1100) copia o quadro para o "Visual" **depois** da `AparenciaJogador` (1000); se inverter, a skin some. Teste: `Editor/TesteSkinsAoVivo.cs` (`Temp/teste_skins.txt` com montar / folhas / vigiar; resultado em `Prints/teste_skins.txt`, folhas `Prints/teste_skin_<pasta>.png`). Testado em 14/11: 131/131 quadros com par, 0 quadros dela na tela jogando com ele.
**Personagem feminina de cabelo prateado** (do Diogo, 14/11; **no jogo desde 16/11 como a skin feminina**, ver Escolha do personagem): `Docs/Personagem/gerador/feminina.js` (modelo parado frente/costas/lado, letras = pixels, paleta `NOVA`) e `feminina_animacoes.js` (parada, andar e correr deslocando partes do modelo). Rodar na raiz com `node Docs/Personagem/gerador/feminina.js` e `node Docs/Personagem/gerador/feminina_animacoes.js`; saem `Prints/previa_feminina.png` e `Prints/previa_feminina_animacoes.png`/`.gif`. Como mudar e criar outra personagem no mesmo molde: seção própria do `Docs/Personagem/README.md`. **Todas as animações dela** (14/11, só prévia, nada em Assets): `node Docs/Personagem/gerador/feminina_acoes.js` gera parada, andar, correr (refeita), segurando item, dano, queda, machado, enxada, picareta, regador e espada nas 4 vistas → `Docs/Personagem/feminina/FEM <animação> <Down|Right|Up|Left>.png` (células: 24×46, correr 48×46, queda 56×46, ferramentas 96×96; o cabelo reage em todas: `rabo`, `abre`, `balanco`); ferramentas, regador e espada guiados pela folha da jogadora e corrida com os desenhos do masculino, como o Pedro fez (14/11) e prévias `Prints/previa_feminina_movimento.gif` e `previa_feminina_ferramentas.gif`. Cada quadro é uma lista de números (ombro/cotovelo/mão, ferramenta com mão+direção); como mudar: `Docs/Personagem/README.md`, seção "Todas as animações dela".

**HUD** — `Interface/HudNova.cs` + `ArteHud.cs` reestilizam em tempo de execução o prefab
`HudsGameplay` (barras de vida/estamina/cultivo, hotbar, mochila 6×4, placa do relógio e
das Pedras Espirituais) sem alterar o prefab. `Interface/TemaUI.cs` = kit de UI (janelas de
laca, botões, títulos). Mochila com abas Mochila/Atributos: `Cultivo/AbaAtributos.cs`.
Com a mochila aberta: nome do item ao passar o mouse (`Inventory/DicaItem.cs`) e botão direito ou Shift + clique manda o item entre barra e mochila (`InventoryManager.MoverParaOutroLado`).
**Opções (menu principal e pausa)** — feitas em 16/11 sem mexer nos prefabs (`Canvas`, `MenuPrincipal`, `HudsGameplay`): `Menu/ConfiguracoesJogo.cs` guarda no PlayerPrefs volumes (Geral → `AudioListener.volume`; Música e Ambiente guardados para os sons usarem quando entrarem), tela cheia, resolução e qualidade, e aplica ao abrir (resolução e qualidade só no jogo compilado). `Menu/OpcoesMenu.cs` (criado pelo `MenuController.Awake`) acha os controles pelo nome: barras com pino e %, Resolução/Qualidade com as opções reais, Tela Cheia, Linguagem Português (BR) / English, aba Controles reescrita em duas colunas só com o essencial (movimento, ações, M, Z X C V B, Esc; os minijogos explicam os próprios controles na tela, pedido do Diogo; o texto antigo do prefab falava de Q/Z/X/C para ferramentas), "TelaInicial" vira "Tela Inicial". Na HUD o campo `painelOpcoes` do MenuController é vazio (usa a área das abas). `PauseMenuController.PorNaFrente` dá um Canvas próprio (ordem 400) à pausa, que antes ficava atrás da placa do relógio; o overrideSorting só vale depois do SetActive(true). Com save, o menu abre com "Continuar" selecionado (`MenuSalvamento.SelecionarAoAbrir`). As ações Mine/Hoe/Axe/Water (Q/Z/X/C) do `Player Controls.inputactions` não são usadas por nenhum script.
**Inglês** (16/11) — `Idioma/Idioma.cs` (idioma atual em `cfg_idioma`, `Idioma.T(texto)`) + `Idioma/Tradutor.cs` (DontDestroyOnLoad, LateUpdate com ordem 10000: troca cada TextMeshPro da tela pela tradução e guarda o original; em português não faz nada; ignora o texto de `TMP_InputField`). Dicionário `Resources/Idiomas/en.txt` gerado por `Docs/Idiomas/extrair.js` + `montar.js` a partir de `en*.tsv` e `extra.tsv` (como usar e termos: `Docs/Idiomas/README.md`). Escolha na aba Linguagem (Português (BR) / English). **Texto novo no jogo = rodar extrair + montar e traduzir o que aparecer em `faltando.txt`.** Não comparar o texto da tela com português para decidir lógica (o `MenuSalvamento` procura "JOGAR" só ao carregar a cena, antes do Tradutor). A fonte Teachers tem os acentos e o inglês; não há caracteres chineses. Moldes (`{0}`) são testados do que tem mais texto fixo para o que tem menos (senão "Andar {0}" engolia "Andar {0} da mina? ..."). Traduções de 19/11 (chuva, falas de contexto, lições novas) em `Docs/Idiomas/en_9.tsv`.
**Feminino/masculino** — `Player/Genero.cs`: `Genero.G("discípula", "discípulo")` pela skin (só a masculina usa o masculino). Os dois textos ficam inteiros no código para o extrator achar. Falas do `BancoNpcs` no feminino têm a versão masculina no mapa `FalasContexto.Masculinas` (`AjustarGenero`). Texto que fala da jogadora: evitar "parada"/"cansada" (usar "sem se mexer") ou usar o `Genero`.
**Menu de atalhos (F10)** — `Interface/MenuAtalhos.cs` (vale também no jogo compilado, pausa o jogo, Esc fecha): Qi ×100, derrubar tomo (`AtalhoTomoApresentacao`), kit de alquimia (`AtalhoAlquimia`), descer/próximo guardião/sair na masmorra e a página **TPs** (fazenda, vila, loja, floresta, escola, pedreira, portal, masmorra andar 1 e último checkpoint; usa `ChegadaEntreCenas.AnotarOrigem/AnotarAlvo`). Não existem mais teclas F4–F9 soltas; F12 (print, só no Editor) continua.
Aviso de interação: `Interface/AvisoTecla.cs` (tecla E em pixel art sobre moradores e baús).
**Tutorial** (19/11) — `Interface/Tutorial.cs` (DontDestroyOnLoad, criado sozinho): caixas de diálogo (placa com o título, texto letra a letra, páginas, E continua, Esc pula) que **pausam o jogo** e aparecem **uma vez cada, só quando ficam úteis**; vistas guardadas em `EstadoMundo.tutoriais` (save antigo sem a lista vê tudo de novo). Lições no dicionário do começo do arquivo (id → título + páginas). Gatilhos no `Checar` (cena, item na mão, estado do cultivo/escola/toxina, mochila aberta, 20h) e, antes de abrir janelas, `Tutorial.Antes(id, abrir)`: tomo (antes do minigame), loja, mestre de escola (sem escola), caldeirão. Espera 1,5 s depois de trocar de cena e não abre por cima de diálogo, transição, minigame, janela, pausa, F10 ou jogadora morta. Ligar/desligar e "Rever todas as lições": F10 → **Tutoriais** (`Tutorial.Ligado` no PlayerPrefs). A lição "cultivo" avisa que o cultivo não ensina técnica: técnicas só nas escolas (conferido em 19/11: sem escola, Z X C V B não fazem nada, nem depois de despertar; entrar na escola não dá técnica). Texto novo no tutorial = rodar extrair + montar (traduções em `Docs/Idiomas/en_8.tsv` e `en_9.tsv`). Lições de 19/11 (2ª leva): chuva, desmaio (`PlayerHealth.Desmaiou`), baú, canalizador, um bioma por faixa da mina (Jade 21+, Obsidiana 41+, Pântano 61+, Céu 81+) e uma por reino rompido (2 a 5, título = nome do reino).
**Teste de transições** — `Editor/TesteTransicoesAoVivo.cs` (`Temp/teste_transicoes.txt` com `rota`, `portas`, `masmorra`, `dormir`, `morrer`, `tps`, `menu`, `resto`, `novojogo` (apaga o save!), `habilidades`, `tutorial`, `camera`, `dialogos`, `chuva`; resultado em `Prints/teste_transicoes.txt`). `dialogos` junta todas as falas de todos os moradores em 96 situações (chuva, escolas, reinos, mina, hora, vida baixa, toxina, as duas skins) e mostra cada uma na caixa em pt e en: confere se cabe, se está traduzida e se não sobrou português (passou em 19/11: 289 falas + 130 páginas do tutorial; prints `Prints/teste_dialogos_pt|en.png`). `chuva` força a chuva pelo F10 e confere lição, gotas, terra molhada, luz, casa sem chuva, vila com chuva e mina sem (11 ok em 19/11; `Prints/teste_chuva_*.png`). Confere tela escura/clara, cena certa, duplicados, câmera sem deslizar e jogadora na tela. Passou tudo em 19/11 (resto 113, novojogo 17, habilidades 7, tutorial 40). Os testes desligam o tutorial enquanto rodam (menos `tutorial`/`novojogo`). Gotcha: teleportar a jogadora para dentro de casa sem passar pela porta deixa o limite da câmera da fazenda (a porta é quem troca o limite).
Gotcha: o `Icon` de cada slot tem um UISlot próprio — sua imagem não pode receber raycast.
Gotcha TMP: não definir outline em texto dentro de painel desativado (dá erro).
Texto que precisa caber numa linha: `TemaUI.CaberNumaLinha(texto, tamanhoMinimo)` (auto-size + reticências).
F10 também tem a página **Reinos** (`Cultivo/AtalhoReinos.cs`): kit fazenda (adubo, sementes espirituais, canalizador, baterias), kit ferramentas (níveis 1–5), sala de obsidiana (andar 41) e "Subir 1 reino" (só teste, sem fundação).

**Cultivo** — `Cultivo/`: `Cultivo.cs` (os 5 reinos do Houtian: Condensação de Qi → Condensação de Sangue →
Transformação de Tendões → Forjamento de Ossos → Abertura de Meridianos, 9 camadas cada, nível máx. 45 = auge do Houtian; **1 reino a cada 20 andares da mina**;
poder ×1,45 ao aprender, +6%/camada, ×1,5/reino; custo 150·1,22^(n−1), romper reino ×5 e exige o guardião do andar 20/40/60/80).
**Rompimento** não é automático: barra cheia + guardião vencido = `ProntoParaRomper` (barra pisca dourada) → `JanelaRompimento`
(botão Romper na aba Atributos ou M) oferece 1 minério + 1 planta da faixa crus (20/10/3/1 conforme a categoria baixa/média/alta/suprema)
ou uma pílula de avanço. O resultado fica gravado para sempre na `Fundacao.cs` (vida/estamina pelo minério, Qi pela planta,
×1,05/1,12/1,22/1,35; dois supremos = Fundação Celestial +8% em tudo; pílula soma Poder/dano). Dados em `TabelaRompimento`
(Resources), montada pelo menu **Ferramentas/Cultivo/Criar Rompimentos** (`Editor/ArteRompimento.cs`; prévia sem criar nada em
Ferramentas/Cultivo/Previa dos Rompimentos → Prints/previa_rompimento_*.png). Receitas de avanço precisam ser aprendidas
(`ReceitasConhecidas`, no save): baixa com o Mestre na barreira, média/alta em pergaminhos (`ItemPergaminho`) das caixas da faixa,
suprema nos andares 16–19 de cada faixa (10%/andar, garantida em 12 tentativas); minério supremo garantido no baú da arena 20/40/60/80
(`Masmorra/PremiosRompimento.cs`). Pílulas de avanço = `Alquimia/ItemPilulaAvanco`; receitas supremas não explodem.
A etapa seguinte (o que cada reino libera, biomas, Xiantian e tribulação) está em `Docs/Reinos_ProximaEtapa.md`. `Meditacao.cs` (M;
fadiga 2 min→50%, 5 min→25%; +3%/andar na masmorra; toxicidade reduz), `ItemTomo` +
`MinigameCultivo` (tomo de cultivo: minigame "Circulação do Qi" para aprender),
`ItemConsumivelQi` (núcleos e cristais), `EspadaVoadora.cs` (espada segue o mouse e gasta Qi; agora é a técnica **Z da Escola da Espada**, disparada pela `TecnicasJogador`, 80% do dano por corte), `HudCultivo` (barra de cultivo, com a % até a próxima camada). Barra de **Qi de uso** (azul, gasto pela espada voadora, aparece depois de aprender a cultivar) criada pela `HudNova`: ordem Vida, Estamina, Qi, Cultivo. Qi ×100 (teste/apresentação) e "Kit de rompimento" (`Cultivo/AtalhoRompimento.cs`) ficam no menu de atalhos (F10); "Ir à barreira do reino" está na página Reinos.

**Escolas** (feitas em 14/11) — `Escolas/`: 3 escolas marciais, uma por jogo (entrar é para sempre; exige já cultivar o Qi). Cada uma tem 5 técnicas nas teclas **Z X C V B**, compradas com o mestre por 50/150/300/700/1500 Pedras e liberadas pelos reinos 1–5 (`Escolas.cs`: dados, preços, modificadores, cor da arma por reino; save em `EstadoMundo.escola`/`tecnicas`, máscara de bits).
- **Corpo** — Tie Shan, barraca do leste da praça (`BancoNpcs.BarracaCorpo`, com boneco de treino ao lado). Faixas de Punho; técnicas gastam **estamina** (+20% de estamina): Punho Trovejante, Chute Giratório, Palma da Montanha (tontura), Corpo de Ferro (4 s: metade do dano, sem interromper, 30% volta; jogadora fica azulada com faíscas), Cem Punhos do Dragão.
- **Espada** — Yun Feng, escola da Floresta. +40% de dano, −20% de vida, −15% de Qi: Espada Voadora (`EspadaVoadora`), Corte Lua Crescente, Passo Relâmpago (invulnerável, corta no caminho), Chuva de Espadas, Espada que Corta o Céu.
- **Cinco Elementos** — Lan Yue, templo entre os pinheiros ao norte do acampamento de pesca (`BancoNpcs.TemploElementos`). Cajado (clique = tirinho de Qi): Espinhos da Terra, Lâminas de Metal, Onda (apaga queimadura), Raízes (prendem e curam), Fênix do Grande Ciclo (×1,6 se Z, X, C, V vierem antes na ordem, até 10 s entre cada uma).
- Arquivos: `TecnicasJogador` (teclas, recargas, custo, dano, `MiraTeste` para os testes), `JanelaEscola` (E no mestre: convite e compra), `HudTecnicas` (5 quadrinhos com recarga sobre a hotbar), `EfeitosTecnica` + `ArteTecnicas` (efeitos e ícones em memória), `ArmasEscola` (Punhos/Cajado = `ItemFerramenta` tipo `Punhos`/`Cajado`; clique esquerdo com eles faz o ataque básico), `PoseJogador` (soco, palma, chute, cajado de `Resources/Escolas/Poses` e `PosesMasc`, com o Animator desligado), `CenarioEscolas` (templo e boneco criados ao carregar a vila, sem mexer na cena). Geradores e prévias da arte em `Docs/Escolas/`.
- F10 → **Escolas (técnicas)**: entrar à força numa escola, aprender as 5, +5000 Pedras, sair (teste) e TPs para os 3 mestres.
- Teste ao vivo: `Editor/TesteEscolasAoVivo.cs` (menus Ferramentas/Testes/Escolas - …; comandos `vila`, `corpo`, `espada`, `elementos`, `save`, `mapa` por `Temp/teste_escolas.txt`; resultado em `Prints/teste_escolas.txt`). Passou tudo em 14/11 (vila 7, corpo 24, espada 20, elementos 22, save 5). Com "masc" depois do nome (ex.: `corpo masc`) veste o personagem masculino e confere quadro a quadro que só aparece a arte dele: passou em 14/11 (corpo 28, espada 24, elementos 26; 0 quadros dela; ampliação em `Prints/teste_escolas_masculino.png`).

**Masmorra** — `Masmorra/`: `GeradoresMasmorra` (Strategy: Caminhada, Autômato, BSP, Híbrido =
o do jogo), paredes e chão em 3/4 desenhados em código por `Masmorra/ArteCaverna.cs` (topo, paredão de 2 células, chão com sombra; peças salvas em Resources/TilesCaverna.asset pelo menu Ferramentas/Pedreira/Gerar Pecas da Caverna e Repintar, que também repinta e salva a cena Mines — rodar de novo depois de usar Gerar Pedreira), **5 biomas, 1 por faixa de 20 andares** (`Masmorra/BiomaMasmorra.cs`: Caverna, Veios de Jade, Obsidiana, Pântano Tóxico, Céu Estrelado; paleta das peças + enfeites gerados em memória — cristais, lava, poças e névoa tóxica, cristais flutuantes e constelações, com `EnfeiteBioma` para flutuar/derivar; só a Caverna fica no asset; prévia em Prints/previa_biomas.png; a névoa do Pântano soma toxina via `NevoaToxica`), **minérios por faixa de 20 andares** (`TabelaMinerios` em Resources, menu Ferramentas/Masmorra/Criar Minérios das Faixas = `Editor/ArteMineriosFaixas.cs`): 1–20 Carvão/Cobre Azul/Gema de Baixo Grau, 21–40 Ferro Estelar/Jade/Gema de Médio Grau, 41–60 Prata Lunar/Rubi de Jade/Gema de Alto Grau, 61–80 Ouro Espiritual/Jade de Qi/Gema de Grau Superior, 81–100 Meteorito Celeste/Cristal de Relâmpago/Gema Celestial (nenhum se repete entre faixas), `ConstrutorAndar`, `ParametrosAndar` (72×54 → 120×84), `GeradorArena` (andares
10, 20, 30… viram arena com o guardião), `GerenciadorMasmorra` (monta o andar, inimigos,
drops, tomo a partir do andar 5; **cada entrada reconstrói o andar** com semente nova —
mapa, minérios, baús e inimigos novos; só ficam salvos andar mais fundo, checkpoints e o
guardião vencido), perigos dos biomas (`Masmorra/PerigoBioma.cs`: lava da Obsidiana queima, poças do Pântano envenenam; raios no Céu
Estrelado a cada 9–14 s fora das arenas), luz e tinta dos objetos pela paleta do bioma (`BiomaMasmorra.CorLuz`/`TintaObjetos`),
conjunto de rompimento 5 na faixa 81–100 (reino 6, guardado para o Xiantian: a janela não abre no auge) e fim do andar 100
(Núcleo do Trovão Celeste + aviso "Auge do Houtian"), `ChefeMasmorra`
(barra do guardião). Descer, sair e próximo andar de guardião ficam no menu de atalhos (F10). Checkpoints a cada 5 andares (`Interface/SeletorAndar`).

**Inimigos** — `Enemy/`: `InimigoBase` (animação por quadros, dano, recuo, morte, drops,
barrinha de vida, números de dano) + `InimigoJavali`, `InimigoMorcego`, `InimigoPangolim`
(guardião do andar 10); andares 11+: `InimigoLobo` (Lobo da Névoa, matilha que uiva, rodeia e dá bote; vira névoa ao apanhar),
`InimigoSlime` (Slime de Sangue, salto com marca no chão, divide em 2 filhotes, derruba Essência de Sangue) e
`InimigoEscorpiao` (Escorpião Rei de Jade, guardião do 20); andares 21+: `InimigoGolem`
(Golem de Jade, sozinho: Soco Rachador com faixa no chão + Arremesso de Rocha em arco), `InimigoLesma` (Lesma de Cristal, bando:
3 lascas em leque + rastro de poças que deixa lenta) e `InimigoTigre` (Tigre Branco, chefe do 30:
Garrada Dupla, Rugido em cone que atordoa 1 s, Salto com marca, fúria azul abaixo de 50% com 3 investidas marcadas que
atravessam a jogadora e deixam lâminas de vento); andares 31+: `InimigoLouvaDeus` (Louva-a-deus de Jade, sozinho: Bote das Foices —
fica quase invisível, só os olhos brilham, marca o chão, salta e corta em X — e Corte Duplo, o 2º mais forte), `InimigoVespa`
(Vespa Esmeralda, bando de 3–4: zigue-zague, Roda do Enxame em volta da jogadora e Mergulho Ferroada com faixa de aviso e veneno leve)
e `InimigoTartaruga` (Tartaruga Negra da Montanha, guardiã do 40: demora 1 s para virar;
Bote da Serpente atrás ou na frente com veneno, Casco Fechado em que só as costas levam dano, Pisão com marca, onda e pedras de jade,
fúria abaixo de 50% com Casco Pião que gira, espalha lascas e depois fica tonta); andares 41+: `InimigoSalamandra` (Salamandra de Lava,
sozinha: Bola de Fogo em arco com marca, deixa brasa no chão, e Rastro de Brasa — faixa de aviso, dispara e deixa brasa), `InimigoRatoBrasa`
(Rato de Brasa, bando de 3–4: roda em volta da jogadora, um de cada vez marca, salta, morde e volta; ao morrer pisca, marca o chão e estoura
em faíscas + brasa) e `InimigoTaotie` (Taotie, a Fera Devoradora, chefe do 50: Mordida com marca que empurra,
Inspirar Devorador = cone que puxa para a boca (correr para trás resiste) e morde quem chegar, Cuspe de Lava = 3 marcas → 3 bolas → poças
de lava, fúria abaixo de 50% Fome Insaciável: rochas de obsidiana voam para a boca, ele cresce e esquenta e solta um anel de lava de raio 4,5
com 1,3 s de aviso); andares 51+: `InimigoCaranguejo` (Caranguejo de Obsidiana, sozinho: anda de lado, vira devagar, Pinça Esmagadora
com marca à frente; Carapaça = golpe de frente não dá dano, mostra faísca e "0" pelo evento `EnemyHealth.OnBloqueado`), `InimigoEspiritoChama`
(Espírito de Chama, bando de 3–4, flutua: Toque Ardente pelas costas com queimadura, Explosão de Chama com marca que deixa brasa; um de cada vez)
e `InimigoPassaroVermelhao` (Pássaro Vermelhão, guardião do 60: Bicada de Fogo com marca, Chuva de Penas = sobe e marca 7 pontos que viram
fogo + brasa, Rasante Flamejante = faixa marcada, atravessa a jogadora e deixa linha de brasa, Renascer das Cinzas uma vez abaixo de 50%:
vira cinzas invulnerável, explode em anel de raio 4 e volta com +25% da vida, mais rápido); andares 61+: `InimigoSapo` (Sapo Venenoso,
sozinho, pula para ficar longe: Língua = faixa de aviso, a língua estica e puxa a jogadora com `Player.Arrastar`; Cusparada em arco
com marca → veneno + poça tóxica), `InimigoAranha` (Aranha do Pântano, bando: uma de cada vez; Teia = faixa → bola de teia que prende
com `TeiaMasmorra`; Salto Venenoso com marca) e `InimigoCentopeia` (Centopeia Gigante, chefe do 70: Mandíbula com marca, Corrida em S
= 3 faixas marcadas, deixa poças tóxicas; Mergulho = some sob o chão, rachaduras seguem a jogadora, marca e sai por baixo; fúria abaixo
de 50%: Anel que Aperta = os gomos formam um anel em volta dela e fecham; cruzar o anel machuca); andares 71+ (feitos em 11/11): `InimigoAfogado` (Afogado do Pântano, sozinho: Unhas da Lama com marca + lentidão;
Mão da Lama = afunda invulnerável, bolhas seguem os pés dela, marca e sai agarrando com tontura), `InimigoFogoFatuo` (Fogo-fátuo, bando:
Piscar = some e surge colado nela com marca; Dreno de Qi com `DrenoQiMasmorra`, fica mais forte quanto mais suga) e `InimigoSerpente`
(Serpente de Nove Cabeças, guardiã do 80: Botes com veneno, Sopro Tóxico em cone + névoa, Chuva de Veneno = 4 poças tóxicas, fúria abaixo
de 50%: Nove Botes = 9 faixas em leque com um vão); andares 81+: `InimigoRaposa` (Raposa Ilusória, sozinha: Ilusões = some e volta com 2
cópias que somem ao apanhar; Fogo-de-Raposa = 3 chamas, a última persegue), `InimigoPardal` (Pardal do Trovão, bando: Mergulho com
`RaioMasmorra.Cair`; Corrente = dois pardais ligam um fio elétrico e varrem por cima dela) e `InimigoQilin` (Qilin do Trovão, chefe do 90:
Coice que empurra, Galope em faixa que deixa raios, Chifre = 3 raios, fúria: Tempestade = sala escura e raios seguindo os pés dela por 6 s);
andares 91+: `InimigoGrou` (Grou Celeste, sozinho, fica longe: Penas-Lâmina em leque, Rajada de Asas que empurra, foge ao apanhar),
`InimigoJiangshi` (Jiangshi, bando, só pula: Saltos em Linha com faixa; golpe de frente arranca o talismã e ele trava 3 s, `TalismaCaindo`)
e `InimigoDragao` (Dragão Azul Celeste, guardião do 100: Garra com choque, Sopro de Trovão em faixa larga, Voo entre as Nuvens = some,
sombra segue, cai com onda; fúria: solta a Pérola, que cura 1,5%/s e chama raios; 3 golpes na pérola a racham e ele fica tonto 3 s;
a fúria não desliga quando a cura passa de 50%). `InimigoBase.Atravessar(bool)` = bicho passa através da jogadora. Cópias da raposa e
pérola do dragão = objetos com `EnemyHealth.Invulneravel` + `OnBloqueado`.
Veneno = `VenenoMasmorra.Aplicar(dano por tique, s)` e queimadura = `QueimaduraMasmorra.Aplicar(dano por tique, s)` (tique a cada 0,5 s,
não acumulam com eles mesmos; usam `PlayerHealth.PerderVida`, que não interrompe a jogadora como o `TakeDamage`).
`Player.Arrastar(velocidade, s)` = empurrão/puxão somado ao andar (a jogadora resiste andando para o outro lado). Cada faixa de 10 andares
tem bichos próprios (`GerenciadorMasmorra.CriarInimigos`). `EfeitoMasmorra` = anel, marca de aviso no chão, espinho brotando,
faixa e cone de aviso (`Faixa`/`Cone` + `NaFaixa`/`NoCone`). `ProjetilMasmorra` (projétil reto e em arco; `Ferir` dá uma folga
de 0,4 s entre acertos de projétil/zona, porque a vida da jogadora não tem invencibilidade) e `ZonaMasmorra` (poça grudenta,
lâmina de vento, brasa/poça de lava que queimam quem pisa, `PocaToxica` = veneno + toxina, `NevoaToxica` = só toxina). `Player.Lentidao(fator, s)` e `Player.Atordoar(s)`.
Efeitos prontos para os andares 51–100 (feitos em 11/11; todos já usados: teia pela aranha, poça tóxica por sapo/centopeia/serpente, dreno pelo fogo-fátuo, raio por pardal/Qilin/dragão, corrente pelos pardais; como chamar em `Docs/Bestiario/README.md`, seção 5):
- `TeiaMasmorra.Prender(s)`: usa `Player.Prender`/`Soltar`; mexer para os lados solta mais rápido.
- `DrenoQiMasmorra.Sugar`: fio de luz que tira Qi de uso com `PlayerHealth.DrenarQi`.
- `ToxinaMasmorra.Somar`: metade a partir do reino 4. As névoas do bioma Pântano têm `Enemy/NevoaToxica.cs`, que soma 1,5/s.
- `RaioMasmorra.Cair`: marca e depois raio, com dano + tontura.
- `RaioMasmorra.Corrente`: fio elétrico entre dois Transforms; choque no máximo a cada 0,8 s.
- O `ProjetilMasmorra.Reto` ganhou `aoAcertar`.
- Desenhos em memória em `Enemy/ArteEfeitos.cs`: teia, bola de teia, poça tóxica, raio.
`EnemyHealth.Invulneravel` (escorpião enterrado, lobo em névoa). `BichoNeutro` (lebre e cervo, bichos comuns da Floresta). `EnemyHealth` (eventos OnFerido/OnMorreu). Arte e prefabs gerados
pelo menu **Ferramentas/Masmorra/Criar Inimigos** (`Editor/ArteInimigos.cs` + `ArteInimigosFaixa2.cs` + `ArteInimigosFaixa3.cs` + `ArteInimigosFaixa4.cs` + `ArteInimigosFaixa5.cs` + `ArteInimigosFaixa6.cs` + `ArteInimigosFaixa7.cs` + `ArteInimigosFaixa8.cs` + `ArteInimigosFaixa9.cs` + `ArteInimigosFaixa10.cs` →
Resources/Inimigos, Sprites/Inimigos, itens em Resources/Itens). Drops de minério:
Ferramentas/Masmorra/Criar Drops de Minério (Carvão, Cobre Azul). **Bestiário 21–100 aprovado
pelo Pedro (10/11; materiais 71–100 em 11/11); faixas 21–100 todas implementadas (71–100 em 11/11)**: `Docs/Bestiario/` (README com bicho por faixa, papel sozinho/bando/chefe/guardião,
tamanho e ataques; `sprites/` 1×, `previas/` folhas dos bichos e dos ataques em 3 quadros aviso→golpe→depois, `gerador/` scripts Node/PowerShell
que desenharam tudo). Mobs têm 2 ataques; chefes e guardiões têm 4 (perto, 2 especiais com aviso, fúria abaixo de 50%), como pangolim e escorpião.
Cada bicho derruba um material vendável (`InimigoBase.extra`): Presa de Javali, Asa de Morcego de Jade, Escama de Bronze (pangolim), Pelo da Névoa (lobo), Essência de Sangue (slime), Ferrão de Jade (escorpião), Coração de Jade (golem), Muco de Cristal (lesma), Garra do Tigre Branco, Foice de Louva-a-deus, Asa de Vespa Esmeralda, Placa do Casco Negro (tartaruga), Escama de Salamandra, Cauda de Brasa (rato), Chifre do Taotie, Pinça de Obsidiana (caranguejo), Centelha de Chama, Pena do Vermelhão, Pele de Sapo Venenoso, Seda do Pântano (aranha), Mandíbula de Centopeia, Alga do Afogado, Essência de Fogo-fátuo, Presa da Serpente de Nove Cabeças, Cauda da Raposa Ilusória, Pena do Trovão (pardal), Chifre do Qilin, Pena do Grou Celeste, Talismã Rasgado (jiangshi), Escama do Dragão Azul, Pele de Lebre, Chifre de Cervo. Preços de venda em `LojaUI.Precos` (pelo nome do asset).

**Casa** — todo móvel é um `ItemMovel` (Items/Moveis, prefabs em Prefab/Moveis, gerados por `ArteMoveis` ao rodar Ferramentas/Interiores/Gerar Casa da Jogadora). Dentro da casa, botão direito pega e clique esquerdo coloca (`Interiores/DecoracaoCasa.cs`); posições no save. Baú: criado na aba Criar da mochila (`Inventory/PaginaCriar.cs`); E perto dele abre a janela ao lado da mochila (`Inventory/BauUI.cs`, 24 espaços por baú em `Interiores/BauCasa.cs`, conteúdo no save). Baú com itens não pode ser guardado. Baú e caldeirão (`ItemMovel.foraDeCasa`) também podem ficar na fazenda; E usa o mais perto (`Interiores/MovelUsavel.cs`).
**Acordar em casa** (21/11): depois de desmaiar e ao dar "Continuar", a jogadora aparece de pé ao lado direito da cama, dentro de casa (pedido do Diogo: nem em cima da cama nem na entrada; se o lado estiver ocupado, logo abaixo da cama) (`Interiores/AcordarEmCasa.cs`, chamado por `PlayerHealth.AplicarNovoDia` e `MenuSalvamento`; usa `PortaInterior.LevarPara`, o mesmo teleporte da porta, com a câmera presa no interior; a posição vem do desenho da cama, não do gatilho, que é só o colchão). Teste ao vivo: `Editor/TesteCasaRioChuva.cs` (`Temp/teste_casa.txt`: continuar, desmaiar, ponte, chuva, onde; não grava nada no disco).

**Alquimia** — `Alquimia/`: caldeirão criado na aba Criar; E abre `JanelaCaldeirao` (escolhe a receita, gasta os ingredientes) e `MinigameAlquimia` (Espaço controla a temperatura, teclas 1/2 adicionam na ordem; pureza decide a qualidade; temperatura no topo explode). `ReceitaPilula` em Resources/Receitas e `ItemPilula` em Items/Pilulas (4 pílulas × 4 qualidades, com toxina), gerados por `Editor/ArteCaldeirao.cs` (menu Ferramentas/Itens/Criar Caldeirao e Pilulas). Kit de alquimia (caldeirão, baú e ingredientes) no menu de atalhos (F10).

**Pesca** — `Pesca/`: Vara de Pesca = `ItemFerramenta` tipo `Pesca` (vem no kit de novo jogo; jogos salvos pegam no F10). Com ela na mão, clique de frente para a água (Tilemap "Water" ou objeto "Lago...") lança a boia (`Pescaria`, 4 de estamina; vara e linha desenhadas com LineRenderer saindo da mão; a jogadora faz as poses de pesca de `Resources/Pesca/PosesPesca` — quadros do machado sem a ferramenta, menu Ferramentas/Itens/Criar Poses de Pesca = `Editor/ArtePescaPersonagem.cs` — com o Animator desligado durante a pesca); o peixe morde em 4–10 s, aparece "!" e há 0,9 s para clicar; aí abre o `MinigamePesca` (segurar clique/Espaço sobe a rede; manter o peixe dentro enche a captura). 8 peixes (`ItemPeixe` em Resources/Peixes, com cena, horário, peso e dificuldade; Koi ~1% por mordida): Carpa Prateada, Carpa do Arrozal (fazenda, dia), Bagre do Lodo, Perca Listrada de Jade, Enguia do Lago, Carpa Dourada, Peixe-Lua de Cristal, Koi Espiritual. Arte e assets: menu Ferramentas/Itens/Criar Vara e Peixes (`Editor/ArtePesca.cs`). Preços na `LojaUI`.

**Plantas** — 5 culturas em `Assets/Crops` (Ginseng Espiritual, Arroz de Jade, Lingzhi Púrpura, Lótus Carmesim, Erva da Lua), desenhadas por `Editor/ArteSementes.cs` (menu Ferramentas/Itens/Criar Sementes e Plantas). Plantar acha a cultura pelo `RegistroItens`.

**O que cada reino libera** (feito em 12/11; plano e situação em `Docs/Plano_Reinos_Houtian.md`):
- Reino 1: o regador com Qi ≥ 6 rega **3×3 com água de Qi** (`PlayerWateringCan`, `FarmManager.TryWaterCell(cell, comQi)`/`IsCellQi`, brilho azul num Tilemap criado em tempo de execução; `MarcadorAlvo` mostra o 3×3). Plantas com `CropData.espiritual` (as do rompimento) só contam o dia com Qi na célula.
- Reino 2: `Farming/Adubo.cs` — Essência de Sangue na mão sobre a planta = `Crop.Adubar()` (pula 1 dia, 1×/dia). Planta adubada tem 15% de virar **mutante** ao amadurecer (aura vermelha/roxa) e dá `CropData.colheitaMutante` (18 itens em `Items/Mutantes`). `Farming/Mutantes.cs`: vale ×4 na loja, entra no caldeirão no lugar da comum (+15 de pureza cada) e conta como a comum no rompimento.
- Reino 3: `ItemFerramenta.nivel`/`reinoExigido`, 5 níveis de machado e picareta (`Items/Ferramentas/Machado_1..5`, `Picareta_1..5`; Cobre Azul, Ferro Estelar, **Prata Lunar = espiritual**, Ouro Espiritual, Meteorito), feitos na aba Criar (`PaginaCriar`, agora paginada, receitas com vários itens e a ferramenta anterior, "Exige reino X" em cinza). Golpe = 1 + nível (`Player/Tools/FerramentaNaMao.cs`); sem o reino, funciona como a inicial e avisa "falta Qi". **Obsidiana selada** (`Masmorra/ObsidianaSelada.cs`): salinha com baú esculpida depois da geração (`GerenciadorMasmorra.EsculpirSalaObsidiana`, andares 41–60 e 25% em 61–100; não mexe no gerador do TG), só a picareta nível 3+ quebra (6 golpes). **Tronco Antigo** (`Breakable Objects/TroncoAntigo.cs`): machado 3+, 10 golpes, 3–5 Madeira Antiga, volta em 7 dias (`EstadoMundo.troncosCortados`); 3 na MainFarm e 4 na Floresta pelo menu Ferramentas/Fazenda/Colocar Troncos Antigos (só põe os troncos e salva essas cenas).
- Reino 4: toxina com consequência (`PlayerHealth.LimiarToxina` 75, 90 no reino 4): "Intoxicada" perde vida devagar e recupera estamina pela metade; gota verde com a % na HUD.
- Reino 5: **Canalizador de Qi** (`Farming/CanalizadorQi.cs`, móvel `foraDeCasa`): toda manhã rega com Qi o 5×5 e gasta 1 dia de carga (máx. 14); E recarrega com Bateria de Qi (+7) ou 50 de Qi (+1); carga em `MovelSalvo.carga`.
- Gotcha do Tilemap da fazenda: `WorldToCell(GetCellCenterWorld(c))` devolve c+(1,1) por causa da âncora do tile; para "a célula desenhada aqui" usar `PlayerActionArea.CelulaDesenhadaEm(tilemap, pos)` (pública; usada pelo canalizador e pelo encaixe dos móveis). A planta mutante também fica levemente rosada, com a aura na frente dela.
- Teste ao vivo de tudo isso: `Editor/TesteReinosAoVivo.cs` (menu Ferramentas/Testes; comandos fazenda, toxina, lava, pantano, ceu, andar100 no Play e tg fora do Play; disparo também por `Temp/teste_reinos.txt`; resultado em `Prints/teste_reinos_vivo.txt`). Tudo passou em 12/11 (prints `Prints/teste_fazenda_*`, `teste_toxina_intoxicada`, `teste_biomas_perigos`, `teste_andar100`, `teste_mutantes_aura`).
- Arte de tudo isso: `Editor/ArteReinos.cs` (menu Ferramentas/Itens/Criar Itens dos Reinos; prévia em Ferramentas/Itens/Previa dos Itens dos Reinos → `Prints/previa_reinos.png`, **aguardando aprovação do Pedro**). Para rodar tudo pela linha de comando: `Editor/ExecutarMenusLote.cs` (`-executeMethod ExecutarMenusLote.Reinos`).

**Vila** — `Vila/`: 8 moradores (`BancoNpcs`: Mestre "???" no lago, Wang Fu lojista, Li Hua,
Zhang Wei, Chen Bo, Mei Lin, Liu Yang, Zhao Xiu), rotina por hora numa FSM (`NpcVila`),
caminhos pelas ruas (`CaminhosVila`, Tilemap "Road"), arte: **desde 16/11 o `ArteNpc` carrega as folhas de `Resources/Moradores/<id> Down|Up|Right.png`** (geradas pelo `Docs/Moradores/gerador/moradores.js` a partir dos personagens novos; pés 2 px acima da borda, o mestre dos elementos tem 40 px de altura) e só desenha por código (o desenho antigo) se faltar a folha; prévia de todos em Ferramentas/Vila/Previa dos Moradores → Prints/previa_moradores.png, diálogo com E
(`DialogoNpc`), dicas do Mestre (`DicasMestre`), segredos liberados com 3/5/7 dias de
conversa (`MemoriaNpcs`; história oculta: seita que selou algo sob a montanha / Grande
Alquimista sumido na mina), loja (`LojaUI`, abas Vender e Comprar, 6 linhas por página; vende as 5 sementes
básicas por metade do preço da colheita e a semente baixa/média de cada faixa, 20·2^(faixa−1) e ×2,5,
liberadas pelo andar mais fundo da mina) e dinheiro
(`Dinheiro` = Pedras Espirituais). Tudo criado ao carregar a MainVillage (`PovoarVila`).
Loja do Wang Fu: prédio ao norte da praça com interior em (400,300); ele entra pela porta às 7h
e fica atrás do balcão (`DadosNpc.PontoEntrada`).
**Falas de contexto** (19/11) — `Vila/FalasContexto.cs`: a cada conversa o `NpcVila` junta a fala do dia com UM comentário sorteado (80%) entre os que valem agora: chuva (cada morador e mestre tem a sua; com chuva vem primeiro), a escola da jogadora vista por cada morador (o mestre dela é forte), sem escola mas já cultivando, o mestre falando da própria escola (0/algumas/todas as técnicas, técnicas que esperam reino) ou elogiando o rival, reino ≥ 2, andar mais fundo da mina (10/50/100), noite/manhã, vida baixa, intoxicada, Wang Fu com 3000+ Pedras e o nome da jogadora/fazenda. O Mestre do lago fala da chuva em 50% dos dias chuvosos (`DicasMestre`). Cada morador ganhou +4 falas do dia e cada mestre +2 (19/11); o lojista tem 3 falas de loja fechada (`NpcVila.LojaFechada`).

**Floresta e escola** — menu **Ferramentas/Vila/Montar Loja e Floresta** (`Editor/GeradorEscola.cs`;
refaz o prédio e interior da loja, o pórtico da saída norte da vila e a cena Floresta inteira; rodar
de novo depois de gerar a vila). Arte: `ArteLoja`, `ArteEscola`, `ArteArvoreRosa` (8 quadros por tufo,
`BalancoRosa` + `PetalasCaindo`; a ameixeira usa a mesma animação). `BichosDaFloresta` põe
3 a 5 lebres e 1 a 2 cervos sorteados no meio do mato a cada entrada (ambientação; neutros: só atacam depois de apanhar; nada de mobs da masmorra na
floresta). Interior da escola em (300,300) da cena Floresta, com o mestre Yun Feng (`BancoNpcs.MestreEspada`, criado em `PovoarVila`), mestre da Escola da Espada (ver **Escolas**).
Gotcha: mudar campo de prefab na cena por código sem registrar não fica salvo; por isso as saídas
são objetos novos (`GeradorEscola.Saida`).

**Gotcha da água (21/11)**: os tiles Animados/Agua_N têm colisão "Sprite", que vem da forma gerada pelo desenho; a folha `Agua_Quadros.png` estava com `spriteGenerateFallbackPhysicsShape: 0` e dava para andar sobre o rio da fazenda (e da vila). Agora está ligada no `.meta` e o `ArteAgua` liga sozinho ao regerar. Embaixo da estrada da ponte não há água (o gerador tira), então a ponte continua livre.
**Chuva presa ao chão (21/11)**: a chuva (`Ambiente/Clima.cs`) é desenhada na tela; `DesvioDaCamera` move pingos e respingos ao contrário do que a câmera andou (antes pareciam seguir a jogadora).
**Ambiente** — plantas ao vento, água e flores: menu **Ferramentas/Vila/Animar Natureza, Agua e Flores**
(`ArteBalancoArvores` redesenha pinheiros, bambu, arbustos, capim e mato em 8 quadros com `ArteNaturezaChinesa.Vento`;
`ArteFlores` = 5 espécies próprias; `ArteAgua` = quadros novos nos tiles Animados/Agua_N, mantendo o recorte da colisão).
Tudo tocado pelo `BalancoRosa`, com a onda de vento vindo da posição no mundo. Mato cortável
(`MatoCortavel`), luzes noturnas (`LuzNoturna`), `AnimacaoSprite`. Itens: `CollectibleItem` adiciona `AnimacaoDrop` (salto, flutuação, ímã; criar drops com `AnimacaoDrop.Soltar`). Árvores tombam em `TreeObject.Cair` e só depois soltam o material.
**Chuva** (19/11) — `Ambiente/Clima.cs` (criado sozinho, DontDestroyOnLoad): cada dia sorteia chuva (25%, nunca nos dias 1–2) pela `EstadoMundo.sementeClima`; `Clima.ChoveHoje` / `Clima.Chovendo` (= chove e está ao ar livre: MainFarm, MainVillage, Floresta, Mines, fora dos interiores em x,y > 200). Desenhada numa tela por baixo da HUD (gotas com vento, respingos no chão, véu azulado; congela com o jogo pausado) e a luz do `TimeManager` fica cinza-azulada (`Clima.TintaLuz`). Com chuva a terra arada da MainFarm amanhece molhada (`FarmManager.RegarTudoPelaChuva`, também ao entrar na fazenda), peixes mordem 30% mais rápido (`Pescaria`) e os moradores comentam. F10 → "Clima: chuva/sol hoje" força o dia (`EstadoMundo.diaClimaForcado/climaForcadoChuva`).

**Sons** (16/11, **só prévia, nada em Assets, aguardando aprovação**; o jogo ainda não tem áudio, os volumes do menu de opções só escrevem no log): `Docs/Sons/gerador/sons.js` sintetiza por código (sem nada baixado) 69 sons — interface, passos, ferramentas, pesca, alquimia, combate, técnicas, mundo, 5 ambientes em loop de 20 s e 2 músicas pentatônicas (vila e mina) — com as ferramentas de `sintese.js` (osciladores, ruído, filtros, reverberação, corda dedilhada, flauta). `node Docs/Sons/gerador/sons.js [ids]` grava `Docs/Sons/previas/<id>.wav` e `lista.json`; cada som é uma entrada da lista `SONS` (id, grupo, nome, onde toca, receita). Retorno do Diogo (16/11): **aprovados** música, ambiente, pesca e alquimia; ambientes "pareciam ventania" → vento virou brisa baixa (`vento()`); a pílula pronta antiga (metálica) foi recusada → opções `pilula_pronta_a|b|c` para escolher; **recusados** interface, personagem, fazenda, combate, técnicas e mundo (sintéticos demais). Sons gravados do Kenney (Interface Sounds e Impact Sounds, CC0, zips na Área de Trabalho) também recusados em 16/11. Decisão: ficar só com música, ambiente, pesca e alquimia (pílula pronta ainda sem escolha entre A/B/C); som parado por enquanto, nada em Assets.

**Prévias de arte em andamento (15/11, só prévia, nada em Assets, aguardando aprovação)**:
- **Casas** — `Docs/Casas/gerador/casas_novas.js` (`node` na raiz): desenho novo das 3 casas (telhado de quatro águas com beirais curvos, faixa pintada, rodapé de tijolo cinza, plataforma com degraus; a grande tem dois telhados) → `Docs/Casas/previas/Nova_*.png` e `_comparacao_casas_novas.png`. `texturas.js` = só textura por cima das casas atuais (versão anterior). Loja e escola ainda não têm desenho novo. Recusado: telhas sorteadas mais claras/escuras e musgo (pareciam erro de textura).
- **Moradores** (no jogo desde 16/11; Yun Feng virou a Mestra da Espada e Lan Yue o Mestre dos Cinco Elementos, falas ajustadas) — `Docs/Moradores/gerador/moradores.js`: os 11 personagens da vila refeitos **a partir dos dois personagens novos** (homens do `masculino.js`, mulheres do `feminina.js`), parados nas 3 vistas (`Docs/Moradores/previas/<id>.png`, `_folha_todos.png`) e **andando** (4 quadros por vista na ordem do `ArteNpc`: parado, um pé, parado, outro pé → `<id> Down|Right|Up.png`, `_andar_todos.gif`). De lado, todos os de cabelo usam a cabeça de lado do modelo (padrão da mestra da espada: sem nariz saltado nem boca). Cada um é uma linha na lista `NPCS` (cores, `cabeloForma`, barba, roupa `longo`/`curto`, `semManga`, `avental`, `largo`, `alto`, `tirar`, `remendo` = linhas desenhadas à mão). Pedidos do Diogo/Pedro já aplicados: lojista gordo; mestre dos elementos = homem negro alto, forte e sem camisa (piada: parece o do punho); mestre do punho = anão barbudo; mestra da espada = moça de cabelo preto comprido com o rosto da personagem principal; sem sobrancelha escura (dava cara de bravo); rosto mais alto na cabeça; cabelo sem degradê; mulheres de lado usam a cabeça de lado da principal. Recusado: usar a jogadora antiga como molde, todos com o mesmo corpo/rosto ("parecem irmãos"), mestra idêntica à principal. Rodar o gerador regrava as folhas em `Resources/Moradores`.

## Pendências conhecidas

- Decidir se o save também acontece ao trocar de cena / fechar o jogo (hoje só ao dormir,
  enquanto a masmorra salva sempre — inconsistente).
- Loja vende sementes (12/11); pílulas e ferramentas não. As sementes não vêm mais no começo do jogo: compram-se na loja ou pegam-se no F10 → Sementes (`InventoryManager.DarSementesIniciais`). Plano dos reinos todo testado em 12/11 (`Docs/Plano_Reinos_Houtian.md`).
- Escolas (14/11): arte do templo, boneco, poses e efeitos **aguardando aprovação do Pedro**.
- Bestiário 11–100 completo; materiais 71–100 aprovados pelo Pedro em 11/11 (Alga do Afogado 70, Essência de Fogo-fátuo 42, Presa da
  Serpente 820, Cauda da Raposa 80, Pena do Trovão 46, Chifre do Qilin 950, Pena do Grou 90, Talismã Rasgado 52, Escama do Dragão Azul
  1500; prévias `Prints/previa_faixa8_quadros.png`, `previa_faixa9_quadros.png`, `previa_faixa10_quadros.png`). 71–100 testado em 11/11 com
  vida 4000: unha do afogado 106, serpente 117–190, pardal 41–59, raposa 94–118, Qilin 146–178, jiangshi 74, grou 92, dragão 187–299
  (números e prints em `Docs/Bestiario/README.md`, seção 6). Histórico das faixas anteriores ( 51–60 e 61–70 feitas
  em 11/11 e testadas com vida 4000: pinça do caranguejo 104, bicada do pássaro 109 + queimadura 11/tique, língua do sapo 87, mordida da
  aranha 46, saída do mergulho da centopeia 208, anel que aperta 260; prints `Prints/teste_caranguejo_*`, `teste_passaro_*`, `teste_sapo_*`,
  `teste_aranha_*`, `teste_centopeia_*`; materiais aprovados pelo Pedro em 11/11: Pinça de Obsidiana 56, Centelha de Chama 32, Pena do
  Vermelhão 620, Pele de Sapo Venenoso 64, Seda do Pântano 38, Mandíbula de Centopeia 720 — prévias em `Prints/previa_faixa6_quadros.png`
  e `previa_faixa7_quadros.png`; a 41–50 foi feita em 11/11; materiais Escama de Salamandra (48), Cauda de Brasa (28) e Chifre do Taotie (520) aprovados pelo Pedro em 11/11; desenhos e ataques aprovados em `Docs/Bestiario/`; testada em 11/11 com vida 600: mordida do rato 29, estouro 44, salamandra 63 + brasa 8/tique no andar 41; Taotie no 50 com 8944 de vida, golpes de 89 a 142, prints `Prints/teste_salamandra.png`, `teste_rato_estouro.png`, `teste_taotie_*.png`). Testado em 10/11 com vida ×4 (como quem chega no reino do Sangue): soco do golem ~55, garra do tigre ~66 no andar 30; jogadora sem cultivo morre em 2 golpes no 21. Materiais novos (Coração de Jade, Muco de Cristal, Garra do Tigre Branco) aprovados pelo Pedro em 10/11. Faixa 31–40 testada em 10/11 (prints `Prints/teste_louva_*`, `teste_vespa`, `teste_tartaruga_*`; quadros em `Prints/previa_faixa4_quadros.png`): golpes da tartaruga ~100 no andar 40 com vida 600; Casco Fechado conferido (de frente 0, pelas costas leva o dano); Corte Duplo do louva ~48+72 no andar 31 (jogadora parada com 600 de vida morre em ~7 s); materiais Foice de Louva-a-deus (40), Asa de Vespa Esmeralda (24) e Placa do Casco Negro (420) aprovados pelo Pedro em 10/11. Próxima etapa dos reinos: `Docs/Reinos_ProximaEtapa.md`.
- Rompimento novo gerado e testado em 09/11 (Ferramentas/Cultivo/Testar Rompimentos: 181 ok; no jogo: barreira, baú da arena 20, Fundação Celestial, pílula suprema sem explodir; prints em `Prints/teste_jogo_*.png`). Textos sobrepostos, barra sem seleção depois do refino e relógio "21:60" corrigidos em 12/11 (`Docs/Pendencias_Rompimento.md`).
- Combate do javali/morcego pouco testado; balanceamento é primeira versão.
