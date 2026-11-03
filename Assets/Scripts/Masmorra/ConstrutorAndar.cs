using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;

public class ResultadoGeracao
{
    public MapaMasmorra Mapa;
    public MetricasMapa Metricas;
    public int Tentativas;
    public bool ValidoNaPrimeira;
    public double TempoMs;
    public bool Valido => Metricas != null && Metricas.Valido;
}

// Rotina completa de geração de um andar: escava com a técnica escolhida,
// define entrada e saída, valida e, se o mapa for inválido, tenta de novo
// com uma seed derivada (reprodutível). Por fim distribui os elementos.
public static class ConstrutorAndar
{
    public const int TentativasMaximas = 30;

    public static ResultadoGeracao Gerar(IGeradorMasmorra gerador, int seed, int andar)
    {
        ParametrosAndar p = gerador is GeradorArena ? ParametrosAndar.ParaArena(andar) : ParametrosAndar.ParaAndar(andar);
        var resultado = new ResultadoGeracao();
        var cronometro = Stopwatch.StartNew();

        for (int tentativa = 0; tentativa < TentativasMaximas; tentativa++)
        {
            int seedTentativa = unchecked(seed + tentativa * 7919);
            var rng = new System.Random(seedTentativa);
            var mapa = new MapaMasmorra(p.Largura, p.Altura) { Seed = seed, Andar = andar };

            gerador.Escavar(mapa, rng, p);
            DefinirEntradaESaida(mapa, rng);
            if (p.Arena && mapa.Entrada.y > mapa.Saida.y)
            {
                // Na arena, entra-se pelo corredor sul e o selo fica na sala norte.
                (mapa.Entrada, mapa.Saida) = (mapa.Saida, mapa.Entrada);
            }
            MetricasMapa metricas = AnalisadorMapa.Analisar(mapa, p);

            resultado.Tentativas = tentativa + 1;
            resultado.Mapa = mapa;
            resultado.Metricas = metricas;
            if (tentativa == 0)
            {
                resultado.ValidoNaPrimeira = metricas.Valido;
            }

            if (metricas.Valido)
            {
                PosicionarElementos(mapa, rng, p);
                break;
            }
        }

        cronometro.Stop();
        resultado.TempoMs = cronometro.Elapsed.TotalMilliseconds;
        return resultado;
    }

    // Entrada e saída nas duas pontas mais afastadas da maior região
    // (dupla busca em largura), o que obriga o jogador a atravessar o andar.
    private static void DefinirEntradaESaida(MapaMasmorra mapa, System.Random rng)
    {
        List<List<Vector2Int>> regioes = AnalisadorMapa.Regioes(mapa);
        if (regioes.Count == 0)
        {
            mapa.Entrada = mapa.Saida = new Vector2Int(-1, -1);
            return;
        }

        List<Vector2Int> maior = regioes[0];
        foreach (List<Vector2Int> r in regioes)
        {
            if (r.Count > maior.Count)
            {
                maior = r;
            }
        }

        Vector2Int qualquer = maior[rng.Next(maior.Count)];
        Vector2Int pontaA = AnalisadorMapa.MaisDistante(mapa, AnalisadorMapa.Distancias(mapa, qualquer));
        Vector2Int pontaB = AnalisadorMapa.MaisDistante(mapa, AnalisadorMapa.Distancias(mapa, pontaA));

        // As pontas costumam ficar coladas na parede; puxa cada selo para o
        // espaço livre mais próximo, para o desenho não entrar na rocha.
        mapa.Entrada = PuxarParaEspacoLivre(mapa, pontaA);
        mapa.Saida = PuxarParaEspacoLivre(mapa, pontaB);
    }

    // Um objeto de até 2x2 unidades, centrado na célula, ocupa a coluna da
    // célula, meia coluna de cada lado e duas linhas para cima.
    public static bool Cabe(MapaMasmorra mapa, Vector2Int c)
    {
        for (int x = c.x - 1; x <= c.x + 1; x++)
        {
            for (int y = c.y; y <= c.y + 1; y++)
            {
                if (!mapa.EhChao(x, y))
                {
                    return false;
                }
            }
        }
        return true;
    }

    private static int ParedesProximas(MapaMasmorra mapa, Vector2Int c)
    {
        int paredes = 0;
        for (int x = c.x - 2; x <= c.x + 2; x++)
        {
            for (int y = c.y - 1; y <= c.y + 2; y++)
            {
                if (!mapa.EhChao(x, y))
                {
                    paredes++;
                }
            }
        }
        return paredes;
    }

    private static Vector2Int PuxarParaEspacoLivre(MapaMasmorra mapa, Vector2Int ponta)
    {
        int[,] dist = AnalisadorMapa.Distancias(mapa, ponta);
        Vector2Int melhor = ponta;
        int menor = int.MaxValue;

        for (int x = 1; x < mapa.Largura - 1; x++)
        {
            for (int y = 1; y < mapa.Altura - 1; y++)
            {
                int d = dist[x, y];
                var c = new Vector2Int(x, y);
                if (d >= 0 && d < menor && d <= 8 && Cabe(mapa, c) && mapa.EhChao(x, y - 1))
                {
                    menor = d;
                    melhor = c;
                }
            }
        }

        return melhor;
    }

