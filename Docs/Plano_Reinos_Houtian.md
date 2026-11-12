# Plano — tudo o que os reinos do Houtian liberam (1 a 5) + o que falta na masmorra 1–100

Plano aprovado pelo Diogo em 11/11/2026. Implementado em 12/11/2026. A seção "Estado da implementação" diz o que foi testado e o que falta.

## Contexto

Já estão prontos os 5 reinos do Houtian, o rompimento por minério + planta e o bestiário 1–100.
Falta o que cada reino **libera**:
- rega por Qi;
- adubo e mutantes;
- ferramentas espirituais, obsidiana e troncos antigos;
- efeito da toxina;
- canalizadores de Qi.

Hoje o reino só aumenta números.

A auditoria da masmorra encontrou estes buracos:
- A faixa 81–100 não dá nada de rompimento (sementes, receita suprema, minério supremo), porque a `TabelaRompimento` só ia do reino 2 ao 5.
- O andar 100 termina num baú genérico.
- A lava e as poças do pântano são só enfeite.
- O Céu Estrelado não tem trovão.
- A toxina não tem consequência.
- Há pendências do rompimento.

**Decisões do Diogo (11/11):**
- Fica **só o conjunto 5**; o Xiantian e a tribulação ficam para depois das bancas.
- As **sementes espirituais** só crescem com água de Qi.
- A **mutante** tem uma variante própria por cultura.
- As **ferramentas** têm **5 níveis por minério**; o nível 3 é o espiritual.

O gerador e o `ConstrutorAndar` não mudam: as salas de obsidiana são esculpidas depois, no
`GerenciadorMasmorra`. Assim os testes de 1000 gerações do TG continuam valendo.

---

## Estado da implementação (12/11, fim do dia)

Tudo implementado e compilado sem erros. Os menus foram rodados:
- Criar Rompimentos;
- Criar Itens dos Reinos;
- Colocar Troncos Antigos;
- Atualizar Registro;
- Testar Rompimentos: 221 ok, 0 falhas.

| Parte | Estado |
|---|---|
| Reino 1: rega por Qi + espirituais | **Feito e testado**: com Qi, o marcador mostra 3×3 azul e o Qi cai 6 |
| Reino 2: adubo + mutantes | **Feito e testado**: 18 mutantes em `Items/Mutantes`. Em 4 rodadas de 30 plantas adubadas, saíram 2, 9, 2 e 4 mutantes; colheita mutante, preço ×4 e `Mutantes.Contar` conferidos. A aura não aparecia no meio da plantação: corrigido (planta rosada + aura na frente) |
| Reino 3: ferramentas, aba Criar, obsidiana, troncos | **Feito e testado**. Sala de obsidiana no andar 41: picareta fraca → aviso; nível 4 no reino 3 → "falta Qi"; nível 3 quebra em 6 golpes; o baú abre. Tronco antigo: machado 2 não corta, machado 4 no reino 3 não corta, machado 3 corta em 10 golpes e solta 3–5 Madeira Antiga; fica cortado no save |
| Reino 4: toxina | **Feito e testado**: 70 no reino 2 não perde vida; 80 perde; 80 no reino 4 não perde; 92 perde. Gota "80%" e aviso "Intoxicada" na HUD |
| Reino 5: canalizador | **Feito e testado**: amanhece com o 5×5 todo com Qi e a carga baixa 1; bateria +7; 50 de Qi +1. Achado e corrigido: regava um 5×5 deslocado 1 célula para cima e para a direita (15 de 25 células) — agora usa `PlayerActionArea.CelulaDesenhadaEm` |
| Masmorra: conjunto 5, fim do 100 | **Feito e testado**: andar 100 com aviso "Auge do Houtian" e o baú dá o Núcleo do Trovão Celeste |
| Perigos e visual dos biomas | **Feito e testado**: lava do 42 queima (50 focos), poças do 62 envenenam e somam toxina (66 poças), raios caem no Céu Estrelado (82) |
| Save (dormir → Continuar) | **Testado**: mutantes, adubo, carga do canalizador, Qi no solo e tronco cortado voltam depois de `SalvarNoDisco` → `CarregarDoDisco` → recarregar a fazenda |
| Testes de 1000 gerações do TG | **Testado** (`TestesMasmorra/2026-11-12_07-34-16` e `_07-34-57`): todas as colunas são iguais às de 06/11, menos tempo e memória (o PC estava mais ocupado). Os números do artigo continuam valendo |
| Loja vendendo sementes | **Feita e testada**: vender 15 sementes deu 60 pedras, comprar 1 baixou para 58, 3 páginas (`Prints/teste_loja_*.png`). Ginseng e Lingzhi repetidos (o 1º rompimento usa as plantas básicas): corrigido |
| Pendências do rompimento, F10 | **Feito** (`Docs/Pendencias_Rompimento.md`; página Reinos no F10) |
| Docs | **Feito** (CLAUDE.md, Reinos_ProximaEtapa.md) |

