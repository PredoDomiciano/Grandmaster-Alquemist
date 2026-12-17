# Personagem masculino — como o desenho é gerado e como mudar

Guia para quem for continuar este trabalho (pessoa ou IA). Tudo aqui é pixel art feita por
código: não existe arquivo de desenho para abrir num editor. Para mudar o personagem ou uma
animação, edita-se o gerador e roda-se de novo.

## O que tem nesta pasta

| Caminho | O que é |
| --- | --- |
| `gerador/masculino.js` | O **modelo parado** nas 4 vistas (frente, direita, costas; a esquerda é o espelho). Aprovado em 12/11. |
| `gerador/animacoes.js` | **Andar e correr**, 4 quadros por vista. Usa os moldes do `masculino.js`. Aprovado em 14/11. |
| `gerador/animacoes_acoes.js` | **Todas as outras animações** (o mesmo conjunto da jogadora) e as poses de pesca. Aguardando aprovação. |
| `gerador/ampliar.js` | Ferramenta para ampliar quadros e conferir pixel a pixel. |
| `modelo/MCM Modelo.png` | Folha do modelo (80×36). |
| `animacoes/MCM walking\|running Down\|Right\|Up\|Left.png` | Folhas de andar e correr (128×40 cada). |

Os geradores também gravam direto no jogo e nas prévias:

- `Assets/Sprites/MCMasc/MCM Modelo.png` (4 sprites de 20×36)
- `Assets/Sprites/MCMasc/Walking/` e `Running/` (4 folhas cada, 4 sprites de 32×40 por folha)
- `Prints/previa_personagem_masculino.png`, `Prints/previa_masculino_andar_correr.png` e `.gif`

## Como rodar

Na raiz do projeto, com o Node instalado (não precisa de nenhum pacote):

```bash
node Docs/Personagem/gerador/masculino.js
```

```bash
node Docs/Personagem/gerador/animacoes.js
```

```bash
node Docs/Personagem/gerador/ampliar.js "Docs/Personagem/animacoes/MCM running Right.png" 0,1,2,3
```

O `ampliar.js` grava `Prints/zoom_personagem.png` com os quadros pedidos ampliados 12× e uma
linha clara marcando o chão. Use sempre depois de mudar um desenho: na prévia normal os
defeitos de 1 pixel não aparecem.

Os dois geradores dependem de `Docs/Escolas/gerador/base.js` (lê e grava PNG).

## Como o desenho funciona

- **Uma letra = um pixel.** Cada desenho é uma lista de textos; `.` é vazio. As cores estão na
  tabela `COR` do `masculino.js` (cabelo `H h s o`, fita `R r`, pele `7 g k a 4`, olhos `n e E`,
  manto `W V v u`, dourado `Y y`, gola `c`, calça `P 0`, botas `L B b`). O `animacoes.js`
  acrescenta `p` (calça) e `D` (bota) mais escuras, para a perna do outro lado do corpo.
- **Modelo:** célula de 20×36, cabeça começando na linha 2 e sola na linha 33. É a mesma
  célula da jogadora (`Assets/Sprites/MCFem`), para as animações dela servirem de guia.
- **Animações:** célula de 32×40. O ponto (0,0) do modelo cai em (6,2) da célula (`OX`, `OY`),
  então o corpo fica no mesmo centro e o tamanho no jogo não muda. A folga serve para o rabo
  de cavalo esticado e para o corpo subir.
- **Peças:** o modelo é desmontado em cabeça, tronco, braços, pernas e rabo de cavalo. Cada
  quadro é remontado com `por(grade, peça, x, y)`, em coordenadas do modelo. A ordem das
  chamadas é a ordem das camadas (o que vem depois fica por cima).
- **Frente e costas:** `quadroFC(costas, opções)`. Opções: `sobe` (quanto o corpo sobe),
  `pernas` e `virado` (espelha as pernas), `be`/`bd` (braços: um número desloca o braço caído,
  uma lista é uma pose), `dx` (tronco balança para o lado), `cabeca` (cabeça desce = corpo
  inclinado), `rabo` (balanço do rabo de cavalo, só de costas), `mechas` (pontas abrem).
- **De lado:** `quadroLado(opções)`. Opções: `sobe`, `pernas` + `linha` (andar), `baixo`
  (desenho inteiro da faixa para baixo, usado na corrida), `braco`, `mao` (mão do outro braço),
  `atraso` (ponta do rabo de cavalo andando), `fase` (liga o rabo de cavalo da corrida, feito
  por conta em `raboCorrendo`), `inclina` (cabeça e peito à frente).
