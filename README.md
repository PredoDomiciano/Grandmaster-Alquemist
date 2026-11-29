# Grandmaster Alchemist

Jogo 2D top-down de fazenda e cultivo marcial (xianxia), feito em **Unity 6** como Trabalho
de Graduação na Fatec São José do Rio Preto.

![Unity](https://img.shields.io/badge/Unity-6000.5.0f1-000000?logo=unity&logoColor=white)
![C#](https://img.shields.io/badge/C%23-.NET-512BD4?logo=dotnet&logoColor=white)
![URP 2D](https://img.shields.io/badge/URP-2D-222222)
![Plataforma](https://img.shields.io/badge/Plataforma-Windows-0078D6?logo=windows&logoColor=white)

A jogadora cuida da fazenda, planta ervas espirituais, aprende a cultivar o Qi e desce
uma masmorra gerada proceduralmente para romper os cinco reinos do Houtian.

## O núcleo do TG: geração procedural de masmorra

A masmorra tem 100 andares, e **cada entrada gera o andar de novo** com uma semente nova:
mapa, minérios, baús e inimigos. O trabalho compara quatro técnicas de geração, todas
atrás de uma mesma interface (padrão Strategy, `Assets/Scripts/Masmorra/GeradoresMasmorra`):

| Técnica | Válidos na 1ª tentativa | Tempo médio |
|---|---:|---:|
| Caminhada aleatória | 100% | 4,7 ms |
| Autômato celular | 83,6% | 13,9 ms |
| BSP (partição binária do espaço) | 100% | 4,3 ms |
| **Híbrido** (a que vai no jogo) | **100%** | 13,5 ms |

<sub>1000 gerações por técnica, rodadas pelo menu `Ferramentas/Masmorra` (`Assets/Scripts/Editor/TestesMasmorra.cs`).
Os CSVs, os mapas e o equipamento de cada rodada ficam em [`TestesMasmorra/`](TestesMasmorra/).</sub>

<p align="center">
  <img src="TestesMasmorra/2026-11-12_07-34-16/mapa_Hibrido.png" alt="Andar gerado pela técnica híbrida" width="480"><br>
  <sub>Um andar do gerador híbrido: entrada em azul, saída em vermelho, minérios em verde, inimigos em roxo, baús em laranja e luzes em amarelo.</sub>
</p>

Além da validade, cada rodada mede área, distância entre entrada e saída, becos sem saída,
largura dos corredores e memória. A técnica híbrida foi escolhida por manter 100% de mapas
válidos com área de combate e bifurcações garantidas.

## Sistemas do jogo

- **Fazenda:** preparar o solo, plantar, regar e colher, com chuva e relógio do dia.
- **Cultivo:** 5 reinos com 9 camadas cada. Para romper um reino é preciso a barra cheia e
  o guardião do andar vencido. O minério e a planta usados no rompimento ficam gravados
  para sempre na fundação da personagem.
- **Escolas marciais:** Corpo, Espada e Cinco Elementos, com 5 técnicas cada (Z X C V B),
  liberadas pelos reinos.
- **Masmorra:** 5 biomas (Caverna, Veios de Jade, Obsidiana, Pântano Tóxico, Céu Estrelado),
  com perigos próprios, guardiões a cada 10 andares e checkpoints a cada 5.
- **Alquimia:** caldeirão com minigame de temperatura; a pureza decide a qualidade da pílula.
- **Pesca:** 8 peixes por cena e horário, com minigame de captura.
- **Vila:** 8 moradores com rotina por hora (máquina de estados), falas que reagem ao
  contexto e segredos liberados com dias de conversa.
- **Criação de personagem**, 3 skins, tutorial contextual e versão em **inglês**.
- **Save** em JSON: o mundo é salvo ao dormir, e a masmorra é salva o tempo todo.

A arte em pixel art que faltava foi desenhada **por código**: scripts de Editor (`Arte*.cs`)
e geradores em Node.js (`Docs/Personagem/gerador/`) produzem tiles, personagens e animações.

## Como abrir

1. Instale o **Unity 6000.5.0f1** pelo Unity Hub.
2. Clone o repositório e abra a pasta no Hub (*Add project from disk*).
3. Abra a cena `Assets/Scenes/MainMenu` e aperte Play.

Para gerar o executável de Windows, use o menu **Ferramentas → Build → Gerar .exe (Windows)**.

Durante os testes, o **F10** abre o menu de atalhos: teleportes, kits, descer andares e
ligar ou desligar o tutorial.

## Estrutura

```
Assets/Scripts/      272 scripts C#, uma pasta por sistema
  Cultivo/ Escolas/ Masmorra/ Farming/ Alquimia/ Pesca/ Vila/ ...
  Editor/            geradores de cena e de arte, testes automatizados ao vivo
Docs/                planejamento, bestiário, idiomas e os geradores de arte em Node.js
TestesMasmorra/      resultados das baterias de 1000 gerações
```

O [`CLAUDE.md`](CLAUDE.md) é o mapa técnico detalhado: onde fica cada sistema, os testes e
as armadilhas conhecidas.

## Fluxo de trabalho

O push direto na `main` é bloqueado. O trabalho acontece na branch `attgame` e entra na
`main` por pull request.

## Autores

- **Pedro Domiciano** ([@PredoDomiciano](https://github.com/PredoDomiciano))
- **Diogo Teodoro** ([@Dong0s](https://github.com/Dong0s))

Orientação: Profa. Luciene Cavalcanti, Fatec São José do Rio Preto.
