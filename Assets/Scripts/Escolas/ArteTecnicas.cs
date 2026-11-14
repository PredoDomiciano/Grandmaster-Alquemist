using UnityEngine;

// Desenhos dos efeitos das técnicas, feitos em memória (pixel art a 16 px por
// unidade, Point, luz de cima/esquerda, contorno na cor escura do próprio
// efeito). Os brancos são tingidos no jogo pela cor da arma (Escolas.CorArma).
public static class ArteTecnicas
{
    private const int PPU = 16;
    private static Sprite estouro, lua, bola, espinho, lamina, onda, raiz, laminaCeu, punhoIcone, cajadoIcone;
    private static Sprite[] fenix;

    public static Sprite Estouro => estouro != null ? estouro : (estouro = CriarEstouro());
    public static Sprite Lua => lua != null ? lua : (lua = CriarLua());
    public static Sprite Bola => bola != null ? bola : (bola = CriarBola());
    public static Sprite Espinho => espinho != null ? espinho : (espinho = CriarEspinho());
    public static Sprite Lamina => lamina != null ? lamina : (lamina = CriarLamina());
    public static Sprite Onda => onda != null ? onda : (onda = CriarOnda());
    public static Sprite Raiz => raiz != null ? raiz : (raiz = CriarRaiz());
    public static Sprite LaminaCeu => laminaCeu != null ? laminaCeu : (laminaCeu = CriarLaminaCeu());
    public static Sprite[] Fenix => fenix != null && fenix[0] != null ? fenix : (fenix = new[] { CriarFenix(0), CriarFenix(1) });
    public static Sprite IconePunhos => punhoIcone != null ? punhoIcone : (punhoIcone = CriarIconePunhos());
    public static Sprite IconeCajado => cajadoIcone != null ? cajadoIcone : (cajadoIcone = CriarIconeCajado());

    // ------------------------------------------------------------------

    private class Tela
    {
        public readonly int W, H;
        public readonly Color32[] Px;
        public Tela(int w, int h) { W = w; H = h; Px = new Color32[w * h]; }
        public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c; }
        public bool Tem(int x, int y) => x >= 0 && y >= 0 && x < W && y < H && Px[y * W + x].a > 0;