- **Esquerda** é sempre o espelho da direita (como nas folhas dela).
- **Conferências automáticas** (aparecem como `aviso:` ao rodar): as peças remontadas paradas
  têm de dar exatamente o modelo; e, de lado, as duas pernas têm de encostar no chão em algum
  quadro. Se rodar sem aviso, essas duas coisas estão certas.

## Como mudar uma animação que já existe

1. Ache o desenho no `animacoes.js` (por exemplo `CORRE_PISA_A`, `P_JOELHO`, `BR_DOBRA_F`) ou a
   lista de quadros (`andarFC`, `correrFC`, `andarLado`, `correrLado`).
2. Mude as letras. Todas as linhas de um desenho precisam ter o mesmo comprimento.
3. Rode `animacoes.js` e depois `ampliar.js` nos quadros mexidos; olhe o PNG ampliado.
4. Mande a prévia (`Prints/previa_masculino_andar_correr.gif` e `.png`) para aprovação.

Rodar o gerador **já regrava as folhas em `Assets`**. Se a mudança ainda não foi aprovada e as
folhas já estiverem em uso no jogo, desligue a chamada `noJogo(...)` enquanto testa.

## Como criar uma animação nova (parado respirando, dano, ferramentas…)

1. Veja a folha equivalente dela em `Assets/Sprites/MCFem` para saber quantos quadros e que
   pose (o `ampliar.js` aceita as folhas dela: passe `20` como largura da célula).
2. No `animacoes.js`, escreva uma função que devolve a lista de quadros, usando `quadroFC` e
   `quadroLado` com peças novas onde precisar.
3. Acrescente a animação no objeto `ANIM` (o nome vira o nome do arquivo: `MCM <nome> <vista>.png`).
   Hoje as folhas têm 4 quadros; para outro número, ajuste a largura da folha (`L * 4`) e o
   `.meta` gerado em `noJogo` (ele copia o recorte de 4 sprites da folha de andar dela).
4. Se a pose não couber em 32×40 (ataque, ferramentas), aumente a célula só para essa animação.

Tamanhos das folhas dela, para referência: andar 80×36 (4 quadros), parada 40×36 (2),
dano 100×36 (5), queda 560×46 (10 de 56), segurando item células de 20×46, ataque 576×96 (6),
machado/enxada/picareta 480×96 (5), regador 288×96 (3).

## O que já foi pedido e corrigido (não repetir os erros)

- **Ele tem de ser diferente da jogadora:** cabelo prateado com rabo de cavalo alto e fita
  vermelha, olhos verdes, manto vermelho com dourado. A primeira versão, derivada dela, foi recusada.
- **Cabelo:** nada de "capacete" quadrado; cúpula arredondada com mechas.
- **Corrida não pode ser "travada":** não basta deslocar o corpo do andar. O corpo sobe 2 px,
  balança para o lado, a cabeça inclina, os braços dobram e alternam.
- **De lado, as pernas apontam para onde o corpo vai.** A bota de apoio fica embaixo ou atrás
  do corpo inclinado, nunca com a outra levantada na frente de um corpo em pé.
- **Bota sempre com o formato do modelo** (salto atrás, bico à frente, sola reta). De frente,
  o pé não alarga para fora.
- **De lado, as duas pernas têm de pisar no chão**, uma de cada vez. Como as duas botas têm cor
  parecida, se a bota da frente estiver sempre no ar parece que uma perna nunca pisa.
- **Rabo de cavalo correndo:** grosso como o do modelo, não uma faixa fina.
- **Manto na corrida de lado:** desenhado quadro a quadro (abre para trás, o joelho empurra a
  frente). Um manto reto com perninhas embaixo foi recusado.

## Regras do projeto que valem aqui

- Mandar a prévia e esperar a aprovação antes de dar um desenho por pronto.
- Não fazer commit nem push sem o Diogo ou o Pedro pedirem.
- Arte em PPU 16, filtro Point, sem compressão. Luz de cima e da esquerda, contorno na cor
  escura do próprio objeto, estilo chinês/xianxia.

## Cuidados

