# Bestiário da mina — andares 21 a 100

Desenhos e ataques **aprovados pelo Pedro em 10/11/2026**. Este é o material para implementar os bichos no Unity.

**Já no jogo (10/11/2026): faixa 21–30** — Golem de Jade, Lesma de Cristal e Tigre Branco (chefe do 30).
Arte em `Editor/ArteInimigosFaixa3.cs` (menu Ferramentas/Masmorra/Criar Inimigos), scripts `Enemy/InimigoGolem.cs`,
`InimigoLesma.cs`, `InimigoTigre.cs`, com `ProjetilMasmorra` (lascas e rocha em arco) e `ZonaMasmorra` (poça grudenta e
lâminas de vento). Prints do teste: `Prints/teste_golem_*.png`,
`teste_lesma.png`, `teste_tigre_*.png`; quadros: `Prints/previa_faixa3_quadros.png`.
**Faixa 31–40 também (10/11/2026)** — Louva-a-deus de Jade, Vespa Esmeralda e Tartaruga Negra da Montanha (guardiã do 40).
Arte em `Editor/ArteInimigosFaixa4.cs`, scripts `Enemy/InimigoLouvaDeus.cs`, `InimigoVespa.cs`, `InimigoTartaruga.cs` e o veneno
em `Enemy/VenenoMasmorra.cs`. Prints do teste:
`Prints/teste_louva_*.png`, `teste_vespa.png`, `teste_tartaruga_*.png`; quadros: `Prints/previa_faixa4_quadros.png`.
**Faixa 41–50 também (11/11/2026)** — Salamandra de Lava, Rato de Brasa e Taotie, a Fera Devoradora (chefe do 50).
Arte em `Editor/ArteInimigosFaixa5.cs`, scripts `Enemy/InimigoSalamandra.cs`, `InimigoRatoBrasa.cs`, `InimigoTaotie.cs`, a
queimadura em `Enemy/QueimaduraMasmorra.cs`, brasa/poça de lava em `ZonaMasmorra.Brasa` e o empurrão/puxão em `Player.Arrastar`.
Quadros: `Prints/previa_faixa5_quadros.png`.
Materiais aprovados pelo Pedro em 11/11: Escama de Salamandra (48), Cauda de Brasa (28) e Chifre do Taotie (520).
**Faixas 51–60 e 61–70 também (11/11/2026)** — Caranguejo de Obsidiana, Espírito de Chama e Pássaro Vermelhão (guardião do 60);
Sapo Venenoso, Aranha do Pântano e Centopeia Gigante (chefe do 70). Arte em `Editor/ArteInimigosFaixa6.cs` e `ArteInimigosFaixa7.cs`,
scripts `Enemy/InimigoCaranguejo.cs`, `InimigoEspiritoChama.cs`, `InimigoPassaroVermelhao.cs`, `InimigoSapo.cs`, `InimigoAranha.cs`,
`InimigoCentopeia.cs`. A carapaça do caranguejo usa o evento novo `EnemyHealth.OnBloqueado` (faísca + "0" quando o golpe é de frente).
Quadros: `Prints/previa_faixa6_quadros.png` e `previa_faixa7_quadros.png` (com os materiais, aprovados pelo Pedro em 11/11:
Pinça de Obsidiana 56, Centelha de Chama 32, Pena do Vermelhão 620, Pele de Sapo Venenoso 64, Seda do Pântano 38,
Mandíbula de Centopeia 720).
**Faixas 71–80, 81–90 e 91–100 também (11/11/2026)** — o bestiário inteiro está no jogo. Afogado do Pântano, Fogo-fátuo e
Serpente de Nove Cabeças (guardiã do 80); Raposa Ilusória, Pardal do Trovão e Qilin do Trovão (chefe do 90); Grou Celeste,
Jiangshi e Dragão Azul Celeste (guardião do 100). Arte em `Editor/ArteInimigosFaixa8.cs`, `ArteInimigosFaixa9.cs` e
`ArteInimigosFaixa10.cs`, scripts `Enemy/InimigoAfogado.cs`, `InimigoFogoFatuo.cs`, `InimigoSerpente.cs`, `InimigoRaposa.cs`,
`InimigoPardal.cs`, `InimigoQilin.cs`, `InimigoGrou.cs`, `InimigoJiangshi.cs` (+ `TalismaCaindo.cs`) e `InimigoDragao.cs`.
Novo na base: `InimigoBase.Atravessar(bool)` (o bicho passa através da jogadora: afogado submerso, galope do Qilin, voo do dragão).
As cópias da raposa e a pérola do dragão são objetos com `EnemyHealth.Invulneravel` + `OnBloqueado` (o golpe da espada as acerta).
Quadros: `Prints/previa_faixa8_quadros.png`, `previa_faixa9_quadros.png` e `previa_faixa10_quadros.png`, com os materiais
aprovados pelo Pedro em 11/11: Alga do Afogado 70, Essência de Fogo-fátuo 42, Presa da Serpente de Nove Cabeças 820,
Cauda da Raposa Ilusória 80, Pena do Trovão 46, Chifre do Qilin 950, Pena do Grou Celeste 90, Talismã Rasgado 52,
Escama do Dragão Azul 1500.
A tartaruga tingida e o Taotie tingido não são mais usados como guardiões (cada andar 10, 20 … 100 tem o seu).

