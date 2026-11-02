using System.Collections.Generic;
using UnityEngine;

// Métricas de um andar, usadas tanto na validação durante o jogo quanto
// nos testes automatizados (exportadas em CSV).
public class MetricasMapa
{
    public int Area;
    public float AreaPct;
    public int Regioes;
    public float MaiorRegiaoPct;
    public int Distancia;          // passos (BFS) entre entrada e saída; -1 = sem caminho
    public int Becos;              // pontas de galeria (sem saída), fora a própria saída
    public int GargalosNoCaminho;  // células de largura 1 no caminho entrada → saída
    public int MaiorEspacoAberto;  // lado do maior quadrado totalmente livre

    public bool Valido;
    public string MotivoInvalido = "";

    // Lista de conformidade do level design (documento de game design).
    public bool TemAreaDeCombate => MaiorEspacoAberto >= 5;
    public bool TemBifurcacao => Becos >= 1;
    public bool SemLarguraUnicaNoCaminho => GargalosNoCaminho == 0;
    public bool Conforme => TemAreaDeCombate && TemBifurcacao && SemLarguraUnicaNoCaminho;
}

public static class AnalisadorMapa
{
    private static readonly Vector2Int[] Vizinhos4 =
    {
        Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right,
    };

    // Regiões conectadas de chão (busca em largura, vizinhança de 4).
    public static List<List<Vector2Int>> Regioes(MapaMasmorra mapa)
    {
        var visitado = new bool[mapa.Largura, mapa.Altura];
        var regioes = new List<List<Vector2Int>>();
        var fila = new Queue<Vector2Int>();

        for (int x = 0; x < mapa.Largura; x++)
        {
            for (int y = 0; y < mapa.Altura; y++)
            {
                if (!mapa.Chao[x, y] || visitado[x, y])
                {
                    continue;
                }

                var regiao = new List<Vector2Int>();
                visitado[x, y] = true;
                fila.Enqueue(new Vector2Int(x, y));

                while (fila.Count > 0)
                {
                    Vector2Int c = fila.Dequeue();
                    regiao.Add(c);

                    foreach (Vector2Int d in Vizinhos4)
                    {
                        Vector2Int n = c + d;
                        if (mapa.EhChao(n) && !visitado[n.x, n.y])
                        {
                            visitado[n.x, n.y] = true;
                            fila.Enqueue(n);
                        }
                    }
                }

                regioes.Add(regiao);
            }
        }

        return regioes;
    }

    // Distância em passos de "origem" até cada célula (-1 = inalcançável).
    public static int[,] Distancias(MapaMasmorra mapa, Vector2Int origem)
    {
        var dist = new int[mapa.Largura, mapa.Altura];
        for (int x = 0; x < mapa.Largura; x++)
        {
            for (int y = 0; y < mapa.Altura; y++)
            {
                dist[x, y] = -1;
            }
        }

        if (!mapa.EhChao(origem))
        {
            return dist;
        }

        var fila = new Queue<Vector2Int>();
        dist[origem.x, origem.y] = 0;
        fila.Enqueue(origem);

        while (fila.Count > 0)
        {
            Vector2Int c = fila.Dequeue();
            foreach (Vector2Int d in Vizinhos4)
            {
                Vector2Int n = c + d;
                if (mapa.EhChao(n) && dist[n.x, n.y] < 0)
                {
                    dist[n.x, n.y] = dist[c.x, c.y] + 1;
                    fila.Enqueue(n);
                }
            }
        }

        return dist;
    }

    public static Vector2Int MaisDistante(MapaMasmorra mapa, int[,] dist)
    {
        Vector2Int melhor = new Vector2Int(-1, -1);
        int maior = -1;
        for (int x = 0; x < mapa.Largura; x++)
        {
            for (int y = 0; y < mapa.Altura; y++)
            {
                if (dist[x, y] > maior)
                {
                    maior = dist[x, y];
                    melhor = new Vector2Int(x, y);
                }
            }
        }
        return melhor;
    }