- **Não apague os `.meta` de `Assets/Sprites/MCMasc` depois que o Unity usar os sprites.** O
  gerador só cria o `.meta` na primeira vez; se ele for apagado e recriado, o `guid` muda e
  todo clipe ou prefab que usa o sprite perde a referência.
- O `.meta` copia o da folha de andar dela e troca nome, `guid` e o tamanho do recorte. O Unity
  ainda não foi aberto para confirmar a importação.
- Ao editar o gerador por script de terminal, cuidado com barras invertidas (`\s`, `\d`, `\r`):
  elas podem se perder no caminho. Prefira editar o arquivo diretamente.

## As outras animações dele (`gerador/animacoes_acoes.js`, feitas em 14/11, aguardando aprovação)

O mesmo conjunto da jogadora, nenhuma a mais: parado (respirando), dano, queda, segurando item
(parado e andando), machado, enxada, picareta, regador, ataque e as poses de pesca.

```bash
node Docs/Personagem/gerador/animacoes_acoes.js
```

- Usa as peças do `animacoes.js` (que agora exporta tudo pelo `module.exports`; rodá-lo sozinho
  continua igual).
- **Mesmas folhas, recortes e pivôs dela**: cada folha `MCF …` de `Assets/Sprites/MCFem` ganha a
  `MCM …` de mesmo nome em `Assets/Sprites/MCMasc/<pasta>`. O `.meta` é a cópia do dela (guid novo,
  recorte aumentado quando a célula muda). Células dele: parado e dano 32×40, segurando 32×50,
  queda 56×46, ferramentas, regador e ataque 96×96 (as mesmas dela nesses três últimos casos).
- **Parado, dano, segurando e queda:** montados com as peças (olhos fechados de dor em
  `olhosFechados`, queda de frente afundando com `afundar`, de lado dobrando no quadril e
  deitando com `girar`).
- **Ferramentas, regador e ataque:** cada quadro é guiado pelo quadro dela (`quadroGuiado`): a
  faixa da testa dela diz onde fica o tronco, as mãos e a ferramenta dela são copiadas como
  estão, e os braços dele (`manga`) vão do ombro até a mão. Assim a ferramenta bate com a dela
  e o jogo (alvo, golpe) continua certo.
- **Poses de pesca:** os quadros do machado dele sem a ferramenta, em
  `Assets/Resources/Pesca/PosesMasc` (mesmos nomes e pivôs de `Resources/Pesca/Poses`).
- **Esquerda** = espelho da direita, só onde a dela existe (a respiração de lado só tem direita).
- Prévias: `Prints/previa_masculino_parado_dano_segurando.png`, `_queda.png`,
  `_ferramentas.png`, `_ataque.png` e `_pesca.png`.

## Como ele entra no jogo (skins)

O Animator, os clipes e o prefab continuam os dela. A `AparenciaJogador` (no `LateUpdate`)
troca cada quadro dela pelo par dele, conforme a skin escolhida na tela de criação
(`Interface/TelaCriarPersonagem.cs`, salva em `EstadoMundo.Atual.skin`). Os pares ficam em
`Assets/Resources/Skins/masculino.asset`, montado pelo menu **Ferramentas/Itens/Montar Skins do
Personagem** (`Assets/Scripts/Editor/ArteSkins.cs`): rodar de novo sempre que regerar as folhas.
No andar, o quadro k dela vira o (k+1)%4 dele (o passo dele começa um quadro adiante).

## O que falta

- Aprovação do Pedro das animações novas (prévias acima).
- Abrir o Unity, rodar Montar Skins do Personagem e testar um jogo novo com ele.
- A corrida desenhada dele não é usada: a jogadora não tem corrida própria (o jogo só acelera
  o andar pelo parâmetro `Ritmo`, em `Assets/Scripts/Editor/ArtePersonagem.cs`).
- A feminina de cabelo prateado só tem andar; escolhida, o jogo usa a arte atual da jogadora.

## Personagem feminina de cabelo prateado (prévia do Diogo, 14/11)

Versão feminina no mesmo conceito (cabelo prateado, rabo de cavalo alto com fita vermelha,
olhos de jade, manto carmesim com dourado). **É só prévia: nada dela está em `Assets`** e
ainda não foi aprovada para entrar no jogo.