## O que tem nesta pasta

| Pasta | Conteúdo |
|---|---|
| `sprites/` | 1 desenho de cada bicho em tamanho real (1×, PPU 16, fundo transparente, virado para a **direita**). Só o quadro parado; os quadros de animação ainda vão ser feitos no `Editor/ArteInimigos*.cs`. |
| `previas/bestiario_*.png` | Folhas com todos os bichos (mobs, chefes, guardiões). |
| `previas/ataques_*.png` | Folhas com os ataques, uma por bioma: mobs e chefe/guardião. Cada ataque tem 3 quadros: **aviso → golpe → depois**. |
| `ataques/` | Cada painel de ataque solto (`21a.png` = Golem, ataque A…). |
| `gerador/` | Scripts que desenharam tudo (Node.js + PowerShell). |

Para refazer as imagens:

```bash
cd Docs/Bestiario/gerador
node mobs.js
node ataques.js
powershell -File listas.ps1
powershell -File folhas_ataques.ps1
```

Os scripts fazem o seguinte:

- `mobs.js` redesenha os `sprites/`.
- `ataques.js` monta os painéis em `ataques/`.
- `listas.ps1` e `folhas_ataques.ps1` montam as folhas em `previas/`.

O `mobs.js` é a referência para o C#: cada bicho é uma função com `ell`, `poly`, `tubo` e `peca`, as mesmas ideias do `ArteInimigos.cs`. A paleta e as proporções podem ser copiadas de lá.

## Como cada andar usa os bichos

Segue o padrão que já existe em `GerenciadorMasmorra.CriarInimigos`:

- Cada faixa de 10 andares tem **1 bicho "sozinho"** (forte, aparece espalhado) e **1 "bando"** (fraco, em grupo).
- **Andares 10, 30, 50, 70 e 90**: arena com **chefe**, como o pangolim.
- **Andares 20, 40, 60, 80 e 100**: arena com **guardião do reino**, como o escorpião. Vencer o guardião libera o rompimento de reino.
- O bioma de cada faixa de 20 andares já existe (`BiomaMasmorra.cs`).

### Regra dos ataques

- **Mobs**: 2 ataques cada.
- **Chefes e guardiões**: 4 ataques cada, igual ao pangolim e ao escorpião:
  1. golpe de perto;
  2. especial 1, com aviso no chão;
  3. especial 2, com aviso no chão;
  4. **fúria**, que só começa **abaixo de 50% da vida**.
