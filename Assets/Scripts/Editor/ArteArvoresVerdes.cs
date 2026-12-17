#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using static ArteNaturezaChinesa;

// Árvores verdes que ocupam o lugar das cerejeiras fora da área da espada:
// Canforeira (copa larga e redonda), Salgueiro (chorão, na beira da água) e
// Pessegueiro (pomar da fazenda). Mesmo pincel das outras árvores (Bolha, galho
// cilíndrico, contorno na cor do objeto), 8 quadros de vento, e o machado corta.
// Também desenha as plantas que boiam nos lagos (folhas de lótus e a flor).
public static class ArteArvoresVerdes
{
    private const int Quadros = 8;
    private const string Pasta = "Verdes";

    public const string Canforeira = PastaPrefab + "/Canforeira.prefab";
    public const string Salgueiro = PastaPrefab + "/Salgueiro.prefab";
    public const string Pessegueiro = PastaPrefab + "/Pessegueiro.prefab";

    private static readonly Color32[] FolhaCanfora = { C(32, 68, 40), C(50, 98, 50), C(78, 132, 60), C(116, 166, 74), C(164, 200, 102) };
    private static readonly Color32[] FolhaSalgueiro = { C(44, 76, 40), C(70, 108, 50), C(104, 144, 62), C(144, 178, 78), C(188, 208, 110) };
    private static readonly Color32[] FolhaPessego = { C(28, 70, 46), C(44, 100, 60), C(68, 134, 72), C(104, 168, 84), C(152, 204, 112) };
    private static readonly Color32[] Pessego = { C(150, 62, 58), C(222, 112, 88), C(246, 166, 122), C(255, 214, 176) };

    public static string Lotus(int i) => $"{PastaArte}/{Pasta}/Lotus_{i}.png";
    public const int QuantosLotus = 5;

    [MenuItem("Ferramentas/Vila/Criar Arvores Verdes e Lotus")]
    public static void CriarTudo()
    {
        if (!AssetDatabase.IsValidFolder($"{PastaArte}/{Pasta}")) AssetDatabase.CreateFolder(PastaArte, Pasta);
        Criar("Canforeira", Canforeira, DesenharCanforeira, 0.9f, 0.3f);
        Criar("Salgueiro", Salgueiro, DesenharSalgueiro, 0.9f, 0.34f);
        Criar("Pessegueiro", Pessegueiro, DesenharPessegueiro, 0.7f, 0.36f);
        for (int i = 0; i < QuantosLotus; i++) Salvar($"{Pasta}/Lotus_{i}", DesenharLotus(i));
        AssetDatabase.SaveAssets();
    }

    private static void Criar(string nome, string destino, System.Func<float, Tela> desenhar, float tronco, float velocidade)
    {
        var quadros = new Sprite[Quadros];
        string primeiro = null;
        for (int f = 0; f < Quadros; f++)
        {
            string png = Salvar($"{Pasta}/{nome}_{f}", desenhar(f * Mathf.PI * 2f / Quadros));
            primeiro ??= png;
            quadros[f] = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        }
        PrefabArvore(primeiro, destino, tronco);
        GameObject raiz = PrefabUtility.LoadPrefabContents(destino);
        ArteBalancoArvores.Balancar(raiz.GetComponentInChildren<SpriteRenderer>().gameObject, quadros, velocidade);
        PrefabUtility.SaveAsPrefabAsset(raiz, destino);
        PrefabUtility.UnloadPrefabContents(raiz);
    }

    // Um tufo da copa, com o próprio balanço: os do alto mexem mais.
    private static void Tufo(Tela t, int x, int y, int rx, int ry, Color32[] cor, int i, int desloc, float fase, float chao)
    {
        float amplitude = 0.4f + Mathf.Clamp01((y - chao) / (t.A - chao)) * 1.3f;
        float ph = fase + i * 0.85f;
        int dx = Mathf.RoundToInt(Mathf.Sin(ph) * amplitude), dy = Mathf.RoundToInt(Mathf.Sin(ph * 2f + 1f) * amplitude * 0.3f);
        Bolha(t, x + dx, y + dy, rx, ry, cor, new System.Random(900 + i), desloc);
    }