        // Contorno de 1 px em volta do que já foi pintado.
        public void Contornar(Color32 cor)
        {
            var copia = (Color32[])Px.Clone();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (copia[y * W + x].a > 0) continue;
                    bool perto = false;
                    for (int a = -1; a <= 1 && !perto; a++)
                        for (int b = -1; b <= 1; b++)
                        {
                            if (Mathf.Abs(a) + Mathf.Abs(b) != 1) continue;
                            int xx = x + a, yy = y + b;
                            if (xx >= 0 && yy >= 0 && xx < W && yy < H && copia[yy * W + xx].a > 0) { perto = true; break; }
                        }
                    if (perto) Px[y * W + x] = cor;
                }
        }

        public Sprite Sprite(Vector2 pivo)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            tex.SetPixels32(Px);
            tex.Apply();
            return UnityEngine.Sprite.Create(tex, new Rect(0, 0, W, H), pivo, PPU);
        }
    }

    private static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    // Estouro do soco: cruz de 8 pontas com miolo claro (branco, tingido no jogo).
    private static Sprite CriarEstouro()
    {
        var t = new Tela(17, 17);
        for (int i = -8; i <= 8; i++)
        {
            int k = Mathf.Abs(i);
            Color32 c = k < 3 ? C(255, 255, 255) : k < 6 ? C(225, 235, 255) : C(170, 190, 230, 200);
            t.P(8 + i, 8, c); t.P(8, 8 + i, c);
            if (k < 6) { t.P(8 + i, 8 + i, c); t.P(8 + i, 8 - i, c); }
        }
        for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) if (a * a + b * b <= 5) t.P(8 + a, 8 + b, C(255, 255, 255));
        return t.Sprite(new Vector2(0.5f, 0.5f));
    }

    // Lua crescente (Corte Lua Crescente), aberta para a direita (+x = para onde voa).
    private static Sprite CriarLua()
    {
        var t = new Tela(20, 28);
        for (int x = 0; x < 20; x++)
            for (int y = 0; y < 28; y++)
            {
                float dx = x - 6f, dy = y - 13.5f;
                bool fora = dx * dx / 144f + dy * dy / 196f <= 1f;
                float ix = x - 1f;
                bool dentro = ix * ix / 100f + dy * dy / 150f <= 1f;
                if (!fora || dentro) continue;
                float borda = dx * dx / 144f + dy * dy / 196f;
                t.P(x, y, borda > 0.8f ? C(255, 255, 255) : C(200, 225, 255, 230));
            }
        return t.Sprite(new Vector2(0.5f, 0.5f));
    }

    // Bolinha de Qi do cajado (tirinho).
    private static Sprite CriarBola()
    {
        var t = new Tela(9, 9);
        for (int x = 0; x < 9; x++)
            for (int y = 0; y < 9; y++)
            {
                float d = (x - 4f) * (x - 4f) + (y - 4f) * (y - 4f);
                if (d <= 4f) t.P(x, y, C(255, 255, 255));
                else if (d <= 10f) t.P(x, y, C(200, 225, 255, 230));
                else if (d <= 17f) t.P(x, y, C(120, 170, 240, 120));
            }
        t.P(3, 5, C(255, 255, 255));
        return t.Sprite(new Vector2(0.5f, 0.5f));
    }

    // Espinho de terra em 3/4: rocha marrom com face clara à esquerda, pivô na base.
    private static Sprite CriarEspinho()
    {
        var t = new Tela(12, 22);
        Color32 claro = C(176, 136, 92), meio = C(132, 96, 62), escuro = C(88, 62, 40);
        for (int y = 0; y < 20; y++)
        {
            int meia = Mathf.RoundToInt(Mathf.Lerp(4.5f, 0f, y / 19f));
            for (int x = 6 - meia; x <= 5 + meia; x++) t.P(x, y + 1, x < 5 ? claro : x == 5 ? meio : escuro);
        }
        t.Contornar(C(54, 36, 24));
        for (int x = 1; x <= 10; x++) t.P(x, 0, C(70, 50, 34, 160));   // terra em volta da base
        return t.Sprite(new Vector2(0.5f, 0f));
    }

    // Lâmina de metal (aponta para +x).
    private static Sprite CriarLamina()
    {
        var t = new Tela(14, 6);
        for (int x = 1; x <= 12; x++)
        {
            int h = x < 9 ? 2 : 12 - x;
            for (int y = 3 - h / 2; y <= 2 + (h + 1) / 2; y++) t.P(x, y, y >= 3 ? C(236, 240, 248) : C(160, 170, 188));
        }
        t.Contornar(C(70, 76, 92));
        return t.Sprite(new Vector2(0.5f, 0.5f));
    }

    // Onda de água (arco virado para +x).
    private static Sprite CriarOnda()
    {
        var t = new Tela(14, 26);
        for (int x = 0; x < 14; x++)
            for (int y = 0; y < 26; y++)
            {
                float dx = x - 1f, dy = y - 12.5f;
                float r = Mathf.Sqrt(dx * dx + dy * dy * 0.45f);
                if (r > 8f && r < 12f) t.P(x, y, r > 10.6f ? C(230, 245, 255) : r > 9.2f ? C(110, 180, 235) : C(60, 120, 200));
            }
        t.Contornar(C(30, 70, 140));
        return t.Sprite(new Vector2(0.3f, 0.5f));
    }

    // Raízes saindo do chão (pivô no meio da base).
    private static Sprite CriarRaiz()
    {
        var t = new Tela(16, 14);
        Color32 claro = C(150, 112, 60), escuro = C(96, 66, 34), folha = C(110, 190, 90);
        int[][] tracos = { new[] { 3, 0, 1, 9 }, new[] { 8, 0, 9, 12 }, new[] { 12, 0, 14, 8 }, new[] { 6, 0, 4, 6 } };
        foreach (int[] r in tracos)
            for (int i = 0; i <= 12; i++)
            {
                float k = i / 12f;
                int x = Mathf.RoundToInt(Mathf.Lerp(r[0], r[2], k) + Mathf.Sin(k * 6f) * 0.8f), y = Mathf.RoundToInt(Mathf.Lerp(r[1], r[3], k));
                t.P(x, y, claro); t.P(x + 1, y, escuro);
            }
        t.P(9, 12, folha); t.P(10, 12, folha); t.P(1, 9, folha); t.P(14, 8, folha);
        t.Contornar(C(52, 34, 18));
        return t.Sprite(new Vector2(0.5f, 0.1f));
    }

    // Lâmina comprida do Corte do Céu (aponta para +x; esticada no jogo).
    private static Sprite CriarLaminaCeu()
    {
        var t = new Tela(32, 9);
        for (int x = 0; x < 32; x++)
        {
            int meia = x < 28 ? 3 : 31 - x;
            for (int y = 4 - meia; y <= 4 + meia; y++) t.P(x, y, Mathf.Abs(y - 4) <= 1 ? C(255, 255, 255) : C(190, 220, 255, 210));
        }
        return t.Sprite(new Vector2(0f, 0.5f));
    }

    // Fênix de fogo (2 quadros de asa), voando para baixo-direita; pivô no meio.
    private static Sprite CriarFenix(int quadro)
    {
        var t = new Tela(32, 26);
        Color32 brasa = C(255, 230, 120), fogo = C(255, 150, 50), fundo = C(214, 70, 34);
        // Corpo e cabeça.
        for (int x = 11; x <= 20; x++) for (int y = 10; y <= 15; y++) if ((x - 15.5f) * (x - 15.5f) / 25f + (y - 12.5f) * (y - 12.5f) / 9f <= 1f) t.P(x, y, y > 12 ? brasa : fogo);
        for (int x = 19; x <= 23; x++) for (int y = 14; y <= 18; y++) if ((x - 21f) * (x - 21f) + (y - 16f) * (y - 16f) <= 4.5f) t.P(x, y, brasa);
        t.P(24, 16, C(255, 200, 80)); t.P(25, 16, C(200, 90, 30)); t.P(21, 17, C(60, 20, 20));
        // Asas (sobem ou descem conforme o quadro).
        int sobe = quadro == 0 ? 1 : -1;
        for (int i = 0; i < 11; i++)
        {
            int x = 15 - i, y0 = 13 + sobe * i / 2;
            for (int y = y0; y <= y0 + 3 - i / 4; y++) t.P(x, y, i > 7 ? fundo : fogo);
            int x2 = 16 + i / 2, y2 = 14 + sobe * (i + 1) / 2 + 2;
            t.P(x2, y2, i > 7 ? fundo : brasa);
        }
        // Cauda de chamas.
        for (int i = 0; i < 10; i++) { t.P(10 - i, 10 - i / 2, fogo); t.P(10 - i, 11 - i / 2, i > 5 ? fundo : brasa); t.P(9 - i, 8 - i / 2, fundo); }
        t.Contornar(C(120, 30, 20));
        return t.Sprite(new Vector2(0.5f, 0.5f));
    }

    // ------------------------------------------------------------------
    // Ícones das armas das escolas (hotbar)
    // ------------------------------------------------------------------

    // Faixas de punho: mão enfaixada em 3/4, faixa creme com a ponta vermelha solta.
    private static Sprite CriarIconePunhos()
    {
        var t = new Tela(16, 16);
        Color32 faixa = C(236, 226, 200), faixaSombra = C(190, 176, 146), pele = C(239, 199, 174), peleClara = C(254, 235, 216), vermelho = C(196, 52, 46);
        for (int x = 4; x <= 11; x++) for (int y = 4; y <= 11; y++) t.P(x, y, pele);
        for (int x = 4; x <= 11; x++) t.P(x, 11, peleClara);
        for (int y = 5; y <= 10; y += 2) for (int x = 4; x <= 11; x++) t.P(x, y, x > 9 ? faixaSombra : faixa);   // voltas da faixa
        for (int y = 2; y <= 4; y++) for (int x = 5; x <= 10; x++) t.P(x, y, y == 4 ? faixa : faixaSombra);    // punho
        t.P(8, 11, C(217, 158, 134)); t.P(6, 11, C(217, 158, 134));   // vãos dos dedos
        t.P(12, 6, vermelho); t.P(13, 5, vermelho); t.P(13, 4, vermelho); t.P(14, 3, C(150, 36, 32));
        t.Contornar(C(70, 46, 40));
        return t.Sprite(new Vector2(0.5f, 0.5f));
    }

    // Cajado dos Cinco Elementos: madeira na diagonal e a joia azul no alto.
    private static Sprite CriarIconeCajado()
    {
        var t = new Tela(16, 16);
        for (int i = 0; i < 11; i++)
        {
            int x = 2 + i, y = 2 + i;
            t.P(x, y, C(168, 116, 64)); t.P(x + 1, y, C(122, 80, 42));
        }
        for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) if (Mathf.Abs(a) + Mathf.Abs(b) <= 2) t.P(12 + a, 12 + b, Mathf.Abs(a) + Mathf.Abs(b) <= 1 ? C(150, 205, 255) : C(52, 92, 160));
        t.P(11, 13, C(255, 255, 255));
        t.Contornar(C(40, 28, 30));
        return t.Sprite(new Vector2(0.5f, 0.5f));
    }
}