- **Todo ataque que machuca de longe tem aviso antes** (marca vermelha no chão, faixa ou cone), igual ao ferrão do escorpião.
  Usar `EfeitoMasmorra` (marca de aviso, anel, espinho) e o tempo de aviso de ~0,8 s do escorpião.
- Bichos que ficam imunes por um tempo usam `EnemyHealth.Invulneravel`, como o escorpião enterrado e o lobo em névoa.
- Cada bicho derruba um material vendável (`InimigoBase.extra`), como os de hoje. Nomes e preços no topo deste README e em `Vila/LojaUI.cs`.

---

## Mobs (2 ataques)

| Andares | Papel | Bicho | Sprite | Ataque A | Ataque B |
|---|---|---|---|---|---|
| 21–29 | sozinho | **Golem de Jade** | `21_golem_jade` 46×46 | **Soco Rachador**: marca uma faixa no chão, soca, e a rachadura de jade corre pela faixa | **Arremesso de Rocha**: marca onde vai cair, joga a rocha em arco |
| 21–29 | bando | **Lesma de Cristal** | `22_lesma_cristal` 28×20 | **Lascas de Cristal**: encolhe, cristais acendem, 3 lascas em leque | **Rastro Grudento**: o rastro deixa a jogadora lenta enquanto pisa nele |
| 31–39 | sozinho | **Louva-a-deus de Jade** | `31_louva_deus_jade` 34×40 | **Bote das Foices**: fica quase invisível (só os olhos brilham), salta e corta em X | **Corte Duplo**: de perto, dois cortes, o 2º mais forte |
| 31–39 | bando | **Vespa Esmeralda** | `32_vespa_esmeralda` 24×22 | **Mergulho Ferroada**: enxame em zigue-zague, uma mergulha; veneno leve (dano aos poucos) | **Roda do Enxame**: cercam girando e picam uma por vez até a jogadora sair da roda |
| 41–49 | sozinho | **Salamandra de Lava** | `41_salamandra_lava` 40×24 | **Bola de Fogo**: a garganta acende, cospe; o chão fica em brasa alguns segundos | **Rastro de Brasa**: dispara correndo e deixa brasa atrás |
| 41–49 | bando | **Rato de Brasa** | `42_rato_brasa` 24×18 | **Mordida Veloz**: bando corre em fila, um salta, morde e volta | **Estouro de Faíscas**: ao morrer pisca, marca o chão em volta e estoura |
| 51–59 | sozinho | **Caranguejo de Obsidiana** | `51_caranguejo_obsidiana` 40×28 | **Pinça Esmagadora**: anda de lado, marca à frente e esmaga | **Carapaça**: golpe de frente não dá dano; só de lado ou por trás |
| 51–59 | bando | **Espírito de Chama** | `52_espirito_chama` 22×28 | **Toque Ardente**: flutua atrás da jogadora; ao encostar ela pega fogo | **Explosão de Chama**: incha, marca um círculo e explode em anel de fogo |
| 61–69 | sozinho | **Sapo Venenoso** | `61_sapo_venenoso` 32×26 | **Língua Chicote**: marca linha fina, a língua estica e **puxa** a jogadora | **Cusparada Tóxica**: marca o chão, cospe em arco; vira poça tóxica |
| 61–69 | bando | **Aranha do Pântano** | `62_aranha_pantano` 30×22 | **Teia**: atira teia que prende um instante | **Salto Venenoso**: agacha, salta em arco, morde e envenena |
| 71–79 | sozinho | **Afogado do Pântano** | `71_afogado` 34×40 | **Mão da Lama**: afunda (invulnerável), bolhas e marca sob a jogadora, sai e agarra | **Unhas da Lama**: arranha de perto; a lama deixa lenta |
| 71–79 | bando | **Fogo-fátuo** | `72_fogo_fatuo` 18×22 | **Piscar**: some num brilho e reaparece colado na jogadora | **Dreno de Qi**: fio de luz que suga o Qi de uso e o deixa mais forte |
| 81–89 | sozinho | **Raposa Ilusória** | `81_raposa_ilusoria` 42×32 | **Ilusões**: cria 2 cópias; só a de olho brilhante é real (a falsa vira fumaça) | **Fogo-de-Raposa**: 3 chamas roxas giram e são lançadas; a última persegue |
| 81–89 | bando | **Pardal do Trovão** | `82_pardal_trovao` 22×20 | **Mergulho do Raio**: marca o chão, mergulha e um raio cai na marca | **Corrente de Faíscas**: dois pardais ligam uma corrente elétrica; cruzar dá choque |
| 91–99 | sozinho | **Grou Celeste** | `91_grou_celeste` 40×46 | **Penas-Lâmina**: plana e solta leque de penas (foge voando ao apanhar) | **Rajada de Asas**: empurra a jogadora para longe |
| 91–99 | bando | **Jiangshi** | `92_jiangshi` 26×40 | **Saltos em Linha**: marca uma reta e pula por ela | **Talismã**: acertar o rosto derruba o talismã; ele trava parado (hora de bater) |

