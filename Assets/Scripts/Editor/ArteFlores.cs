#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static ArteNaturezaChinesa;

// Flores do jogo, desenhadas por código no lugar das do pacote antigo: peônia,
// crisântemo, orquídea, lírio e camélia. Cada moita tem três hastes, e cada
// haste balança na sua fase, com a flor pesando na ponta. Oito quadros em laço,
// tocados pelo BalancoRosa. Cada canteiro usa uma espécie só.
public static class ArteFlores
{
    private const int QuantidadeQuadros = 8;
    private const string Pasta = "Flores";
    private const float Velocidade = 0.5f;

    private enum Forma { Bola, Raios, Cacho, Trombeta, Cinco }

    private class Especie
    {
        public string Nome;
        public Forma Forma;
        public Color32[] Petala;      // 5 tons, do escuro ao claro
        public Color32 Miolo;
    }

    public static int TotalEspecies => Especies.Length;

    private static readonly Especie[] Especies =
    {
        new Especie { Nome = "Peonia", Forma = Forma.Bola, Miolo = C(250, 214, 104),
            Petala = new[] { C(112, 20, 34), C(164, 34, 48), C(210, 58, 66), C(238, 104, 100), C(255, 168, 150) } },
        new Especie { Nome = "Crisantemo", Forma = Forma.Raios, Miolo = C(196, 110, 30),
            Petala = new[] { C(150, 92, 20), C(204, 140, 30), C(240, 186, 52), C(252, 216, 96), C(255, 240, 170) } },
        new Especie { Nome = "Orquidea", Forma = Forma.Cacho, Miolo = C(250, 226, 120),
            Petala = new[] { C(72, 40, 110), C(108, 66, 156), C(146, 100, 196), C(186, 146, 226), C(226, 200, 246) } },
        new Especie { Nome = "Lirio", Forma = Forma.Trombeta, Miolo = C(244, 190, 70),
            Petala = new[] { C(130, 132, 120), C(180, 184, 170), C(220, 222, 208), C(244, 244, 232), C(255, 255, 250) } },
        new Especie { Nome = "Camelia", Forma = Forma.Cinco, Miolo = C(250, 214, 104),
            Petala = new[] { C(142, 44, 88), C(194, 72, 122), C(232, 116, 156), C(248, 164, 190), C(255, 214, 226) } },
    };

    public static void CriarTudo()
    {
        if (!AssetDatabase.IsValidFolder($"{PastaArte}/{Pasta}")) AssetDatabase.CreateFolder(PastaArte, Pasta);

        ComVento = true;
        foreach (Especie e in Especies)
        {
            for (int f = 0; f < QuantidadeQuadros; f++)
            {
                FaseVento = f * Mathf.PI * 2f / QuantidadeQuadros;
                Salvar($"{Pasta}/{e.Nome}_{f}", Desenhar(e));
            }
        }
        ComVento = false;
        AssetDatabase.SaveAssets();
    }

    public static Sprite[] Quadros(int especie)
    {
        var quadros = new Sprite[QuantidadeQuadros];
        for (int f = 0; f < QuantidadeQuadros; f++)
        {
            quadros[f] = AssetDatabase.LoadAssetAtPath<Sprite>($"{PastaArte}/{Pasta}/{Especies[especie].Nome}_{f}.png");
        }
        return quadros;
    }

    public static void Animar(GameObject flor, Sprite[] quadros) => ArteBalancoArvores.Balancar(flor, quadros, Velocidade);