| Arquivo | O que faz |
| --- | --- |
| `gerador/feminina.js` | Modelo parado: frente, costas e lado (20×36, o lado esquerdo é o espelho). Grava `Prints/previa_feminina.png`, ampliado 10× com a jogadora ao lado. |
| `gerador/feminina_animacoes.js` | Parada (2 quadros), andar e correr (4 quadros × frente, costas, lado). Grava `Prints/previa_feminina_animacoes.png` (folha) e `.gif` (as 7 animações lado a lado). |

Rodar na raiz do projeto, só com o Node (sem pacotes; não dependem do `base.js`):

```bash
node Docs/Personagem/gerador/feminina.js
```

```bash
node Docs/Personagem/gerador/feminina_animacoes.js
```

Como funciona:

- **Modelo:** três listas de 36 textos de 20 letras (`FRENTE`, `COSTAS`, `LADO`), uma letra por
  pixel, `.` vazio. As cores estão na tabela `NOVA` (cabelo `A B C D`, fita `R r`, pele
  `j k l t`, contornos `i m`, olhos `G g`, manto `O X Y Z`, dourado `u U`, túnica `p q w`,
  cinto e sapatos `n v`, jade `e`). O script recusa linha com tamanho errado ou letra sem cor.
- **Animações:** não são redesenhadas quadro a quadro. O `feminina_animacoes.js` lê o modelo do
  `feminina.js` e desloca partes: `levantarPerna` (frente/costas), `abaixar` (corpo afunda no
  apoio), `descerColunas` (braço), `moverBloco` (braço de lado, rabo de cavalo, inclinação).
  De lado, as pernas são desenhos próprios: `PERNAS_PASSO`, `PERNAS_CORRIDA`, `PERNAS_NO_AR`.
- **Para mudar:** o desenho dela → letras no `feminina.js`; um movimento → as funções
  `andarFrenteCostas`, `andarLado`, `parada` ou os desenhos de pernas; o ritmo → `ms` na lista
  `anim`. Depois rode os dois scripts e olhe o GIF.
- **Para criar outra personagem no mesmo molde:** copie o `feminina.js`, troque a paleta e as
  letras, e aponte o `feminina_animacoes.js` para a cópia (linha que lê `feminina.js`).

Limites conhecidos: a corrida de frente e de costas é quase o andar com a perna mais alta
(fraca); de lado o braço balança só 1 px. O jeito do Pedro para o masculino (peças remontadas
e desenhos próprios por quadro, em célula 32×40) dá resultado melhor: se ela for para o jogo,
vale refazer as animações dela nesse formato.

### Todas as animações dela (`gerador/feminina_acoes.js`, 14/11)

**Atualizado em 14/11 (noite), a pedido do Diogo, seguindo o Pedro:**
- **Machado, enxada, picareta, regador e espada** agora usam o método do `animacoes_acoes.js`: a folha da jogadora
  (`Assets/Sprites/MCFem`) guia cada quadro (faixa da cabeça = quanto o corpo desce/inclina; pele perto da ferramenta =
  mãos) e a ferramenta, o regador, a espada e os riscos brancos são copiados dela como estão. Função `quadroGuiado()`.
  As tabelas antigas (`golpe()`, `ESPADA`, `REGAR`, `FERR_PE`/`FERR_DIAG`/`FERR_FRENTE`) ficaram no arquivo, sem uso.
- **Correr** usa os desenhos da corrida do masculino (pernas `P_JOELHO`/`P_PISA`, manto e pernas de lado `CORRE_*`,
  braços `BRACO_SOCO`/`BR_DOBRA_*`), com as letras trocadas pelas dela em `DO_PEDRO`; o rabo de cavalo é o dela.

Gera **todas** as animações da personagem feminina, nas vistas frente (Down), lado (Right) e
costas (Up); a esquerda (Left) é o lado espelhado. Substitui o andar/correr do
`feminina_animacoes.js` (a corrida foi refeita com braços dobrados indo e vindo).

| Animação | Quadros | Célula (como a da jogadora) |
| --- | --- | --- |
| parada (`idle`), andar (`walking`) | 2, 4 | 24×46 |
| correr (`running`; célula larga por causa do rabo de cavalo esticado) | 4 | 48×46 |
| segurando item parada / andando (`holding idle`, `holding walking`) | 2, 4 | 24×46 |
| dano (`damage`: olhos fechados + piscar branco) | 5 | 24×46 |
| queda (`die`: pisca, encolhe, tomba e fica deitada) | 10 | 56×46 |
| machado, enxada, picareta (`axe`, `hoe`, `pick`) | 5 | 96×96 |
| regador (`watering`) | 3 | 96×96 |
| espada (`attack`) | 6 | 96×96 |

