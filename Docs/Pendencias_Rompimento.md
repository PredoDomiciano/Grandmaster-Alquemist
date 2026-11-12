# O que falta arrumar — rompimento de reino (teste de 09/11/2026)

Gerado com Ferramentas/Cultivo/Criar Rompimentos e testado de duas formas:
- **Ferramentas/Cultivo/Testar Rompimentos**: 181 ok, 0 falhas;
- **no jogo**: barreira, baú da arena 20, Fundação Celestial, pergaminhos, caldeirão e pílula suprema. O Console não teve nenhum erro.

Prints do teste: `Prints/teste_jogo_1…10.png`. A pasta Prints não vai para o git, então os prints só existem no PC do Diogo.

**Atualização 12/11/2026:** itens 1, 2, 3, 4 e 6 corrigidos.
- 1 a 3: `TemaUI.CaberNumaLinha` diminui a fonte até caber, e os textos do caldeirão terminam antes do botão Refinar.
- 4: a pílula refinada vai para a mão (`MinigameAlquimia`).
- 6: o `TimeManager` avisa o minuto depois de virar a hora.

O item 5 ficou como está. `Prints/teste_rompimento.txt` dá 221 ok, contando o conjunto 5.

## Interface (textos que se sobrepõem)

1. **Aviso na tela (`Interface/AvisoTela`)**: título longo quebra em duas linhas e cobre o texto de baixo.
   - Exemplo: "Pílula do Dragão Ancestral Inferior".
   - Correção: reduzir a fonte do título quando não couber (auto-size) ou aumentar a altura da placa.
2. **Janela do Rompimento (`Cultivo/JanelaRompimento.cs`)**: nomes longos quebram linha e encostam na linha da quantidade.
   - Exemplos: "Cristal do Coração da Terra", "Gema Espiritual de Baixo Grau".
   - Correção: auto-size no nome ou subir o nome e descer a quantidade.
3. **Caldeirão (`Alquimia/JanelaCaldeirao.cs`)**: nas receitas de avanço, a descrição ("Rompe para a … (fundação …)") e a linha de ingredientes passam por baixo do botão **Refinar**.
   - Correção: limitar a largura desses textos até o começo do botão.

## Jogo

4. **Barra sem seleção depois do refino**: depois que a pílula sai do caldeirão, nenhum espaço da barra fica selecionado. O clique não faz nada até apertar o número do espaço de novo.
5. **Apertar o número do espaço já selecionado tira a seleção.** Pode ser de propósito, mas confunde (parece que o item não funciona).
6. **Relógio mostrou "21:60"** em vez de 22:00 (arredondamento dos minutos). Provavelmente já existia antes.

## Ainda não testado no jogo (só no teste automático)

- Romper usando a pílula de avanço: precisa vencer o guardião do andar 40.
- Dormir → fechar → Continuar com a Fundação e as receitas aprendidas.
- O contador que garante o pergaminho supremo nos andares 16–19.

## Balanceamento

- O Escorpião Rei de Jade (andar 20, 2952 de vida) matou a jogadora na Condensação de Qi 9 em poucos segundos.
- Vale testar a luta de verdade com o equipamento esperado nesse ponto.