**Arte para o Pedro aprovar:** `Prints/previa_reinos.png` (ferramentas, tronco, obsidiana, canalizador, bateria, mutantes).

**Testes de 12/11:** tudo passou com o `Editor/TesteReinosAoVivo.cs` (menu Ferramentas/Testes; resultado em
`Prints/teste_reinos_vivo.txt`): fazenda 26/26, toxina 5/5, lava 4/4, pântano 4/4, céu 2/2, andar 100 4/4.
Prints: `Prints/teste_fazenda_adubo_canalizador.png`, `teste_fazenda_tronco_save.png`, `teste_mutantes_aura.png`,
`teste_toxina_intoxicada.png`, `teste_biomas_perigos.png`, `teste_andar100.png`.
Também corrigidos: o kit fazenda do F10 dava sementes que não eram espirituais (agora usa o 2º rompimento).

---

## Reino 1 — Rega por Qi + sementes espirituais
- `Player/Tools/PlayerWateringCan.cs`:
  - Se `Cultivo.Cultivador` e Qi ≥ 6, o regador rega **3×3** em volta da célula alvo, gasta 6 Qi (`PlayerHealth.UseQi`) e marca as células como **molhadas com Qi**.
  - Sem Qi, rega 1 célula com água comum.
- `Farming/FarmManager.cs`:
  - `HashSet<Vector3Int> celulasComQi`, `TryWaterCell(cell, comQi)` e `IsCellQi(cell)`; as marcas são limpas ao secar.
  - Brilho azul por cima, num Tilemap "Solo Qi" criado em tempo de execução (não mexe na cena).
  - Evento `FarmManager.OnAmanheceu`, usado pelo canalizador.
- `Farming/CropData.cs` ganha `bool espiritual`. No `Crop.ProcessNewDay`, a planta espiritual só conta o dia se a célula teve Qi. Ao regar uma espiritual com água comum, aparece uma dica.
- O editor marca `espiritual = true` nas plantas do rompimento (no `ArteRompimento`).
- `Player/MarcadorAlvo.cs`: com o regador na mão e Qi suficiente, o marcador desenha o 3×3 em azul.
- Save (`EstadoMundo.CelulaSalva`): + `bool qi`.

## Reino 2 — Essência de Sangue como adubo + plantas mutantes
- `Farming/Adubo.cs` (estático): `EhAdubo(item)` reconhece "Essencia de Sangue".
- `Player/UsarItemDaMao.cs`: com o adubo na mão sobre uma planta e `Cultivo.Reino >= 2`, gasta 1 e chama `Crop.Adubar()`. Com reino menor, aparece um aviso.
- `Crop.Adubar()`:
  - +1 em `wateredGrowthDays` e `UpdateGrowthStage`.
  - 1 vez por planta por dia (`adubadaHoje`, zera no `ProcessNewDay`); marca `adubada`.
- **Mutação**: no dia em que a planta adubada amadurece, tem **15%** de chance de virar mutante. A mutante ganha uma aura vermelha e roxa pulsando.
- `CropData` ganha `ItemData colheitaMutante`. Em `FarmManager.TryHarvest`, a mutante dá a colheita mutante.
- Usos da mutante:
  - **Loja**: vale ×4 o preço da comum.
  - **Caldeirão**: substitui a planta comum; cada mutante usada dá +15 de pureza inicial (máx. 30) no `MinigameAlquimia`. As mutantes são gastas primeiro.
  - **Rompimento**: conta como a planta comum, mas é gasta por último.
