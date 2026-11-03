using UnityEngine;

// Andares de desafio (10, 20, 30...): em vez de mina, uma arena. Corredor de
// entrada ao sul, arena redonda com 4 pilares no meio e, ao norte, a sala do
// selo de descida (que só abre depois que o guardião cai). A entrada e a
// saída ficam nas pontas mais distantes, como em qualquer andar
// (ConstrutorAndar), então caem no fim dos dois corredores.
public class GeradorArena : IGeradorMasmorra
{
    public const int Largura = 52;
    public const int Altura = 58;
    public const int Raio = 16;

    // Centro da arena: onde o guardião nasce.
    public static readonly Vector2Int Centro = new Vector2Int(Largura / 2, 28);

    public string Nome => "Arena";

    public void Escavar(MapaMasmorra mapa, System.Random rng, ParametrosAndar p)
    {
        int cx = Centro.x;

        // Arena redonda.
        for (int x = 1; x < mapa.Largura - 1; x++)
        {
            for (int y = 1; y < mapa.Altura - 1; y++)
            {
                if (Vector2.Distance(new Vector2(x, y), Centro) <= Raio)
                {
                    mapa.Escavar(x, y);
                }
            }
        }

        // Corredor de entrada (sul) e corredor + sala do selo (norte), 5 de largura.
        Retangulo(mapa, cx - 2, 2, cx + 2, Centro.y - Raio + 1);
        Retangulo(mapa, cx - 2, Centro.y + Raio - 1, cx + 2, 50);
        Retangulo(mapa, cx - 6, 48, cx + 6, 54);

        // Quatro pilares 3x3 em volta do centro (cobertura na luta).
        foreach (Vector2Int d in new[] { new Vector2Int(-8, -8), new Vector2Int(8, -8), new Vector2Int(-8, 8), new Vector2Int(8, 8) })
        {
            for (int x = -1; x <= 1; x++)
            {
                for (int y = -1; y <= 1; y++)
                {
                    mapa.Chao[Centro.x + d.x + x, Centro.y + d.y + y] = false;
                }
            }
        }
    }

    private static void Retangulo(MapaMasmorra mapa, int x0, int y0, int x1, int y1)
    {
        for (int x = x0; x <= x1; x++)
        {
            for (int y = y0; y <= y1; y++)
            {
                mapa.Escavar(x, y);
            }
        }
    }
}