## Chefes (andares 10, 30, 50, 70, 90): 4 ataques

| Andar | Bicho | Sprite | Perto | Especial 1 | Especial 2 | Fúria (<50%) |
|---|---|---|---|---|---|---|
| 10 | Pangolim Couraça-de-Bronze | já existe | Garrada | Rolamento Meteoro | Escamas Refletoras | Tremor de Couraça |
| 30 | **Tigre Branco** | `30_tigre_branco` 68×46 | **Garrada Dupla** | **Rugido**: cone marcado; quem estiver nele fica tonto 1 s | **Salto do Tigre**: marca onde cai, cai com as garras | **Investida do Vento Branco**: pelo azul, 3 faixas marcadas, atravessa a arena 3× e deixa lâminas de vento |
| 50 | **Taotie, a Fera Devoradora** | `50_taotie` 72×58 | **Mordida** (joga para trás) | **Inspirar Devorador**: puxa a jogadora para a boca; correr para trás resiste | **Cuspe de Lava**: 3 marcas → 3 bolas em arco → poças de lava | **Fome Insaciável**: devora as rochas da arena, cresce e solta anel de lava |
| 70 | **Centopeia Gigante** | `70_centopeia` 68×36 | **Mandíbulas** (veneno) | **Corrida em Curva**: caminho em S marcado, rastro de veneno | **Mergulho na Terra**: some (invulnerável), o chão racha sob a jogadora e ela sai de baixo | **Anel que Aperta**: corre em volta, fecha um anel com o corpo e aperta; pular para fora antes |
| 90 | **Qilin do Trovão** | `90_qilin_trovao` 70×58 | **Coice de Casco** (empurra) | **Galope nas Nuvens**: linha marcada, galopa no ar, raios ao longo da linha | **Chifre do Trovão**: o chifre acende, 3 pontos marcados, raios | **Tempestade**: céu escurece, raios marcados seguem os passos da jogadora |

## Guardiões dos reinos (andares 20, 40, 60, 80, 100): 4 ataques