    private static Tela Desenhar(Especie e)
    {
        var t = new Tela(26, 24);
        SombraChao(t, 13, 2, 10, 2);

        int[] xs = { 6, 13, 20 }, alturas = { 10, 15, 11 };
        var pontas = new int[xs.Length];
        for (int h = 0; h < xs.Length; h++)
        {
            pontas[h] = xs[h] + Vento(1f, h * 2, 2.4f);
            Desabrochar(t, e, pontas[h], alturas[h]);
        }
        ContornarCor(t);

        // Hastes e folhas sem contorno (finas, com contorno virariam blocos),
        // por trás das flores.
        for (int h = 0; h < xs.Length; h++)
        {
            for (int y = 1; y < alturas[h]; y++)
            {
                float k = y / (float)alturas[h];
                int x = xs[h] + Mathf.RoundToInt((pontas[h] - xs[h]) * k * k);
                Atras(t, x, y, Folha[y % 4 == 0 ? 1 : 2]);
            }
            foreach (int lado in new[] { -1, 1 })
            {
                int comprimento = 4 + (h + lado + 2) % 3;
                for (int s = 1; s <= comprimento; s++)
                {
                    int x = xs[h] + lado * s + Vento(0.4f, h + lado + 5, 1.2f);
                    int y = 2 + (s < comprimento / 2 + 1 ? s : comprimento - s + 1);
                    Atras(t, x, y, Folha[s == comprimento ? 4 : 3]);
                    Atras(t, x, y - 1, Folha[1]);
                }
            }
        }
        return t;
    }

    private static void Atras(Tela t, int x, int y, Color32 c)
    {
        if (t.Pegar(x, y).a < 200) t.P(x, y, c);
    }

    private static void Desabrochar(Tela t, Especie e, int cx, int cy)
    {
        Color32[] p = e.Petala;
        switch (e.Forma)
        {
            case Forma.Bola:
                Bolha(t, cx, cy, 4, 4, p, null, 0);
                t.P(cx - 1, cy + 1, p[0]); t.P(cx + 1, cy, p[1]); t.P(cx, cy - 1, p[1]); t.P(cx - 2, cy - 1, p[2]);
                t.P(cx, cy + 1, p[4]); t.P(cx + 1, cy + 2, p[3]);
                break;

            case Forma.Raios:
                for (int i = 0; i < 12; i++)
                {
                    float a = i * Mathf.PI / 6f;
                    Color32 cor = p[i % 2 == 0 ? (Mathf.Sin(a) > 0f ? 4 : 2) : 1];
                    for (int r = 1; r <= 4; r++)
                    {
                        t.P(cx + Mathf.RoundToInt(Mathf.Cos(a) * r), cy + Mathf.RoundToInt(Mathf.Sin(a) * r * 0.85f), cor);
                    }
                }
                t.P(cx, cy, e.Miolo); t.P(cx + 1, cy, e.Miolo); t.P(cx, cy + 1, p[3]);
                break;

            case Forma.Cacho:
                // Três florzinhas descendo na haste que arqueia.
                for (int i = 0; i < 3; i++)
                {
                    int x = cx + i * 2 - 2, y = cy + 1 - i * 3;
                    Bolha(t, x, y, 2, 2, p, null, 1);
                    t.P(x + 1, y + 2, p[3]); t.P(x - 2, y, p[2]); t.P(x + 2, y, p[1]);
                    t.P(x, y, e.Miolo);
                }
                break;

            case Forma.Trombeta:
                for (int y = 0; y < 6; y++)
                {
                    int meia = y / 2 + (y == 5 ? 2 : 0);
                    for (int x = -meia; x <= meia; x++)
                    {
                        t.P(cx + x, cy - 2 + y, p[x < 0 ? 3 : x == 0 ? 4 : 2]);
                    }
                }
                t.P(cx - 4, cy + 3, p[4]); t.P(cx + 4, cy + 3, p[2]);
                t.P(cx, cy + 2, e.Miolo); t.P(cx, cy + 1, e.Miolo);
                break;

            case Forma.Cinco:
                for (int i = 0; i < 5; i++)
                {
                    float a = i * Mathf.PI * 2f / 5f + Mathf.PI / 2f;
                    Bolha(t, cx + Mathf.RoundToInt(Mathf.Cos(a) * 2.6f), cy + Mathf.RoundToInt(Mathf.Sin(a) * 2.4f), 2, 2, p, null, 0);
                }
                t.P(cx, cy, e.Miolo); t.P(cx + 1, cy, e.Miolo); t.P(cx, cy - 1, e.Miolo);
                break;
        }
    }
}
#endif
