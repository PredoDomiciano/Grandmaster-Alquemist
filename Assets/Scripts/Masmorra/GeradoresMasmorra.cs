using System.Collections.Generic;
using UnityEngine;

// Strategy: cada técnica de geração só decide quais células viram chão.
// Entrada, saída, validação e posicionamento de elementos são comuns a todas
// (ConstrutorAndar), o que deixa a comparação entre técnicas justa.
public interface IGeradorMasmorra
{
    string Nome { get; }
    void Escavar(MapaMasmorra mapa, System.Random rng, ParametrosAndar p);
}

public static class GeradoresMasmorra
{
    public static IGeradorMasmorra[] Todos()
    {
        return new IGeradorMasmorra[]
        {
            new GeradorCaminhadaAleatoria(),
            new GeradorAutomatoCelular(),
            new GeradorBSP(),
            new GeradorHibrido(),
        };
    }

    // Técnica escolhida para o jogo (ver comparação nos testes).
    public static IGeradorMasmorra Padrao()
    {
        return new GeradorHibrido();
    }
}

// ----------------------------------------------------------------------
// Caminhada aleatória: um "escavador" parte do centro e anda em direções
// sorteadas até abrir a fração desejada da grade. Pincel 2x2 para não
// gerar corredores de largura única.
// ----------------------------------------------------------------------
public class GeradorCaminhadaAleatoria : IGeradorMasmorra
{
    public string Nome => "CaminhadaAleatoria";

    private const float FracaoAlvo = 0.38f;

    private static readonly Vector2Int[] Direcoes =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
    };

    public void Escavar(MapaMasmorra mapa, System.Random rng, ParametrosAndar p)
    {
        int alvo = Mathf.RoundToInt(mapa.Largura * mapa.Altura * FracaoAlvo);
        int limitePassos = mapa.Largura * mapa.Altura * 20;

        var pos = new Vector2Int(mapa.Largura / 2, mapa.Altura / 2);
        int escavadas = 0;

        for (int passo = 0; passo < limitePassos && escavadas < alvo; passo++)
        {
            for (int dx = 0; dx <= 1; dx++)
            {
                for (int dy = 0; dy <= 1; dy++)
                {
                    if (!mapa.EhChao(pos.x + dx, pos.y + dy))
                    {
                        mapa.Escavar(pos.x + dx, pos.y + dy);
                        if (mapa.EhChao(pos.x + dx, pos.y + dy))
                        {
                            escavadas++;
                        }
                    }
                }
            }

            Vector2Int prox = pos + Direcoes[rng.Next(Direcoes.Length)];
            if (prox.x >= 1 && prox.y >= 1 && prox.x < mapa.Largura - 2 && prox.y < mapa.Altura - 2)
            {
                pos = prox;
            }
        }
    }
}

// ----------------------------------------------------------------------
// Autômato celular (Johnson; Yannakakis; Togelius, 2010): ruído inicial de
// rocha suavizado por regra de vizinhança. Formas orgânicas, mas pode
// deixar bolsões isolados — não há correção de conectividade aqui.
// ----------------------------------------------------------------------
public class GeradorAutomatoCelular : IGeradorMasmorra
{
    public string Nome => "AutomatoCelular";

    public void Escavar(MapaMasmorra mapa, System.Random rng, ParametrosAndar p)
    {
        AutomatoCelular.Aplicar(mapa, rng, 0.45f);
    }
}

public static class AutomatoCelular
{
    public static void Aplicar(MapaMasmorra mapa, System.Random rng, float chanceRocha)
    {
        int l = mapa.Largura;
        int a = mapa.Altura;

        for (int x = 1; x < l - 1; x++)
        {
            for (int y = 1; y < a - 1; y++)
            {
                mapa.Chao[x, y] = rng.NextDouble() >= chanceRocha;
            }
        }

        var novo = new bool[l, a];

        for (int iteracao = 0; iteracao < 6; iteracao++)
        {
            for (int x = 1; x < l - 1; x++)
            {
                for (int y = 1; y < a - 1; y++)
                {
                    int paredes1 = mapa.ParedesVizinhas8(x, y) + (mapa.Chao[x, y] ? 0 : 1);
                    bool parede = paredes1 >= 5;

                    // Nas primeiras passadas, preenche grandes vazios com pilares
                    // para o resultado não virar um salão único.
                    if (iteracao < 3 && !parede && ParedesNoRaio2(mapa, x, y) <= 2)
                    {
                        parede = true;
                    }

                    novo[x, y] = !parede;
                }
            }

            for (int x = 1; x < l - 1; x++)
            {
                for (int y = 1; y < a - 1; y++)
                {
                    mapa.Chao[x, y] = novo[x, y];
                }
            }
        }
    }