| Andar | Bicho | Sprite | Perto | Especial 1 | Especial 2 | Fúria (<50%) |
|---|---|---|---|---|---|---|
| 20 | Escorpião Rei de Jade | já existe | Pinçadas | Ferrão | Toca Subterrânea | Espinhos de Jade |
| 40 | **Tartaruga Negra da Montanha** | `40_tartaruga_negra` 68×56 | **Bote da Serpente**: a serpente da cauda morde quem estiver atrás | **Casco Fechado**: de frente não leva dano, só na parte de trás do casco | **Pisão da Montanha**: onda em anel, pedras de jade brotam | **Casco Pião**: gira pela arena e espalha lascas de jade |
| 60 | **Pássaro Vermelhão** | `60_passaro_vermelhao` 68×60 | **Bicada de Fogo** (queima) | **Chuva de Penas de Fogo**: vários pontos marcados viram fogo | **Rasante Flamejante**: faixa marcada, deixa linha de fogo | **Renascer das Cinzas** (uma vez): vira cinzas, explode em anel de fogo e volta com parte da vida |
| 80 | **Serpente de Nove Cabeças** | `80_serpente_nove_cabecas` 78×66 | **Botes** de duas cabeças (veneno) | **Sopro Tóxico**: cone marcado, névoa que soma toxina | **Chuva de Veneno**: 4 marcas → poças tóxicas | **Nove Botes**: 9 linhas em leque, uma cabeça por vez; achar o vão |
| 100 | **Dragão Azul Celeste** | `100_dragao_azul` 86×68 | **Garra e Mordida** (faísca) | **Sopro de Trovão**: faixa larga marcada | **Voo entre as Nuvens**: some, sombra grande marca a queda, onda ao cair | **Pérola do Dragão**: a pérola cura o dragão e raios cercam a arena; acertar a pérola a racha e o dragão fica tonto |

---

## Sugestão de ordem para implementar

1. ~~Faixa 21–30: Golem, Lesma e Tigre Branco.~~ Feito (o andar 30 já usa o tigre).
2. ~~Faixa 31–40: Louva-a-deus, Vespa e Tartaruga Negra.~~ Feito (o andar 40 já usa a tartaruga).
3. ~~Faixa 41–50: Salamandra, Rato de Brasa e Taotie.~~ Feito (o andar 50 já usa o Taotie).
4. ~~Faixa 51–60: Caranguejo, Espírito de Chama e Pássaro Vermelhão.~~ Feito (o andar 60 já usa o pássaro).
5. ~~Faixa 61–70: Sapo, Aranha do Pântano e Centopeia Gigante.~~ Feito (o andar 70 já usa a centopeia).
6. ~~Faixas 71–80, 81–90 e 91–100.~~ Feito (80 serpente, 90 Qilin, 100 dragão). O bestiário 21–100 está completo.

Mudar só os bichos **não altera** o gerador de mapa nem os números dos testes do TG.

---

## Como continuar (andares 51+)

Passo a passo de uma faixa de 10 andares, no mesmo jeito que foram feitas a 31–40 e a 41–50. O melhor modelo para copiar é a
faixa 41–50: `Editor/ArteInimigosFaixa5.cs` (arte) + `Enemy/InimigoSalamandra.cs`, `InimigoRatoBrasa.cs` e `InimigoTaotie.cs`
(comportamento). A faixa 51–60 usa fogo de novo (Espírito de Chama, Pássaro Vermelhão): a queimadura e a brasa já existem.

### 1. Arte e prefabs

- Criar `Editor/ArteInimigosFaixa6.cs` como `partial class ArteInimigos` (copiar o cabeçalho da Faixa5) com um método
  `CriarFaixa6(...)` que desenha os quadros e monta os prefabs com `Montar`, `CaixaDeAcerto`, `Quadros` e `SalvarPrefab`.
  O desenho usa a classe `Desenho` (em `ArteInimigosFaixa3.cs`: `Ell`, `Poly`, `Tubo`, `Peca`, `Contorno`, `Sombra`...),
  copiando paleta e formas do `gerador/mobs.js` deste bicho.
- Chamar `CriarFaixa6(...)` em `Editor/ArteInimigos.cs`, logo depois de `CriarFaixa5(...)`.
- Rodar **Ferramentas/Masmorra/Criar Inimigos**. Ele grava os prefabs em `Resources/Inimigos/<Nome>.prefab`, os sprites em
  `Sprites/Inimigos/<Nome>/` e já atualiza o Registro de Itens no fim.
