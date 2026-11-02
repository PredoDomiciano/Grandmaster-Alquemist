using System;
using System.Collections.Generic;

// Autotile de 47 peças (molde Tileset_Layout.png, 6 colunas x 8 linhas): a peça
// é escolhida pelos vizinhos que também são do mesmo terreno. Usado no chão
// da masmorra; é o mesmo molde da estrada e da água da vila.
public static class AutotileBlob
{
    public const int IndiceMiolo = 8;

    // Ordem: NO, N, NE, O, Centro, L, SO, S, SE (G = mesmo terreno, R = não).
    private static readonly string[] Mascaras =
    {
        "RRRRGRRGR", "RRRRGGRGG", "RRRGGGGGG", "RRRGGRGGR", "RRRGGGRGG", "RGRGGRGGR",
        "RGRRGRRGR", "RGGRGGRGG", "GGGGGGGGG", "GGRGGRGGR", "RGGRGGRGR", "GGRGGGRRR",
        "RGRRGRRRR", "RGGRGGRRR", "GGGGGGRRR", "GGRGGRRRR", "RGRRGGRGG", "RRRGGGGGR",
        "RRRRGRRRR", "RRRRGGRRR", "RRRGGGRRR", "RRRGGRRRR", "RGGGGGRRR", "GGRGGRRGR",
        "GGGGGGGGR", "GGGGGGRGG", "RRRRGGRGR", "RRRGGRRGR", "RGRGGGGGG", "GGRGGGGGR",
        "GGRGGGGGG", "RGGGGGGGG", "RGRRGGRRR", "RGRGGRRRR", "RGGGGGRGG", "GGGGGGRGR",
        "RGRGGGRGG", "RGRGGGGGR", "RGRGGGRRR", "RGRRGGRGR", "RGGGGGGGR", "GGRGGGRGG",
        "RGGGGGRGR", "GGRGGGRGR", "RGRGGRRGR", "RRRGGGRGR", "RGRGGGRGR",
    };

    private static Dictionary<string, int> porMascara;

    public static int Indice(Func<int, int, bool> mesmoTerreno, int x, int y)
    {
        if (porMascara == null)
        {
            porMascara = new Dictionary<string, int>();
            for (int i = 0; i < Mascaras.Length; i++)
            {
                porMascara[Normalizar(Mascaras[i].ToCharArray())] = i;
            }
        }

        char T(int dx, int dy) => mesmoTerreno(x + dx, y + dy) ? 'G' : 'R';
        char[] m =
        {
            T(-1, 1), T(0, 1), T(1, 1),
            T(-1, 0), 'G', T(1, 0),
            T(-1, -1), T(0, -1), T(1, -1),
        };

        return porMascara.TryGetValue(Normalizar(m), out int indice) ? indice : IndiceMiolo;
    }

    // Canto só conta se as duas bordas vizinhas a ele também forem do terreno.
    private static string Normalizar(char[] r)
    {
        bool n = r[1] == 'G', o = r[3] == 'G', l = r[5] == 'G', s = r[7] == 'G';
        if (!(n && o)) r[0] = 'R';
        if (!(n && l)) r[2] = 'R';
        if (!(s && o)) r[6] = 'R';
        if (!(s && l)) r[8] = 'R';
        r[4] = 'G';
        return new string(r);
    }
}