- Save (`PlantaSalva`): + `adubada` e `mutante`.
- **Arte**: 18 colheitas mutantes, uma por cultura (`Editor/ArteMutantes.cs`, menu Ferramentas/Itens/Criar Mutantes).
  - Cada uma parte da colheita comum: cor desviada, veios vermelhos, brilho, mesmo volume em 3/4 e contorno escuro.
  - Antes, gerar a prévia `Prints/previa_mutantes.png` para o **Pedro aprovar uma por uma**.

## Reino 3 — Ferramentas por minério (5 níveis), obsidiana e troncos antigos

**Ferramentas**
- `Inventory/ItemFerramenta.cs`: + `int nivel` (0 = inicial) e `int reinoExigido`.
- `Player/Tools/PlayerAxe.cs` e `PlayerPickaxe.cs`:
  - O golpe vira `TakeHit(1 + nivel)`.
  - Ajudante `FerramentaNaMao.Nivel()` lê o `InventoryManager.SelectedItem`.
  - Com nível ≥ 3 e `Cultivo.Reino < reinoExigido`, o golpe sai como nível 0 e aparece o aviso "falta Qi para empunhar".

| Nível | Machado e picareta de | Custo (aba Criar) | Exige |
|---|---|---|---|
| 1 | Cobre Azul | 10 Cobre Azul + 4 Carvão + 6 Madeira | — |
| 2 | Ferro Estelar | 10 Ferro Estelar + 2 Gema Médio + 8 Madeira + ferramenta nível 1 | — |
| 3 **Espiritual** | Prata Lunar | 10 Prata Lunar + 2 Gema Alto + 8 Madeira + nível 2 | reino 3 |
| 4 | Ouro Espiritual | 10 Ouro Espiritual + 2 Gema Superior + 4 Madeira Antiga + nível 3 | reino 4 |
| 5 | Meteorito Celeste | 10 Meteorito + 2 Gema Celestial + 6 Madeira Antiga + nível 4 | reino 5 |

- Os assets ficam em `Assets/Items/Ferramentas/`. Não podem ir para `Resources/Ferramentas`: tudo dessa pasta entra na barra no começo.
- Criar uma ferramenta **troca a anterior no mesmo espaço da barra**.
- Conferir que, ao carregar um save, o `InventoryManager.Start` não devolve o machado básico por cima do novo.
- `Inventory/PaginaCriar.cs`:
  - **páginas** (setas, 4 receitas por página, como na `JanelaCaldeirao`);
  - receitas com vários itens, incluindo a ferramenta anterior;
  - receitas bloqueadas aparecem em cinza, com "Exige reino X".
- **Dureza dos minérios**: o `MinerioMasmorra` passa a levar 3 + (faixa − 1) golpes. Com a ferramenta da faixa, cai em 1 ou 2 golpes.

**Obsidiana (andares 41–60; 25% de chance nos andares 61–100)**
- Passo novo em `GerenciadorMasmorra`, logo depois de `ConstrutorAndar.Gerar` e antes de pintar:
  - acha uma parede encostada no chão, com um bloco 5×5 de rocha maciça atrás;
  - esculpe uma salinha 3×3 no `MapaMasmorra`;
  - põe o bloco de obsidiana na entrada e um **baú selado** dentro.
  - Arenas não ganham sala.
- `Masmorra/ObsidianaSelada.cs`:
  - leva 6 golpes e só aceita picareta nível ≥ 3;
  - com picareta pior, solta faísca, mostra "0" e o aviso "precisa de picareta espiritual";
  - racha em 3 estágios.
- **Baú selado**: 2 sorteios de suprimento, 6–10 minérios da faixa e chance de pergaminho em dobro. Não fica salvo, como o resto do andar.

**Troncos antigos (fazenda e floresta)**
- `Breakable Objects/TroncoAntigo.cs` (herda `TreeObject`):
  - precisa de machado nível ≥ 3 e leva 10 golpes;
  - solta 3–5 **Madeira Antiga** (item novo, vende por 30);
  - com machado fraco, mostra o aviso e não tira vida.