    private static int ParedesNoRaio2(MapaMasmorra mapa, int cx, int cy)
    {
        int paredes = 0;
        for (int x = cx - 2; x <= cx + 2; x++)
        {
            for (int y = cy - 2; y <= cy + 2; y++)
            {
                if (Mathf.Abs(x - cx) == 2 && Mathf.Abs(y - cy) == 2)
                {
                    continue;
                }
                if (!mapa.EhChao(x, y))
                {
                    paredes++;
                }
            }
        }
        return paredes;
    }
}

// ----------------------------------------------------------------------
// Particionamento binário do espaço: divide a área recursivamente, cria uma
// sala em cada folha e liga salas irmãs com corredores de largura 3.
// ----------------------------------------------------------------------
public class GeradorBSP : IGeradorMasmorra
{
    public string Nome => "BSP";

    private const int TamanhoMinimoFolha = 11;

    public void Escavar(MapaMasmorra mapa, System.Random rng, ParametrosAndar p)
    {
        var raiz = new RectInt(1, 1, mapa.Largura - 2, mapa.Altura - 2);
        Dividir(mapa, rng, raiz, 0);
    }

    // Retorna o centro de uma sala da subárvore, usado para ligar os irmãos.
    private Vector2Int Dividir(MapaMasmorra mapa, System.Random rng, RectInt area, int profundidade)
    {
        bool podeHorizontal = area.height >= TamanhoMinimoFolha * 2;
        bool podeVertical = area.width >= TamanhoMinimoFolha * 2;

        if ((!podeHorizontal && !podeVertical) || profundidade > 6)
        {
            return CriarSala(mapa, rng, area);
        }

        bool vertical = podeVertical && (!podeHorizontal || area.width > area.height || rng.NextDouble() < 0.5);
        RectInt a, b;

        if (vertical)
        {
            int corte = rng.Next(TamanhoMinimoFolha, area.width - TamanhoMinimoFolha + 1);
            a = new RectInt(area.x, area.y, corte, area.height);
            b = new RectInt(area.x + corte, area.y, area.width - corte, area.height);
        }
        else
        {
            int corte = rng.Next(TamanhoMinimoFolha, area.height - TamanhoMinimoFolha + 1);
            a = new RectInt(area.x, area.y, area.width, corte);
            b = new RectInt(area.x, area.y + corte, area.width, area.height - corte);
        }

        Vector2Int centroA = Dividir(mapa, rng, a, profundidade + 1);
        Vector2Int centroB = Dividir(mapa, rng, b, profundidade + 1);
        Tuneis.CorredorL(mapa, rng, centroA, centroB, 1);
        return rng.NextDouble() < 0.5 ? centroA : centroB;
    }

    private static Vector2Int CriarSala(MapaMasmorra mapa, System.Random rng, RectInt area)
    {
        int largura = rng.Next(5, Mathf.Max(6, area.width - 2));
        int altura = rng.Next(5, Mathf.Max(6, area.height - 2));
        int x = area.x + rng.Next(1, Mathf.Max(2, area.width - largura));
        int y = area.y + rng.Next(1, Mathf.Max(2, area.height - altura));

        for (int i = x; i < x + largura; i++)
        {
            for (int j = y; j < y + altura; j++)
            {
                mapa.Escavar(i, j);
            }
        }

        return new Vector2Int(x + largura / 2, y + altura / 2);
    }
}

// ----------------------------------------------------------------------
// Híbrido (técnica adotada): autômato celular para o formato orgânico,
// seguido de limpeza de bolsões pequenos, túneis ligando todas as regiões
// restantes e alargamento de passagens de largura única.
// ----------------------------------------------------------------------
public class GeradorHibrido : IGeradorMasmorra
{
    public string Nome => "Hibrido";