    public static MetricasMapa Analisar(MapaMasmorra mapa, ParametrosAndar p)
    {
        var m = new MetricasMapa();
        m.Area = mapa.ContarChao();
        m.AreaPct = m.Area / (float)(mapa.Largura * mapa.Altura);

        List<List<Vector2Int>> regioes = Regioes(mapa);
        m.Regioes = regioes.Count;
        int maior = 0;
        foreach (List<Vector2Int> r in regioes)
        {
            maior = Mathf.Max(maior, r.Count);
        }
        m.MaiorRegiaoPct = m.Area > 0 ? maior / (float)m.Area : 0f;

        int[,] distEntrada = Distancias(mapa, mapa.Entrada);
        m.Distancia = mapa.EhChao(mapa.Saida) ? distEntrada[mapa.Saida.x, mapa.Saida.y] : -1;
        m.Becos = ContarBecos(mapa, distEntrada);
        m.GargalosNoCaminho = m.Distancia > 0 ? ContarGargalos(mapa, distEntrada) : 0;
        m.MaiorEspacoAberto = MaiorQuadradoLivre(mapa);

        // Critérios de validade, na ordem em que são verificados.
        if (m.AreaPct < p.AreaMinimaPct)
        {
            m.MotivoInvalido = "area_insuficiente";
        }
        else if (m.Distancia < 0)
        {
            m.MotivoInvalido = "sem_caminho";
        }
        else if (m.MaiorRegiaoPct < p.MaiorRegiaoMinimaPct)
        {
            m.MotivoInvalido = "regioes_isoladas";
        }
        else if (m.Distancia < p.DistanciaMinima)
        {
            m.MotivoInvalido = "entrada_saida_proximas";
        }

        m.Valido = m.MotivoInvalido.Length == 0;
        return m;
    }

    // Beco = ponta de galeria: célula cuja distância à entrada é máxima na
    // vizinhança (o caminho termina ali). Pontas muito próximas contam uma vez.
    private static int ContarBecos(MapaMasmorra mapa, int[,] dist)
    {
        var pontas = new List<Vector2Int>();

        for (int x = 1; x < mapa.Largura - 1; x++)
        {
            for (int y = 1; y < mapa.Altura - 1; y++)
            {
                int d = dist[x, y];
                if (d < 5)
                {
                    continue;
                }

                bool maximo = true;
                for (int dx = -1; dx <= 1 && maximo; dx++)
                {
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dist[x + dx, y + dy] > d)
                        {
                            maximo = false;
                            break;
                        }
                    }
                }

                if (maximo)
                {
                    pontas.Add(new Vector2Int(x, y));
                }
            }
        }

        pontas.Sort((a, b) => dist[b.x, b.y].CompareTo(dist[a.x, a.y]));
        var unicas = new List<Vector2Int>();
        foreach (Vector2Int p in pontas)
        {
            bool perto = false;
            foreach (Vector2Int u in unicas)
            {
                if (Mathf.Abs(p.x - u.x) + Mathf.Abs(p.y - u.y) <= 6)
                {
                    perto = true;
                    break;
                }
            }
            if (!perto && !(Mathf.Abs(p.x - mapa.Saida.x) + Mathf.Abs(p.y - mapa.Saida.y) <= 6))
            {
                unicas.Add(p);
            }
        }

        return unicas.Count;
    }

    // Percorre o caminho mais curto da saída até a entrada contando células
    // espremidas entre duas paredes (largura 1).
    private static int ContarGargalos(MapaMasmorra mapa, int[,] dist)
    {
        int gargalos = 0;
        Vector2Int c = mapa.Saida;
        int guarda = dist[c.x, c.y] + 1;

        while (dist[c.x, c.y] > 0 && guarda-- > 0)
        {
            bool estreitoH = !mapa.EhChao(c.x - 1, c.y) && !mapa.EhChao(c.x + 1, c.y);
            bool estreitoV = !mapa.EhChao(c.x, c.y - 1) && !mapa.EhChao(c.x, c.y + 1);
            if (estreitoH || estreitoV)
            {
                gargalos++;
            }

            foreach (Vector2Int d in Vizinhos4)
            {
                Vector2Int n = c + d;
                if (mapa.EhChao(n) && dist[n.x, n.y] == dist[c.x, c.y] - 1)
                {
                    c = n;
                    break;
                }
            }
        }

        return gargalos;
    }

    // Maior quadrado só de chão (programação dinâmica) = espaço para combate.
    public static int MaiorQuadradoLivre(MapaMasmorra mapa)
    {
        var dp = new int[mapa.Largura, mapa.Altura];
        int maior = 0;

        for (int x = 0; x < mapa.Largura; x++)
        {
            for (int y = 0; y < mapa.Altura; y++)
            {
                if (!mapa.Chao[x, y])
                {
                    continue;
                }

                dp[x, y] = (x == 0 || y == 0)
                    ? 1
                    : 1 + Mathf.Min(dp[x - 1, y], Mathf.Min(dp[x, y - 1], dp[x - 1, y - 1]));
                maior = Mathf.Max(maior, dp[x, y]);
            }
        }

        return maior;
    }
}
