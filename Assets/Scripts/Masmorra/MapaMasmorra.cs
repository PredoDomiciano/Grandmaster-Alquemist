using System.Collections.Generic;
using UnityEngine;

// Grade lógica de um andar da masmorra. Não depende de cena nem de Tilemap:
// os geradores só escavam o chão, e depois o ConstrutorAndar posiciona
// entrada, saída e elementos. Assim o mesmo mapa serve para o jogo e para
// os testes automatizados.
public class MapaMasmorra
{
    public readonly int Largura;
    public readonly int Altura;
    public readonly bool[,] Chao; // true = caminhável

    public int Seed;
    public int Andar;
    public Vector2Int Entrada;
    public Vector2Int Saida;

    public readonly List<Vector2Int> Minerios = new List<Vector2Int>();
    public readonly List<Vector2Int> Inimigos = new List<Vector2Int>();
    public readonly List<Vector2Int> Baus = new List<Vector2Int>();
    public readonly List<Vector2Int> Luzes = new List<Vector2Int>();
    public readonly List<Vector2Int> Decoracoes = new List<Vector2Int>();

    // Caminho mais curto entrada → saída (com folga); nada que bloqueie fica nele.
    public HashSet<Vector2Int> Caminho = new HashSet<Vector2Int>();

    public MapaMasmorra(int largura, int altura)
    {
        Largura = largura;
        Altura = altura;
        Chao = new bool[largura, altura];
    }

    public bool Dentro(int x, int y)
    {
        return x >= 0 && y >= 0 && x < Largura && y < Altura;
    }

    public bool EhChao(int x, int y)
    {
        return Dentro(x, y) && Chao[x, y];
    }

    public bool EhChao(Vector2Int c)
    {
        return EhChao(c.x, c.y);
    }

    public void Escavar(int x, int y)
    {
        // A borda fica sempre como parede para o mapa ser fechado.
        if (x > 0 && y > 0 && x < Largura - 1 && y < Altura - 1)
        {
            Chao[x, y] = true;
        }
    }

    public void EscavarQuadrado(int cx, int cy, int raio)
    {
        for (int x = cx - raio; x <= cx + raio; x++)
        {
            for (int y = cy - raio; y <= cy + raio; y++)
            {
                Escavar(x, y);
            }
        }
    }

    public int ContarChao()
    {
        int total = 0;
        for (int x = 0; x < Largura; x++)
        {
            for (int y = 0; y < Altura; y++)
            {
                if (Chao[x, y])
                {
                    total++;
                }
            }
        }
        return total;
    }

    public int ParedesVizinhas8(int x, int y)
    {
        int paredes = 0;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                if ((dx != 0 || dy != 0) && !EhChao(x + dx, y + dy))
                {
                    paredes++;
                }
            }
        }
        return paredes;
    }

    public void LimparElementos()
    {
        Minerios.Clear();
        Inimigos.Clear();
        Baus.Clear();
        Luzes.Clear();
        Decoracoes.Clear();
    }
}