    private const int TamanhoMinimoRegiao = 30;

    public void Escavar(MapaMasmorra mapa, System.Random rng, ParametrosAndar p)
    {
        AutomatoCelular.Aplicar(mapa, rng, 0.47f);

        // 1. Bolsões muito pequenos viram rocha (não valem um túnel).
        List<List<Vector2Int>> regioes = AnalisadorMapa.Regioes(mapa);
        foreach (List<Vector2Int> regiao in regioes)
        {
            if (regiao.Count < TamanhoMinimoRegiao)
            {
                foreach (Vector2Int c in regiao)
                {
                    mapa.Chao[c.x, c.y] = false;
                }
            }
        }

        // 2. Liga cada região restante à principal pelo par de células mais próximo.
        regioes = AnalisadorMapa.Regioes(mapa);
        if (regioes.Count > 1)
        {
            regioes.Sort((a, b) => b.Count.CompareTo(a.Count));
            var conectado = new List<Vector2Int>(regioes[0]);

            for (int i = 1; i < regioes.Count; i++)
            {
                (Vector2Int de, Vector2Int para) = ParMaisProximo(regioes[i], conectado, rng);
                Tuneis.CorredorL(mapa, rng, de, para, 1);
                conectado.AddRange(regioes[i]);
            }
        }

        // 3. Alarga gargalos de 1 célula para o jogador não ficar preso.
        Tuneis.AlargarPassagensEstreitas(mapa);
    }

    private static (Vector2Int, Vector2Int) ParMaisProximo(List<Vector2Int> origem, List<Vector2Int> destino, System.Random rng)
    {
        // Amostragem para manter o custo baixo em mapas grandes.
        int passoO = Mathf.Max(1, origem.Count / 40);
        int passoD = Mathf.Max(1, destino.Count / 200);
        Vector2Int melhorA = origem[0];
        Vector2Int melhorB = destino[0];
        int melhor = int.MaxValue;

        for (int i = rng.Next(passoO); i < origem.Count; i += passoO)
        {
            for (int j = rng.Next(passoD); j < destino.Count; j += passoD)
            {
                int d = Mathf.Abs(origem[i].x - destino[j].x) + Mathf.Abs(origem[i].y - destino[j].y);
                if (d < melhor)
                {
                    melhor = d;
                    melhorA = origem[i];
                    melhorB = destino[j];
                }
            }
        }

        return (melhorA, melhorB);
    }
}

public static class Tuneis
{
    // Corredor em "L" com pincel quadrado (raio 1 = largura 3, raio 0 = largura 1).
    public static void CorredorL(MapaMasmorra mapa, System.Random rng, Vector2Int a, Vector2Int b, int raio)
    {
        bool horizontalPrimeiro = rng.NextDouble() < 0.5;
        Vector2Int canto = horizontalPrimeiro ? new Vector2Int(b.x, a.y) : new Vector2Int(a.x, b.y);
        Linha(mapa, a, canto, raio);
        Linha(mapa, canto, b, raio);
    }

    private static void Linha(MapaMasmorra mapa, Vector2Int a, Vector2Int b, int raio)
    {
        Vector2Int passo = new Vector2Int(System.Math.Sign(b.x - a.x), System.Math.Sign(b.y - a.y));
        Vector2Int p = a;
        mapa.EscavarQuadrado(p.x, p.y, raio);

        while (p != b)
        {
            p += passo;
            mapa.EscavarQuadrado(p.x, p.y, raio);
        }
    }

    public static void AlargarPassagensEstreitas(MapaMasmorra mapa)
    {
        for (int passada = 0; passada < 2; passada++)
        {
            for (int x = 1; x < mapa.Largura - 1; x++)
            {
                for (int y = 1; y < mapa.Altura - 1; y++)
                {
                    if (!mapa.Chao[x, y])
                    {
                        continue;
                    }

                    if (!mapa.EhChao(x - 1, y) && !mapa.EhChao(x + 1, y))
                    {
                        mapa.Escavar(x + 1, y);
                    }

                    if (!mapa.EhChao(x, y - 1) && !mapa.EhChao(x, y + 1))
                    {
                        mapa.Escavar(x, y + 1);
                    }
                }
            }
        }
    }
}
