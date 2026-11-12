using UnityEngine;

// Desenhos pequenos dos efeitos de estado da masmorra, feitos em memória na
// primeira vez que são pedidos (PPU 16, Point, como o resto do jogo):
//  - teia presa nos pés da jogadora e a bola de teia que a aranha atira;
//  - raio (2 quadros, pivô embaixo, onde ele cai);
//  - poça tóxica (cusparada do sapo, chuva de veneno da serpente).
// Luz de cima/esquerda e a borda na cor escura do próprio efeito.
public static class ArteEfeitos
{
    private static Sprite teia, bolaTeia, pocaToxica;
    private static Sprite[] raio;

    public static Sprite Teia => teia != null ? teia : (teia = CriarTeia());
    public static Sprite BolaTeia => bolaTeia != null ? bolaTeia : (bolaTeia = CriarBolaTeia());
    public static Sprite PocaToxica => pocaToxica != null ? pocaToxica : (pocaToxica = CriarPocaToxica());
    public static Sprite[] Raio => raio != null && raio[0] != null ? raio : (raio = new[] { CriarRaio(3), CriarRaio(11) });

    // Tela com y de cima para baixo (mais fácil de pensar), vira sprite no fim.
    private class Tela
    {
        public readonly int W, H;
        private readonly Color32[] px;
        public Tela(int w, int h) { W = w; H = h; px = new Color32[w * h]; }

        public void Set(int x, int y, Color32 c)
        {
            if (x >= 0 && y >= 0 && x < W && y < H) px[(H - 1 - y) * W + x] = c;
        }

        public bool Vazio(int x, int y) => x < 0 || y < 0 || x >= W || y >= H || px[(H - 1 - y) * W + x].a == 0;