    private static void Copa(Tela t, int[,] tras, int[,] frente, Color32[] cor, float fase, float chao)
    {
        int n = 0;
        for (int i = 0; i < tras.GetLength(0); i++) Tufo(t, tras[i, 0], tras[i, 1], tras[i, 2], tras[i, 3], cor, n++, -1, fase, chao);
        for (int i = 0; i < frente.GetLength(0); i++) Tufo(t, frente[i, 0], frente[i, 1], frente[i, 2], frente[i, 3], cor, n++, 0, fase, chao);
    }

    private static Tela DesenharCanforeira(float fase)
    {
        var t = new Tela(80, 84);
        SombraChao(t, 40, 3, 24, 4);
        Tronco3D(t, 40, 30, 5f, 3.5f, 1f);
        Galho(t, 39, 26, 22, 44, 5);
        Galho(t, 40, 26, 58, 43, 5);
        Galho(t, 40, 28, 40, 56, 4);
        Copa(t, new[,] { { 24, 62, 13, 11 }, { 56, 62, 13, 11 }, { 40, 68, 14, 12 } },
            new[,] { { 14, 50, 11, 10 }, { 66, 49, 11, 10 }, { 28, 46, 12, 9 }, { 52, 45, 12, 9 }, { 40, 55, 14, 12 }, { 25, 60, 10, 9 }, { 55, 59, 10, 9 }, { 40, 69, 11, 9 } },
            FolhaCanfora, fase, 34f);
        ContornarCor(t);
        return t;
    }

    private static Tela DesenharPessegueiro(float fase)
    {
        var t = new Tela(60, 66);
        SombraChao(t, 30, 2, 17, 3);
        Tronco3D(t, 30, 24, 3.6f, 2.4f, 1.2f);
        Galho(t, 29, 20, 17, 36, 4);
        Galho(t, 30, 20, 43, 35, 4);
        Galho(t, 30, 22, 30, 44, 3);
        Copa(t, new[,] { { 20, 50, 10, 9 }, { 40, 50, 10, 9 }, { 30, 54, 10, 9 } },
            new[,] { { 11, 41, 9, 8 }, { 49, 40, 9, 8 }, { 21, 36, 10, 8 }, { 40, 35, 10, 8 }, { 30, 44, 11, 10 } },
            FolhaPessego, fase, 26f);
        ContornarCor(t);
        // Pêssegos: bolinhas com luz em cima à esquerda, que balançam com a copa.
        int[,] frutos = { { 9, 37 }, { 19, 31 }, { 26, 40 }, { 34, 35 }, { 44, 31 }, { 51, 38 }, { 16, 45 }, { 38, 47 }, { 28, 52 }, { 46, 47 } };
        for (int i = 0; i < frutos.GetLength(0); i++)
        {
            int x = frutos[i, 0] + Mathf.RoundToInt(Mathf.Sin(fase + i * 0.9f) * 0.8f), y = frutos[i, 1];
            t.Ret(x - 2, y - 1, 5, 3, Pessego[0]);
            t.Ret(x - 1, y - 2, 3, 5, Pessego[0]);
            t.Ret(x - 1, y - 1, 3, 3, Pessego[1]);
            t.P(x - 1, y + 1, Pessego[3]);
            t.P(x, y + 1, Pessego[2]);
            t.P(x - 1, y, Pessego[2]);
        }
        return t;
    }

    private static Tela DesenharSalgueiro(float fase)
    {
        var t = new Tela(84, 88);
        SombraChao(t, 42, 3, 26, 4);
        Tronco3D(t, 42, 44, 5f, 3f, 2.5f);
        Galho(t, 42, 40, 24, 60, 4);
        Galho(t, 42, 40, 60, 60, 4);
        Galho(t, 42, 42, 43, 66, 4);
        // Ramos de trás (escuros), copa, e os ramos da frente caindo como cortina.
        Ramos(t, fase, 11, 73, 5, 60, 34, 1, 3);
        Copa(t, new[,] { { 28, 70, 14, 10 }, { 56, 70, 14, 10 } },
            new[,] { { 16, 62, 11, 9 }, { 68, 61, 11, 9 }, { 30, 66, 13, 10 }, { 55, 66, 13, 10 }, { 42, 73, 15, 11 } },
            FolhaSalgueiro, fase, 50f);
        Ramos(t, fase + 0.8f, 7, 78, 4, 62, 42, 2, 11);
        ContornarCor(t);
        return t;
    }

