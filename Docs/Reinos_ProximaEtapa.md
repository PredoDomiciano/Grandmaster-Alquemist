# Reinos do Houtian — próxima etapa

Decidido por Pedro e Diogo em 09/11/2026. **É assim que a próxima etapa tem que ser.**

## O que já está feito (etapa atual)

- 5 reinos do Houtian (Condensação de Qi → Abertura de Meridianos), 9 camadas cada, 1 reino a cada 20 andares da mina. A 1ª mina (100 andares) termina no auge do Houtian.
- Rompimento com 1 minério + 1 planta da faixa, crus ou numa pílula de avanço. 4 categorias (baixa, média, alta, suprema). O resultado fica gravado para sempre na Fundação.
- Receitas de avanço: a baixa vem do Mestre, a média e a alta vêm de pergaminhos da faixa, e a suprema cai nos andares 16–19 de cada faixa. O minério supremo sai garantido no baú da arena 20/40/60/80.
- Código: `Cultivo/Cultivo.cs`, `Cultivo/Fundacao.cs`, `Cultivo/TabelaRompimento.cs`, `Cultivo/JanelaRompimento.cs`, `Alquimia/ItemPilulaAvanco.cs`, `Alquimia/ItemPergaminho.cs`, `Alquimia/ReceitasConhecidas.cs`, `Masmorra/PremiosRompimento.cs`, `Editor/ArteRompimento.cs`.

## O que cada reino libera

**Feito em 12/11/2026** (tudo da tabela abaixo, mais loja, perigos dos biomas e conjunto 5). Detalhes, decisões e o que falta testar: `Docs/Plano_Reinos_Houtian.md`.

Cada reino libera uma mecânica que serve para a faixa seguinte da mina ou para a fazenda. O código confere no momento do uso (`Cultivo.Reino >= N`).

| Reino (entra no andar) | Libera | Onde aparece |
|---|---|---|
| 1 Condensação de Qi (tomo, andar 5+) | **Rega por Qi**: o regador gasta Qi de uso e rega 3×3. Sementes espirituais. | Fazenda (`ToolManager`, regador) |
| 2 Condensação de Sangue (andar 20) | **Essência de Sangue como adubo** (a planta pula 1 dia) e **plantas mutantes** (chance de a colheita sair rara) | Fazenda (`FarmManager`) |
| 3 Transformação de Tendões (andar 40) | **Machado e picareta espirituais**: quebram **obsidiana** (paredes que fecham salas com baús, andares 41–60) e **troncos antigos** (madeira rara na fazenda e na floresta). Feitos na aba Criar com o minério da faixa. | Mina 41–60, floresta |
| 4 Forjamento de Ossos (andar 60) | **Resistência aos andares tóxicos**: a faixa 61–80 tem névoa tóxica que soma toxina. O reino 4 corta isso pela metade e a Pílula Purificadora completa. | Mina 61–80 (bioma tóxico) |
| 5 Abertura de Meridianos (andar 80) | **Canalizadores de Qi** (aspersores): regam sozinhos ao redor e gastam uma bateria de Qi | Fazenda |

## Também fazem parte da próxima etapa

- **5 biomas, 1 por faixa de 20 andares**: feitos em 10/11/2026 (`Masmorra/BiomaMasmorra.cs`): caverna (1–20), veios de jade (21–40), obsidiana (41–60), pântano tóxico (61–80) e céu estrelado e trovão (81–100). Paleta e enfeites. Desde 11/11/2026 a névoa do pântano soma toxina (`Enemy/NevoaToxica.cs` + `ToxinaMasmorra`), e o reino 4 já corta isso pela metade. A Pílula Purificadora já existe (`Editor/ArteCaldeirao.cs`, limpa 15/25/35/50 conforme a qualidade). Desde 12/11/2026 a lava e as poças machucam (`Masmorra/PerigoBioma.cs`) e o Céu Estrelado tem raios. O tamanho dos andares (`ParametrosAndar`) não mudou.
- **Bestiário 21–100** e guardiões próprios nos andares 30–100. Para 21–29: Lesma de Cristal e Golem de Jade. No andar 30: Tigre Branco.
- **Ferramentas melhores por minério** (feito em 12/11/2026, 5 níveis): picareta e machado de Ferro Estelar, Prata Lunar etc., feitos com o minério da faixa + madeira, que quebram mais rápido. A ferramenta espiritual do reino 3 é a versão especial.
- **Rompimento para o Xiantian** no andar 100, com o conjunto 5. Plantas: Pêssego da Longevidade, Ameixa do Céu Anterior, Flor da Origem Primordial e Fruto do Dao Primordial. Minérios: Meteorito Celeste, Cristal de Relâmpago, Gema Celestial e Núcleo do Trovão Celeste. A receita suprema cai nos andares 96–99. Esse rompimento tem a **tribulação** de 5 fases, e do Xiantian em diante todo avanço de reino tem tribulação. Hoje o nível 45 trava com "Auge do Houtian" (`Cultivo.NoMaximo`).
- **2ª mina** (reinos do Xiantian) e a **Pílula da Reforja da Fundação** no reino 8 (Forjamento da Fundação). Ela deixa refazer uma entrada da `Fundacao` feita com materiais misturados ou fracos.
- **Loja** vendendo as sementes baixas e médias de cada faixa (`LojaUI`, aba Comprar): feito em 12/11/2026.
- O conjunto 5 (plantas, minérios, Núcleo do Trovão Celeste e 16 pílulas) já cai na faixa 81–100 desde 12/11/2026; falta só o rompimento em si (tribulação).

## Regras que não mudam

- Minério → Vida e Estamina; planta → Qi. Fatores: baixa ×1,05, média ×1,12, alta ×1,22, suprema ×1,35. Dois supremos = Fundação Celestial (+8% em tudo).
- Os crus podem misturar categorias, mas a fundação fica travada até a Reforja. A pílula só aceita ingredientes da mesma categoria e dá Poder (dano) +3/6/12/20% × qualidade (0,5 / 1 / 1,25 / 1,5).
- Receitas supremas não explodem.