        // Linha de Bresenham.
        public void Linha(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            while (true)
            {
                Set(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        // Contorno de 1 pixel em volta do que já foi desenhado.
        public void Contorno(Color32 c)
        {
            var marcar = new System.Collections.Generic.List<Vector2Int>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if (Vazio(x, y) && (!Vazio(x - 1, y) || !Vazio(x + 1, y) || !Vazio(x, y - 1) || !Vazio(x, y + 1)))
                        marcar.Add(new Vector2Int(x, y));
            foreach (Vector2Int p in marcar) Set(p.x, p.y, c);
        }

        public Sprite Sprite(string nome, Vector2 pivo)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = nome
            };
            tex.SetPixels32(px);
            tex.Apply();
            Sprite s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, W, H), pivo, 16f);
            s.name = nome;
            return s;
        }
    }

    private static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    // Teia vista de cima e achatada (está no chão em volta dos pés): 8 fios
    // saindo do meio e 2 voltas. Os fios têm um pixel de sombra embaixo.
    private static Sprite CriarTeia()
    {
        var t = new Tela(32, 18);
        int cx = 16, cy = 9;
        Color32 fio = C(236, 236, 246), sombra = C(150, 150, 172, 200), escuro = C(92, 92, 116, 170);

        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f + 0.2f;
            int x = cx + Mathf.RoundToInt(Mathf.Cos(a) * 14f), y = cy + Mathf.RoundToInt(Mathf.Sin(a) * 7.5f);
            t.Linha(cx, cy + 1, x, y + 1, sombra);
        }
        foreach (float k in new[] { 0.45f, 0.85f })
        {
            for (int i = 0; i < 8; i++)
            {
                float a0 = i * Mathf.PI / 4f + 0.2f, a1 = (i + 1) * Mathf.PI / 4f + 0.2f;
                int x0 = cx + Mathf.RoundToInt(Mathf.Cos(a0) * 14f * k), y0 = cy + Mathf.RoundToInt(Mathf.Sin(a0) * 7.5f * k);
                int x1 = cx + Mathf.RoundToInt(Mathf.Cos(a1) * 14f * k), y1 = cy + Mathf.RoundToInt(Mathf.Sin(a1) * 7.5f * k);
                t.Linha(x0, y0 + 1, x1, y1 + 1, sombra);
                t.Linha(x0, y0, x1, y1, i < 4 ? sombra : fio);   // a metade de cima pega mais luz
            }
        }
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI / 4f + 0.2f;
            int x = cx + Mathf.RoundToInt(Mathf.Cos(a) * 14f), y = cy + Mathf.RoundToInt(Mathf.Sin(a) * 7.5f);
            t.Linha(cx, cy, x, y, fio);
        }
        t.Set(cx, cy, C(255, 255, 255));
        t.Contorno(escuro);
        return t.Sprite("Teia", new Vector2(0.5f, 0.5f));
    }

    // Bolinha de teia enrolada, com fios soltos atrás (voa para a direita).
    private static Sprite CriarBolaTeia()
    {
        var t = new Tela(14, 10);
        for (int y = 0; y < 10; y++)
            for (int x = 4; x < 14; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(9f, 5f));
                if (d > 3.6f) continue;
                bool luz = x + y < 12;
                t.Set(x, y, luz ? C(246, 246, 252) : C(196, 196, 214));
            }
        t.Set(8, 3, C(255, 255, 255));
        t.Linha(0, 3, 5, 4, C(220, 220, 236));
        t.Linha(1, 7, 5, 6, C(200, 200, 220));
        t.Contorno(C(96, 96, 122));
        return t.Sprite("Bola_Teia", new Vector2(0.5f, 0.5f));
    }

    // Poça tóxica: verde-limão com borda escura, brilho em cima à esquerda e bolhas.
    private static Sprite CriarPocaToxica()
    {
        var t = new Tela(28, 13);
        float rx = 12.5f, ry = 5f;
        for (int y = 0; y < 13; y++)
            for (int x = 0; x < 28; x++)
            {
                float dx = (x + 0.5f - 14f) / rx, dy = (y + 0.5f - 6.5f) / ry;
                float d = dx * dx + dy * dy;
                if (d > 1f) continue;
                Color32 c = d > 0.72f ? C(72, 120, 30) : C(130, 204, 44);
                if (d < 0.35f && dx < 0.1f && dy < 0f) c = C(176, 236, 80);
                t.Set(x, y, c);
            }
        t.Linha(8, 4, 12, 4, C(226, 255, 160));
        foreach (Vector2Int b in new[] { new Vector2Int(17, 5), new Vector2Int(10, 8), new Vector2Int(20, 8) })
        {
            t.Set(b.x, b.y, C(226, 255, 160));
            t.Set(b.x + 1, b.y + 1, C(72, 120, 30));
        }
        t.Contorno(C(40, 66, 20));
        return t.Sprite("Poca_Toxica", new Vector2(0.5f, 0.5f));
    }

    // Raio de 7 unidades de altura que cai do céu: miolo branco, brilho azul
    // claro e borda azul escura, em ziguezague. Pivô no pé (onde ele bate).
    private static Sprite CriarRaio(int semente)
    {
        const int w = 18, h = 112;
        var t = new Tela(w, h);
        var sorteio = new System.Random(semente);
        int x = w / 2, y = 0;
        var pontos = new System.Collections.Generic.List<Vector2Int> { new Vector2Int(x, y) };
        while (y < h - 6)
        {
            y = Mathf.Min(h - 6, y + 8 + sorteio.Next(7));
            x = Mathf.Clamp(x + sorteio.Next(-4, 5), 4, w - 5);
            pontos.Add(new Vector2Int(x, y));
        }
        pontos.Add(new Vector2Int(w / 2, h - 3));

        Color32 brilho = C(170, 226, 255), miolo = C(255, 255, 240);
        for (int i = 1; i < pontos.Count; i++)
            for (int k = -1; k <= 1; k++)
                t.Linha(pontos[i - 1].x + k, pontos[i - 1].y, pontos[i].x + k, pontos[i].y, brilho);
        for (int i = 1; i < pontos.Count; i++)
            t.Linha(pontos[i - 1].x, pontos[i - 1].y, pontos[i].x, pontos[i].y, miolo);

        // Galhinho no meio e o estalo no chão.
        Vector2Int meio = pontos[pontos.Count / 2];
        t.Linha(meio.x, meio.y, meio.x + (meio.x < w / 2 ? 5 : -5), meio.y + 7, brilho);
        for (int i = -4; i <= 4; i++) t.Set(w / 2 + i, h - 2, Mathf.Abs(i) < 2 ? miolo : brilho);
        t.Linha(w / 2 - 4, h - 4, w / 2 - 7, h - 7, brilho);
        t.Linha(w / 2 + 4, h - 4, w / 2 + 7, h - 7, brilho);
        t.Contorno(C(60, 110, 220, 220));
        return t.Sprite("Raio_" + semente, new Vector2(0.5f, 1.5f / h));
    }
}