    // Fios de folhas: presos em cima e soltos embaixo, então a ponta anda mais.
    private static void Ramos(Tela t, float fase, int x0, int x1, int passo, int topo, int comprimento, int tom, int semente)
    {
        var rnd = new System.Random(semente);
        for (int x = x0; x <= x1; x += passo)
        {
            float borda = Mathf.Abs(x - 42f) / 36f;                         // os de fora começam mais baixo e descem mais
            int y0 = topo - Mathf.RoundToInt(borda * borda * 8f) + rnd.Next(-2, 3);
            int n = Mathf.RoundToInt(comprimento * (0.5f + borda * 0.5f)) - rnd.Next(0, 9);
            float ph = fase + x * 0.09f;
            for (int j = 0; j < n; j++)
            {
                float k = j / (float)n;
                int dx = Mathf.RoundToInt(Mathf.Sin(ph - k * 1.2f) * 2.4f * k * k);
                int y = y0 - j;
                if (y < 7) break;
                Color32 cor = FolhaSalgueiro[Mathf.Clamp(tom + (j % 5 == 1 ? 1 : j % 5 == 4 ? -1 : 0), 0, 4)];
                t.P(x + dx, y, cor);
                if (j % 4 < 2) t.P(x + dx + (j % 8 < 4 ? 1 : -1), y, FolhaSalgueiro[Mathf.Clamp(tom + (j % 8 < 4 ? -1 : 1), 0, 4)]);
            }
        }
    }

    // Folhas de lótus boiando, vistas em 3/4 (elipse), com a borda de baixo mais grossa
    // e reflexo escuro na água. Os desenhos 3 e 4 têm a flor.
    private static Tela DesenharLotus(int i)
    {
        var t = new Tela(34, 24);
        int[][] folhas =
        {
            new[] { 12, 9, 8, 5, 25, 14, 6, 4 },
            new[] { 18, 10, 9, 6 },
            new[] { 9, 12, 6, 4, 20, 7, 7, 4, 27, 14, 5, 3 },
            new[] { 13, 8, 9, 5, 26, 13, 6, 4 },
            new[] { 19, 8, 9, 5 },
        };
        var verde = new[] { C(26, 66, 56), C(40, 100, 66), C(66, 138, 78), C(112, 178, 98) };
        int[] f = folhas[i];
        for (int k = 0; k < f.Length; k += 4)
        {
            int cx = f[k], cy = f[k + 1], rx = f[k + 2], ry = f[k + 3];
            for (int x = cx - rx; x <= cx + rx; x++)
                for (int y = cy - ry - 2; y <= cy + ry; y++)
                {
                    float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
                    float sombra = (y + 2 - cy) / (float)ry;
                    if (dx * dx + dy * dy <= 1f)
                    {
                        float ang = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;
                        if (ang > 18f && ang < 46f && dx * dx + dy * dy > 0.05f) continue;   // o corte da folha
                        float r = dx * dx + dy * dy;
                        int tom = r > 0.78f ? (dy < 0f ? 0 : 1) : dy - dx > 0.45f ? 3 : 2;
                        if (r > 0.1f && Mathf.Abs(Mathf.Repeat(ang + 15f, 60f) - 30f) < 5f && tom > 1) tom--;   // nervuras
                        t.P(x, y, verde[tom]);
                    }
                    else if (dx * dx + sombra * sombra <= 1f && t.Pegar(x, y).a == 0) t.P(x, y, new Color32(16, 44, 80, 110));
                }
        }
        if (i >= 3)
        {
            int x = i == 3 ? 12 : 19, y = i == 3 ? 10 : 10;
            var p = new[] { C(140, 60, 96), C(214, 112, 148), C(246, 178, 200), C(255, 232, 238) };
            // Pétalas: três atrás, três na frente, miolo dourado.
            foreach (var (ox, oy, a, tom) in new[] { (-4, 2, 5, 1), (4, 2, 5, 1), (0, 4, 6, 2), (-2, 0, 6, 2), (2, 0, 6, 2), (0, -1, 5, 3) })
                for (int j = 0; j < a; j++)
                {
                    int meia = j == 0 || j == a - 1 ? 0 : 1;
                    for (int u = -meia; u <= meia; u++) t.P(x + ox + u, y + oy + j, p[Mathf.Clamp(tom - (u > 0 ? 1 : 0) - (j == 0 ? 1 : 0), 0, 3)]);
                }
            t.P(x, y + 5, C(240, 200, 96));
            t.P(x - 1, y + 4, C(224, 170, 70));
        }
        return t;
    }
}
#endif
