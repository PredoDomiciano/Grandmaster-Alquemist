# Idiomas (Português e English)

O jogo é escrito em português. A versão em inglês não muda nenhum script nem prefab: o
`Tradutor` (Assets/Scripts/Idioma) confere, a cada quadro, os textos da tela (TextMeshPro) e troca
pela tradução do dicionário `Assets/Resources/Idiomas/en.txt`. O idioma é escolhido na aba
**Linguagem** das Opções (menu principal ou pausa) e fica guardado no PlayerPrefs (`cfg_idioma`).

## Como funciona a tradução de um texto (`Idioma.T`)

1. O texto inteiro está no dicionário → usa a tradução.
2. Um **molde** casa com ele: textos montados no código com `$"...{x}..."` viram moldes
   (`Dia {0}` casa com `Dia 6` e vira `Day 6`; o que entra no `{0}` é traduzido também, então
   `Você não possui sementes de {0}.` + `Arroz de Jade` vira `You don't have Jade Rice seeds.`).
3. Tem várias linhas → traduz linha por linha.
4. Pedaços de frase juntados com `+` no código (começam ou terminam com espaço) são trocados onde aparecem.

O que não estiver no dicionário fica como está (nomes próprios, números). O campo onde o jogador
digita (nome, fazenda) nunca é traduzido. Em português o Tradutor não faz nada.

## Arquivos

| Arquivo | O que é |
| --- | --- |
| `extrair.js` | Lê scripts (menos Editor), assets (itens, plantas, receitas, peixes...) e textos de prefabs/cenas → `textos_pt.json` |
| `montar.js` | Junta `textos_pt.json` + traduções → `Assets/Resources/Idiomas/en.txt` e `faltando.txt` |
| `en.tsv`, `en_2.tsv` ... | Traduções: `código|texto em inglês` (código = hash do texto em português; `\n` = quebra de linha; `=` = não traduzir) |
| `extra.tsv` | Traduções à mão `português|inglês`: palavras em maiúsculas do menu, placas do mundo, nomes-base das pílulas e moldes genéricos (`{0} Mutante` → `Mutant {0}`, `{0} Comum` → `Common {0}`, `Pergaminho: {0}` → `Scroll: {0}`) |
| `faltando.txt` | O que ainda não tem tradução (`código|texto em português`) |

## Depois de criar ou mudar textos no jogo

```
node Docs/Idiomas/extrair.js
node Docs/Idiomas/montar.js
```

Se `faltando.txt` não estiver vazio, traduza cada linha num `en_N.tsv` novo (mesmo código, texto em
inglês) e rode `montar.js` de novo. No Unity, o `en.txt` é relido ao abrir o jogo.

## Termos usados no inglês

reino = realm · camada = layer · rompimento = breakthrough · Fundação = Foundation ·
Condensação de Qi/Sangue = Qi/Blood Condensation · Transformação de Tendões = Tendon Transformation ·
Forjamento de Ossos = Bone Forging · Abertura de Meridianos = Meridian Opening · Houtian/Xiantian (iguais) ·
Pedras Espirituais = Spirit Stones · masmorra = dungeon · andar = floor · guardião = guardian ·
mochila = backpack · Escola do Corpo/da Espada/dos Cinco Elementos = School of the Body/Sword/Five Elements.
As falas em inglês são neutras quanto ao gênero (o português às vezes trata a personagem no feminino).