- Gotcha: não chamar uma variável de cor de `V` (esconde o método `V(x, y)` do desenho).

### 2. Comportamento

- `Enemy/Inimigo<Nome>.cs` herdando de `InimigoBase`. Tudo acontece no `Pensar()` com uma máquina de estados (`enum Estado`)
  e um `timer`. Coisas que a base já dá: `Tocar(quadros, fps)`, `Olhar`, `VelocidadeDesejada`, `DirecaoJogador`,
  `DistanciaJogador`, `PosicaoJogador`, `AcertarJogador(ponto, raio, dano)`, `corBase`, `vida` (com `vida.Invulneravel`).
- Avisos no chão: `EfeitoMasmorra.Marca`, `Anel`, `Faixa`, `Cone`, `Brotar` (aviso de ~0,5–0,9 s antes de todo golpe de longe).
- Projéteis: `ProjetilMasmorra.Reto` / em arco. Poças e lâminas: `ZonaMasmorra`.
- Efeitos na jogadora que já existem: `VenenoMasmorra.Aplicar(danoPorTique, segundos)`,
  `QueimaduraMasmorra.Aplicar(danoPorTique, segundos)`, `Player.Lentidao(fator, s)`, `Player.Atordoar(s)` e
  `Player.Arrastar(velocidade, s)` (empurrão/puxão; ela resiste andando para o outro lado). Chão que queima:
  `ZonaMasmorra.Brasa(pos, sprite, material, duração, danoPorTique, raioX, raioY)`.
- Bicho que faz algo ao morrer (estouro do rato): `override AoMorrer()`, chamar `base.AoMorrer()`, `StopAllCoroutines()`
  (cancela o tombo) e começar a própria rotina, que no fim dá `Destroy(gameObject)`.
- `Tocar` compara o array: quadro único guardado num campo (`fechada`, `erguida`...), não `new[] { sprite }` a cada frame.

### 3. Pôr no jogo — `Masmorra/GerenciadorMasmorra.cs`

- **Mobs** (`CriarInimigos`): os nomes ficam em dois vetores, `sozinhos` e `bandos` (um por faixa de 10 andares), e
  `int faixa = Mathf.Clamp(..., 0, 9)` vai até a faixa 91–100. Uma faixa nova (2ª mina) = subir o `9` e pôr o nome do prefab
  novo no fim de cada vetor. O nome é o do prefab em `Resources/Inimigos`. **Bando no máximo 4** (os ids do bando usam
  `IdMorcegos + id * 4 + n`).
- **Chefes e guardiões** (`CriarGuardiao`): todos os andares 10–100 já têm bicho próprio; o `ChefeMasmorra.Transformar`
  (tingir um bicho antigo) só sobra para andares além do 100. Para um guardião novo: carregar o prefab novo (`Resources.Load<GameObject>("Inimigos/...")`), pôr na
  escolha do `prefab` antes da tartaruga e acrescentar um `else if (... prefab == novo) ChefeMasmorra.MostrarBarra(...)` antes
  do `else` do `Transformar` (o Pássaro no 60 e a Centopeia no 70 são os exemplos prontos).

### 4. Material vendável

- `Editor/ArteMineriosFaixas.cs`, `MateriaisDosBichos`: uma linha `{ "<NomeDoPrefab>", ItemMaterial("Asset", "arquivo",
  "Nome no jogo", IconeX()) }` com um ícone desenhado por código. No `CriarFaixaN`, ligar ao bicho com
  `script.extra = materiais["<Chave>"]; script.chanceExtra = 0.5f;` (ver `ArteInimigosFaixa4.cs`, linhas do `cl.extra`).
- Preço em `Vila/LojaUI.cs`, `Precos` (pelo nome do asset).
- **Nome, ícone e preço passam pela aprovação do Pedro** (mandar prévia antes). Os materiais dos bichos 71–100 foram aprovados em 11/11 (ver o topo).