- O tronco volta **7 dias** depois de cortado. Save: `EstadoMundo.troncosCortados` (id + dia), aplicado ao carregar a cena.
- Menu **Ferramentas/Fazenda/Colocar Troncos Antigos**:
  - põe 3 troncos na MainFarm e 4 na Floresta, em lugares livres fixos;
  - salva só essas cenas e **não** roda os geradores de cena inteira.

**Arte (com prévia para o Pedro)**
- 10 ícones de ferramenta.
- Bloco de obsidiana: 16×32, 3 estágios.
- Tronco antigo em 3/4: 32×32.
- Madeira Antiga.
- Prévia em `Prints/previa_ferramentas_obsidiana.png`.

## Reino 4 — Resistência aos andares tóxicos
- Já pronto:
  - a toxina vem pela metade no reino 4 (`ToxinaMasmorra.cs`);
  - a **Pílula Purificadora** (`ArteCaldeirao.cs`). O `Docs/Reinos_ProximaEtapa.md` diz que ela falta, o que está errado: corrigir.
- **A toxina passa a ter consequência** (`Player/PlayerHealth.cs`):
  - com toxina ≥ 75 ("Intoxicada"), a jogadora perde 1 de vida a cada 2 s pelo `PerderVida`;
  - nesse estado, a estamina recupera pela metade;
  - no reino 4, o limiar sobe para 90;
  - aparece um aviso ao cruzar o limiar.
- HUD (`Interface/HudNova.cs`): gota verde com a % de toxina ao lado das barras, só quando a toxina for maior que 0.

## Reino 5 — Canalizadores de Qi + Bateria de Qi
- **Canalizador de Qi**: `ItemMovel` com `foraDeCasa`, criado como o caldeirão em `ArteCaldeirao.CriarCaldeirao`. O componente é o `Farming/CanalizadorQi.cs : MovelUsavel`.
- Guarda **carga** em dias, até 14.
- Toda manhã (`FarmManager.OnAmanheceu`), se tiver carga, rega com Qi o **5×5** em volta e gasta 1 de carga.
- **E** perto dele:
  - com Bateria de Qi na mochila, gasta 1 bateria (+7 dias);
  - sem bateria, passa 50 de Qi da jogadora por +1 dia.
- O brilho azul mostra a carga. Ao posicionar, aparece a área 5×5.
- Custos na aba Criar (exigem o reino 5):

  | Item | Custo |
  |---|---|
  | Canalizador | 6 Ouro Espiritual + 2 Jade de Qi (`Bloco_Jade`) + 4 Madeira Antiga |
  | **Bateria de Qi** | 1 Gema de Grau Superior + 2 Jade de Qi |
- Save: `MovelSalvo.carga`.
- Arte (com prévia): pilar de jade com cristal azul no topo; a bateria é um cristal em moldura de ouro.

---

## Masmorra — o que falta (1–100)

1. **Conjunto 5 na faixa 81–100** (`Editor/ArteRompimento.cs`: reino 6). Em `PremiosRompimento.cs`, os andares 96–99 e as arenas 90/100 passam a funcionar sozinhos.
   - Plantas: Pêssego da Longevidade, Ameixa do Céu Anterior, Flor da Origem Primordial e Fruto do Dao Primordial.
   - Minérios: Meteorito Celeste, Cristal de Relâmpago e Gema Celestial, mais o **Núcleo do Trovão Celeste** (supremo novo).
   - 16 pílulas de avanço do reino 6, que ficam "guardadas para o Xiantian".
2. **Fim do andar 100**:
   - o baú do dragão dá o Núcleo do Trovão Celeste + 35% de semente suprema;
   - `AvisoTela` "Auge do Houtian — a montanha se cala";
   - o `PerguntarDescer` do 100 diz "fim da 1ª mina";
   - o Mestre (`Vila/DicasMestre.cs`) ganha uma fala sobre o Xiantian e a tribulação.
3. **Perigos dos biomas** (`GerenciadorMasmorra.ColocarEnfeite`):
   - a lava da Obsidiana vira `ZonaMasmorra` de brasa;
   - as poças do Pântano viram `PocaToxica`;
   - no Céu Estrelado cai um `RaioMasmorra.Cair` perto da jogadora a cada 9–14 s, fora das arenas.