    private static void PosicionarElementos(MapaMasmorra mapa, System.Random rng, ParametrosAndar p)
    {
        mapa.LimparElementos();

        int[,] dist = AnalisadorMapa.Distancias(mapa, mapa.Entrada);
        int distanciaMaxima = dist[mapa.Saida.x, mapa.Saida.y];
        HashSet<Vector2Int> caminho = CaminhoPrincipal(mapa, dist);
        mapa.Caminho = caminho;
        var ocupado = new HashSet<Vector2Int>();

        // Os selos e o espaço em volta deles ficam livres.
        Ocupar(ocupado, mapa.Entrada, 2);
        Ocupar(ocupado, mapa.Saida, 2);

        var candidatos = new List<Vector2Int>();
        for (int x = 1; x < mapa.Largura - 1; x++)
        {
            for (int y = 1; y < mapa.Altura - 1; y++)
            {
                var c = new Vector2Int(x, y);
                // Todo elemento precisa caber inteiro no chão (nada dentro da parede).
                if (dist[x, y] >= 0 && Cabe(mapa, c) &&
                    Manhattan(c, mapa.Entrada) > 6 && Manhattan(c, mapa.Saida) > 6)
                {
                    candidatos.Add(c);
                }
            }
        }
        Embaralhar(candidatos, rng);

        // Inimigos: em áreas abertas, longe da entrada, espalhados.
        Escolher(candidatos, mapa.Inimigos, p.Inimigos, 13, ocupado,
            c => dist[c.x, c.y] >= 16 && ParedesProximas(mapa, c) == 0);

        // Caixas de suprimento: no fundo de galerias, fora do caminho principal.
        Escolher(candidatos, mapa.Baus, p.Baus, 14, ocupado,
            c => !caminho.Contains(c) && dist[c.x, c.y] >= distanciaMaxima * 0.4f &&
                 ParedesProximas(mapa, c) >= 4);

        // Minérios: perto da parede (como um veio aflorando) e fora do caminho
        // principal, para nunca bloquearem a passagem até a saída.
        Escolher(candidatos, mapa.Minerios, p.Minerios, 7, ocupado,
            c => !caminho.Contains(c) && ParedesProximas(mapa, c) >= 3);

        // Cristais e cogumelos luminosos junto às paredes.
        Escolher(candidatos, mapa.Luzes, p.Luzes, 10, ocupado,
            c => !caminho.Contains(c) && ParedesProximas(mapa, c) >= 2);

        // Rochas, ruínas e vegetação de caverna.
        Escolher(candidatos, mapa.Decoracoes, p.Decoracoes, 6, ocupado,
            c => !caminho.Contains(c));
    }

    private static void Ocupar(HashSet<Vector2Int> ocupado, Vector2Int c, int raio)
    {
        for (int dx = -raio; dx <= raio; dx++)
        {
            for (int dy = -raio; dy <= raio + 1; dy++)
            {
                ocupado.Add(new Vector2Int(c.x + dx, c.y + dy));
            }
        }
    }

    private static void Escolher(List<Vector2Int> candidatos, List<Vector2Int> destino, int quantidade,
        int espacamento, HashSet<Vector2Int> ocupado, System.Func<Vector2Int, bool> aceita)
    {
        foreach (Vector2Int c in candidatos)
        {
            if (destino.Count >= quantidade)
            {
                return;
            }

            if (ocupado.Contains(c) || !aceita(c))
            {
                continue;
            }

            bool perto = false;
            foreach (Vector2Int outro in destino)
            {
                if (Manhattan(c, outro) < espacamento)
                {
                    perto = true;
                    break;
                }
            }
            if (perto)
            {
                continue;
            }

            destino.Add(c);
            Ocupar(ocupado, c, 2);   // folga em volta de cada elemento
        }
    }

    // Caminho mais curto entrada → saída, com uma célula de folga para cada lado.
    private static HashSet<Vector2Int> CaminhoPrincipal(MapaMasmorra mapa, int[,] dist)
    {
        var caminho = new HashSet<Vector2Int>();
        Vector2Int c = mapa.Saida;
        int guarda = dist[c.x, c.y] + 1;

        while (guarda-- > 0)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    caminho.Add(new Vector2Int(c.x + dx, c.y + dy));
                }
            }

            if (dist[c.x, c.y] == 0)
            {
                break;
            }

            Vector2Int[] vizinhos = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            foreach (Vector2Int d in vizinhos)
            {
                Vector2Int n = c + d;
                if (mapa.EhChao(n) && dist[n.x, n.y] == dist[c.x, c.y] - 1)
                {
                    c = n;
                    break;
                }
            }
        }

        return caminho;
    }

    private static int Manhattan(Vector2Int a, Vector2Int b)
    {
        return Mathf.Abs(a.x - b.x) + Mathf.Abs(a.y - b.y);
    }

    private static void Embaralhar<T>(List<T> lista, System.Random rng)
    {
        for (int i = lista.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            (lista[i], lista[j]) = (lista[j], lista[i]);
        }
    }

    // Seed de cada andar derivada da seed do mundo: o mesmo save sempre gera
    // os mesmos andares, e cada andar é diferente dos outros.
    public static int SeedDoAndar(int seedMundo, int andar)
    {
        unchecked
        {
            int h = seedMundo;
            h = h * 486187739 + andar * 16777619;
            h ^= h >> 13;
            h *= 1274126177;
            return h ^ (h >> 16);
        }
    }
}