### 5. Efeitos prontos para os andares 51–100 (feitos e testados em 11/11)

Todos já estão no jogo e todos já têm bicho que os usa. Desenhos novos em `Enemy/ArteEfeitos.cs`, feitos em memória:
`Teia`, `BolaTeia`, `PocaToxica` e `Raio`.

| Efeito | Quem usa | Como chamar |
|---|---|---|
| Queimadura | Espírito de Chama, Pássaro Vermelhão | `QueimaduraMasmorra.Aplicar(danoPorTique, s)` e `ZonaMasmorra.Brasa(...)` |
| Puxar / empurrar | Língua do Sapo, Rajada de Asas do Grou, Coice do Qilin | `Player.Arrastar(velocidade, s)` |
| **Prender** (teia) | Aranha do Pântano | `ProjetilMasmorra.Reto(de, dir, vel, alcance, ArteEfeitos.BolaTeia, null, dano, 0.45f, () => TeiaMasmorra.Prender(2f))`. Ela fica parada com a teia nos pés e ainda pode atacar. Apertar direções diferentes solta mais rápido (0,15 s por troca). O `aoAcertar` do `Reto` serve para qualquer projétil com efeito. |
| **Dreno de Qi** | Fogo-fátuo | `DrenoQiMasmorra.Sugar(transform, desvio, qiPorSegundo, s, alcance, n => { /* fica mais forte com n */ })`. Desenha um fio de luz com pontinhos indo da jogadora ao bicho. Para sozinho se acabar o tempo, se ela se afastar além do alcance ou se o bicho morrer (`Parar()` corta antes). Usa `PlayerHealth.DrenarQi`. |
| **Poça tóxica** | Cusparada do Sapo, Chuva de Veneno da Serpente | `ZonaMasmorra.PocaToxica(pos, duração, venenoPorTique, toxinaPorSegundo)`. Envenena e soma toxina em quem pisa. |
| **Névoa tóxica** | Sopro Tóxico da Serpente | `ZonaMasmorra.NevoaToxica(pos, duração, toxinaPorSegundo, raio)`. É a mesma nuvem do pântano; só soma toxina. |
| **Toxina** (geral) | Bioma 61–80 e os dois acima | `ToxinaMasmorra.Somar(quanto)`. A partir do Forjamento de Ossos (reino 4) só soma metade. Mostra o aviso "Ar tóxico" no máximo a cada 2 min. As névoas do bioma Pântano já somam 1,5/s (`NevoaToxica`, posta pelo `GerenciadorMasmorra`). |
| **Raio** | Pardal do Trovão, Qilin, Dragão Azul | `RaioMasmorra.Cair(pos, aviso, dano, raio, tontura)`: marca azul → raio do céu → dano e tontura curta. |
| **Corrente elétrica** | Corrente de Faíscas (2 pardais) | `RaioMasmorra.Corrente(transformA, transformB, s, dano)`: fio em ziguezague entre os dois. Encostar em qualquer parte dela dá choque, no máximo 1 a cada 0,8 s. `Parar()` desliga. |

### 6. Testar

- No Play: F10 → TPs → "Masmorra: andar 1" → "Próximo guardião" até o andar do chefe, ou "Descer" para os mobs.
- Nos testes da faixa 31–40, um script de Editor temporário com atalhos ajudou (vida ×6 com
  `PlayerHealth.AplicarBonusCultivo(6, 1, 1, true)`, levar a jogadora até o bicho, chefe a 45% para ver a fúria). Apagar depois.