```bash
node Docs/Personagem/gerador/feminina_acoes.js
```

Saídas: `Docs/Personagem/feminina/FEM <animação> <Down|Right|Up|Left>.png` (48 folhas) e as
prévias `Prints/previa_feminina_movimento.gif|.png` e `Prints/previa_feminina_ferramentas.gif|.png`.
**Não grava nada em `Assets`**: só depois de aprovado, copiar as folhas e criar os `.meta`
(do jeito do `noJogo` do `animacoes.js`), clipes e Animator.

Como funciona (para mudar ou criar uma pose):

- O modelo do `feminina.js` vira peças: `cabeca` (com o cabelo), `tronco` sem braços, braços do
  modelo e pernas (`PECAS`). De lado, `LADO_SEM_BRACO` é o tronco que fica por baixo do braço.
- **Cada quadro é uma lista de números** passada para `quadro(vista, opções)`:
  `dy` (corpo sobe/desce), `cdx`/`cdy` (só a cabeça), `olhos: 'fechados'`, `pe`/`pd` (perna da
  esquerda/direita sobe, frente/costas), `pernas` (lado: desenho das linhas 29–33).
- **Cabelo que reage:** `rabo: graus` (lado: o rabo de cavalo é redesenhado numa curva para trás, `curvar()`;
  andar 3–7, golpes 10–30, correr 50–66), `abre: n` (frente: as mechas abrem n px), `balanco: n` (costas: o
  cabelo comprido vai n px para o lado, a ponta mais). `inclina: n` (lado): cabeça n px à frente e peito a metade.
- **Braço que balança (andar, frente/costas):** quem desce o braço caído é a função balancar, que repete a linha de cima da manga até
  o ombro e fecha a coluna ao lado da cintura; só deslocar a peça abre um buraco e o braço parece solto (corrigido em 17/12).
- **Braços:** `e`/`d` (frente/costas) ou `f`/`t` (lado: o de cá e o de lá). Um número desloca o
  braço do modelo; uma lista de pontos `[ombro, cotovelo, mão]` desenha o braço por código
  (`braco()`: manga com luz de cima/esquerda, punho dourado, mão). Use `OMBRO.e/d/f/t` como
  primeiro ponto. `maos: 'sobre'` põe as mangas atrás da cabeça e só as mãos por cima (braços
  erguidos); `maos: 'escondidas'` esconde as mãos também.
- **Ferramenta:** `ferr: { tipo, mao, dir, lado, curto }`; tipos `machado`, `enxada`, `picareta`, `espada`.
  Cada uma é desenhada pixel a pixel em duas posições (`FERR_PE` = ponta para cima, `FERR_DIAG` = diagonal);
  `dir` vai para a mais próxima das 8 direções e o desenho é girado de 90 em 90 graus (não deforma). Para mudar
  o desenho de uma ferramenta, edite as letras nessas duas tabelas. **Ao sul e ao norte** o golpe usa `frente: true`
  (tabela `FERR_FRENTE`: machado pelo fio, picareta pela ponta, enxada pela face, centradas no cabo) e o regador
  usa `REGADOR_FRENTE`/`REGADOR_COSTAS`. Ferramenta de perfil nessas vistas foi recusada: parece bater para o lado. Girar por conta em qualquer ângulo foi
  recusado (virava borrão). `atras: true` desenha atrás da cabeça. Regador:
  `regador: { mao, graus, agua }`. Rastro branco do golpe: `rastro: { cx, cy, r0, r1, a0, a1 }`
  (arco em volta de cx,cy; ângulos em graus, 0 = direita, −90 = cima; a1 é a ponta grossa).
- As tabelas de quadros são `ANDAR`, `CORRER`, `ERGUIDOS`, `golpe(tipo)`, `ESPADA`, `REGAR`,
  `queda()` e `dano()`; o ritmo de cada animação está em `ticks` (tiques de 50 ms) na lista `ANIM`.
- As pernas ficam presas ao corpo: `esticar()` continua a perna por baixo do manto quando o corpo sobe e
  `ar: true` (lado) faz as pernas subirem junto no pulo. Sem isso o corpo "solta" das pernas na corrida.
- Rodou, olhe o GIF. Para conferir pixel a pixel, amplie a folha em `Docs/Personagem/feminina`.