4. **Visual dos biomas**: baú, lanterna e luz com a paleta do bioma (`BiomaMasmorra`); `DetalheTopo` ganha o caso da Obsidiana.
5. **Pendências do rompimento**:
   - textos que se sobrepõem: título do `AvisoTela`, nomes na `JanelaRompimento` e linhas sob o botão Refinar;
   - a barra perde o item selecionado depois do refino;
   - testar o rompimento com pílula, o ciclo de save e o contador do pergaminho supremo.
6. **F10** (`Interface/MenuAtalhos.cs`):
   - "Kit fazenda": Essência ×10, sementes espirituais e baterias;
   - "Kit ferramentas": níveis 1–5 e minérios;
   - TP "Sala de obsidiana", no andar 41.

## Loja vendendo sementes — `Vila/LojaUI.cs`
- Aba nova **Comprar**, paginada, no mesmo kit `TemaUI`.
- Vende:
  - as 5 sementes básicas, sempre;
  - as sementes baixas e médias de cada faixa já alcançada (`PersistenciaMasmorra.andarMaisFundo`).
- Preços:

  | Semente | Preço |
  |---|---|
  | Básica | metade do preço da colheita |
  | Baixa da faixa k | 20·2^(k−1) |
  | Média | ×2,5 |
- A compra usa `Dinheiro.Gastar` + `AddItem` e avisa se a mochila estiver cheia.

## Save — `Salvamento/EstadoMundo.cs`
Tudo opcional, para que um save antigo carregue com o padrão:
- `CelulaSalva.qi`
- `PlantaSalva.adubada` e `PlantaSalva.mutante`
- `MovelSalvo.carga`
- `troncosCortados`

## Ordem de execução
As bancas começam em 17/11.
1. Reino 1 — código escrito.
2. Reino 2 — código escrito.
3. Reino 3: ferramentas + páginas da aba Criar.
4. Obsidiana.
5. Troncos antigos.
6. Reino 4: toxina.
7. Reino 5: canalizador (faltam os assets e as receitas).
8. Masmorra: conjunto 5 (código escrito) + fim do 100.
9. Perigos dos biomas.
10. Loja.
11. Pendências + F10.
12. **Arte com prévias para o Pedro**: mutantes, ferramentas, obsidiana/tronco, canalizador e conjunto 5.
13. `CLAUDE.md` + `Docs/Reinos_ProximaEtapa.md`.

## Verificação (no Unity)

1. **Compilação**: compilar sem erros, rodar os menus novos e depois **Atualizar Registro de Itens**.
2. **Reino 1**:
   - Com Qi, o regador molha 3×3 e o Qi baixa 6; sem Qi, molha 1 célula.
   - Uma espiritual com água comum não cresce; com água de Qi, cresce.
3. **Reino 2**:
   - Adubar adianta a planta 1 dia.
   - Para testar a mutação, forçar 100% de chance.
   - A loja paga ×4 pela mutante, e o caldeirão aceita a mutante no lugar da comum.
4. **Reino 3**:
   - A ferramenta de cobre minera com menos golpes.
   - Sala de obsidiana no andar 41: a picareta nível 2 dá "0"; a espiritual quebra.
   - O tronco antigo só cai com o machado espiritual e não volta ao trocar de cena.
5. **Reino 4**:
   - Com toxina a 75%, a jogadora começa a perder vida; no reino 4, só a partir de 90%.
   - A Purificadora limpa a toxina.
6. **Reino 5**: dormir; o 5×5 amanhece molhado com Qi e a carga baixa 1.
7. **Masmorra**:
   - Andares 81–99 dão as sementes do conjunto 5.
   - Andar 100 dá o Núcleo e mostra o aviso do auge.
   - Raios, lava e poças machucam.
8. **Loja**: comprar sementes e conferir que o dinheiro baixa certo.
9. **Save**: dormir → fechar → Continuar. O Qi no solo, o adubo, a mutante, a carga e os troncos têm que voltar.
10. **Gerador**: rodar **Ferramentas/Masmorra/1** (1000 gerações); os números do gerador têm que continuar iguais.

## Fica para depois das bancas
- Rompimento para o Xiantian (reino 6), com a tribulação de 5 fases.
- 2ª mina.
- Pílula da Reforja.
- Treino do Caminho da Espada.