- Dano de referência: andar 31, Corte Duplo do louva 48 + 72; andar 40, golpes da tartaruga ~100 (vida da jogadora 600).
  Andar 41: mordida do rato 29, estouro do rato 44, bola de fogo e corrida da salamandra 63, brasa 8 por tique (0,5 s).
  Andar 50 (Taotie, 8944 de vida): Cuspe 89 + poça 11/tique, Mordida 107, dentada do Inspirar 116, rocha do Devorar 44,
  anel de lava 142 + queimadura. Parada com 600 de vida, a jogadora morre em ~25 s para os ratos, ~13 s para a salamandra
  e ~15 s para o Taotie. Prints: `Prints/teste_salamandra.png`, `teste_rato_estouro.png`, `teste_taotie_ataques.png`,
  `teste_taotie_furia.png`.
- Efeitos novos, testados em 11/11:
  - Teia: prende ~2 s.
  - Dreno: 20 Qi/s levou 80 em 4 s.
  - Raio: 30 de dano + tontura.
  - Corrente: 20 a cada 0,8 s enquanto encosta.
  - Poça tóxica: veneno 6 por tique + toxina 1/s.
  - Névoa do pântano no andar 61: toxina 1,5/s.
  - Prints: `Prints/teste_teia.png`, `teste_dreno.png`, `teste_raio.png`, `teste_corrente.png`, `teste_toxina.png`, `teste_nevoa_pantano.png`.
- Faixas 51–70, testadas em 11/11 (vida da jogadora 4000, para aguentar parada):
  - Andar 51: pinça do caranguejo 104 a cada ~2,2 s (de frente, a espada mostra faísca e "0"); toque do espírito 35,
    queimadura 4/tique, explosão 56.
  - Andar 60 (Pássaro, ~12100 de vida): bicada 109, queimadura/brasa 11/tique (antes 22, matava rápido demais);
    Renascer a 45%: cinzas, explosão e volta com +25% (5458 → 8481).
  - Andar 61: língua do sapo 87 (puxa), cusparada + poça com veneno 9/tique; mordida da aranha 46 + veneno 7/tique, teia prende.
  - Andar 70 (Centopeia): saída do mergulho 208, anel que aperta 260 + veneno 20/tique, veneno comum 13/tique.
    Parada com 4000 de vida, a jogadora morreu em ~70 s.
  - Prints: `Prints/teste_caranguejo_*.png`, `teste_passaro_*.png`, `teste_sapo_*.png`, `teste_aranha_*.png`, `teste_centopeia_*.png`.
- Faixas 71–100, testadas em 11/11 (vida da jogadora 4000):
  - Andar 71: unha do afogado 106 (+ lentidão); piscar do fogo-fátuo 53, que vira 70 depois de sugar Qi.
  - Andar 80 (Serpente): botes 117 + veneno 12/tique, sopro 131 + névoa tóxica, chuva de veneno com 4 poças;
    Nove Botes a 45%: leque de 9 faixas com um vão, 190 por cabeça.
  - Andar 81: mergulho do pardal 59, corrente de dois pardais 41 (varre por cima dela); chamas da raposa 94 (a que persegue 118).
  - Andar 90 (Qilin, 22192 de vida): coice/chifre 162–178; Tempestade a 45%: sala escurece e cai um raio de 146 nos pés
    dela a cada 0,45 s (andando dá para fugir).
  - Andar 91: pouso do jiangshi 74; golpe de frente arranca o talismã e ele trava 3 s; penas do grou 92.
  - Andar 100 (Dragão, 27048 de vida): garra 187, sopro 280, queda do voo 299; pérola a 45%: raios de 150, cura 1,5%/s;
    3 golpes na pérola a racham e o dragão fica tonto 3 s. Corrigido: a cura o levava acima de 50% e desligava a fúria.
  - Prints: `Prints/teste_afogado_fatuo.png`, `teste_fatuo_dreno.png`, `teste_serpente_*.png`, `teste_pardal_corrente.png`,
    `teste_raposa_ilusoes.png`, `teste_qilin*.png`, `teste_jiangshi*.png`, `teste_grou.png`, `teste_dragao*.png`.
- Ao terminar: atualizar o topo deste README e a seção Inimigos do `CLAUDE.md`.
