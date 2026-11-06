using System.Collections.Generic;
using UnityEngine;

// Desenho dos moradores em pixel art, gerado em código a partir da Aparencia
// (mesma escala da jogadora: 20x36 px a 16 px por unidade, pés embaixo).
// Para cada direção (0 baixo, 1 cima, 2 lado direito; o esquerdo é espelhado)
// há 4 quadros de caminhada; o quadro 0 é o parado.
public static class ArteNpc
{
    private const int L = 20, A = 36, PPU = 16;
    private static readonly Dictionary<string, Sprite[][]> cache = new Dictionary<string, Sprite[][]>();

    public static Sprite[][] Quadros(DadosNpc npc)
    {
        if (cache.TryGetValue(npc.Id, out Sprite[][] pronto)) return pronto;
        var dirs = new Sprite[3][];
        for (int d = 0; d < 3; d++)
        {
            dirs[d] = new Sprite[4];
            for (int f = 0; f < 4; f++) dirs[d][f] = Desenhar(npc.Aparencia, d, f);
        }
        cache[npc.Id] = dirs;
        return dirs;
    }

    private static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);
    private static Color32 Escuro(Color32 c, float k) => new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a);

    private static Sprite Desenhar(Aparencia ap, int dir, int quadro)
    {
        var px = new Color32[L * A];
        void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < L && y < A) px[y * L + x] = c; }
        bool Opaco(int x, int y) => x >= 0 && y >= 0 && x < L && y < A && px[y * L + x].a > 0;

        int passo = new[] { 0, 1, 0, -1 }[quadro];
        int bob = passo != 0 ? 1 : 0;   // o corpo sobe 1 px no meio da passada
        bool lado = dir == 2, costas = dir == 1;
        Color32 sapato = new Color32(42, 32, 30, 255);
        Color32 roupaClara = Mix(ap.Roupa, new Color32(255, 255, 255, 255), 0.18f), roupaEscura = Escuro(ap.Roupa, 0.72f);

        // Espada nas costas: a bainha cruza o corpo e o punho sai pelo ombro.
        void Espada()
        {
            if (!ap.Espada) return;
            Color32 bainha = new Color32(58, 40, 30, 255), ouro = new Color32(224, 180, 82, 255), punho = new Color32(150, 40, 34, 255);
            for (int i = 0; i <= 18; i++)
            {
                int x = 3 + i * 13 / 18, y = 6 + i + bob;
                P(x, y, bainha); P(x + 1, y, Escuro(bainha, 0.7f));
            }
            P(3, 6 + bob, ouro); P(4, 6 + bob, ouro);
            P(15, 25 + bob, ouro); P(16, 25 + bob, ouro); P(17, 24 + bob, ouro);
            for (int i = 0; i < 4; i++) P(17 + i / 2, 26 + i + bob, punho);
            P(19, 30 + bob, ouro);
        }

        if (!costas) Espada();

        // Sapatos.
        if (lado)
        {
            for (int x = 8; x <= 10; x++) P(x + passo, 1 + (passo > 0 ? 1 : 0), sapato);
            for (int x = 10; x <= 12; x++) P(x - passo, 1 + (passo < 0 ? 1 : 0), Escuro(sapato, 0.8f));
        }
        else
        {
            for (int x = 7; x <= 8; x++) { P(x, 1 + (passo > 0 ? 1 : 0), sapato); P(x, 2 + (passo > 0 ? 1 : 0), sapato); }
            for (int x = 11; x <= 12; x++) { P(x, 1 + (passo < 0 ? 1 : 0), sapato); P(x, 2 + (passo < 0 ? 1 : 0), sapato); }
        }

        // Hanfu (mais largo embaixo), com volume: luz à esquerda, sombra à direita.
        for (int y = 3; y <= 17; y++)
        {
            float t = (y - 3) / 14f;
            int meia = lado ? 4 : Mathf.RoundToInt(Mathf.Lerp(6f, 5f, t));
            int x0 = 10 - meia, x1 = 9 + meia;
            for (int x = x0; x <= x1; x++)
            {
                Color32 c = x <= x0 + 1 ? roupaClara : x >= x1 - 1 ? roupaEscura : ap.Roupa;
                if (y == 3) c = ap.Barra;
                P(x, y + bob, c);
            }
        }
        // Faixa na cintura.
        for (int x = lado ? 6 : 5; x <= (lado ? 13 : 14); x++) { P(x, 10 + bob, ap.Faixa); P(x, 11 + bob, ap.Faixa); }
        // Gola cruzada (frente) / gola alta (costas).
        if (!costas && !lado)
        {
            for (int i = 0; i <= 5; i++) P(13 - i, 17 - i + bob, ap.Barra);
            for (int x = 6; x <= 13; x++) P(x, 17 + bob, ap.Barra);
        }
        else if (lado)
        {
            for (int i = 0; i <= 4; i++) P(13 - (i / 2), 17 - i + bob, ap.Barra);
        }
        else
        {
            for (int x = 7; x <= 12; x++) P(x, 17 + bob, ap.Barra);
        }

        // Mangas e mãos (balançam ao contrário das pernas).
        Color32 manga = Escuro(ap.Roupa, 0.85f);
        if (lado)
        {
            int dx = -passo;
            for (int y = 10; y <= 16; y++) for (int x = 9; x <= 11; x++) P(x + dx, y + bob, manga);
            P(10 + dx, 9 + bob, ap.Pele); P(11 + dx, 9 + bob, ap.Pele);
        }
        else
        {
            int dyE = passo > 0 ? 1 : 0, dyD = passo < 0 ? 1 : 0;
            for (int y = 9; y <= 16; y++) { P(3, y + bob + dyE, manga); P(4, y + bob + dyE, manga); P(15, y + bob + dyD, manga); P(16, y + bob + dyD, manga); }
            if (!costas)
            {
                P(3, 8 + bob + dyE, ap.Pele); P(4, 8 + bob + dyE, ap.Pele);
                P(15, 8 + bob + dyD, ap.Pele); P(16, 8 + bob + dyD, ap.Pele);
            }
        }

        // Pescoço e cabeça.
        P(9, 18 + bob, Escuro(ap.Pele, 0.85f)); P(10, 18 + bob, Escuro(ap.Pele, 0.85f));
        float cx = lado ? 10.5f : 10f, cy = 24.5f + bob;
        for (int x = 0; x < L; x++)
            for (int y = 18; y < A; y++)
            {
                float nx = (x + 0.5f - cx) / 5.5f, ny = (y + 0.5f - cy) / 5.8f;
                if (nx * nx + ny * ny <= 1f) P(x, y, nx < -0.45f ? Mix(ap.Pele, new Color32(255, 240, 230, 255), 0.25f) : nx > 0.5f ? Escuro(ap.Pele, 0.9f) : ap.Pele);
            }

        int b = bob;
        Color32 olho = new Color32(30, 22, 22, 255);
        switch (ap.Penteado)
        {
            case Penteado.Capuz:
                // Capuz cobrindo tudo, rosto na sombra, só os olhos brilhando.
                for (int x = 0; x < L; x++)
                    for (int y = 17; y < A; y++)
                    {
                        float nx = (x + 0.5f - cx) / 6.3f, ny = (y + 0.5f - (cy + 0.6f)) / 6.8f;
                        if (nx * nx + ny * ny <= 1f) P(x, y, nx < -0.4f ? roupaClara : nx > 0.45f ? roupaEscura : ap.Roupa);
                    }
                if (!costas)
                {
                    int fx0 = lado ? 9 : 7, fx1 = lado ? 14 : 13;
                    for (int x = fx0; x <= fx1; x++) for (int y = 20; y <= 25; y++) P(x, y + b, new Color32(30, 26, 32, 255));
                    Color32 brilho = new Color32(190, 215, 255, 255);
                    if (lado) P(13, 23 + b, brilho); else { P(8, 23 + b, brilho); P(12, 23 + b, brilho); }
                }
                break;

            case Penteado.ChapeuPalha:
                Cabelo(costas, lado, ap, cx, cy, b, P);
                Color32 palha = new Color32(214, 180, 100, 255), palhaEscura = new Color32(160, 126, 62, 255);
                for (int y = 27; y <= 33; y++)
                {
                    int meia = Mathf.RoundToInt((33 - y) * 1.45f);
                    for (int x = 10 - meia; x <= 9 + meia; x++) P(x, y + b, (x + y) % 3 == 0 ? palhaEscura : palha);
                }
                break;

            default:
                Cabelo(costas, lado, ap, cx, cy, b, P);
                if (ap.Penteado == Penteado.Coque) Bola(10f, 31.5f + b, 2.2f, ap.Cabelo, P);
                if (ap.Penteado == Penteado.CoqueDuplo) { Bola(5.5f, 30f + b, 1.9f, ap.Cabelo, P); Bola(14.5f, 30f + b, 1.9f, ap.Cabelo, P); }
                if (ap.Penteado == Penteado.Topete) { for (int x = 9; x <= 11; x++) { P(x, 31 + b, ap.Cabelo); P(x, 32 + b, ap.Cabelo); } P(10, 30 + b, ap.Faixa); }
                break;
        }

        // Rosto (de frente ou de lado).
        if (!costas && ap.Penteado != Penteado.Capuz)
        {
            if (lado)
            {
                P(13, 24 + b, olho); P(13, 23 + b, olho);
                P(14, 21 + b, Escuro(ap.Pele, 0.8f));
            }
            else
            {
                P(8, 24 + b, olho); P(8, 23 + b, olho); P(12, 24 + b, olho); P(12, 23 + b, olho);
                P(10, 21 + b, Escuro(ap.Pele, 0.75f));
                if (ap.Mulher) { P(7, 22 + b, new Color32(240, 150, 150, 255)); P(13, 22 + b, new Color32(240, 150, 150, 255)); }
            }
        }

        // Barba branca de ancião.
        if (ap.Barba && !costas)
        {
            Color32 barba = ap.Penteado == Penteado.Capuz ? new Color32(230, 230, 224, 255) : ap.Cabelo;
            int bx = lado ? 12 : 10;
            for (int y = 16; y <= 20; y++)
            {
                int meia = Mathf.Max(0, (y - 16) / 2 + 1);
                for (int x = bx - meia; x <= bx + meia - (lado ? 1 : 0); x++) P(x, y + b, barba);
            }
        }

        if (costas) Espada();

        // Contorno e sombra no chão.
        var contorno = new List<int>();
        for (int x = 0; x < L; x++)
            for (int y = 0; y < A; y++)
                if (!Opaco(x, y) && (Opaco(x - 1, y) || Opaco(x + 1, y) || Opaco(x, y - 1) || Opaco(x, y + 1))) contorno.Add(y * L + x);
        foreach (int i in contorno) px[i] = new Color32(28, 18, 16, 255);
        for (int x = 0; x < L; x++)
            for (int y = 0; y < 4; y++)
            {
                float nx = (x + 0.5f - 10f) / 5.5f, ny = (y + 0.5f - 1.5f) / 1.4f;
                if (nx * nx + ny * ny <= 1f && !Opaco(x, y)) px[y * L + x] = new Color32(0, 0, 0, 80);
            }

        var tex = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, L, A), new Vector2(0.5f, 1.5f / A), PPU);
    }

    // Cabelo: cobre o topo da cabeça (de frente, franja nos lados; de costas,
    // a cabeça toda; de lado, a parte de trás).
    private static void Cabelo(bool costas, bool lado, Aparencia ap, float cx, float cy, int b, System.Action<int, int, Color32> P)
    {
        if (ap.Penteado == Penteado.Careca)
        {
            P(8, 29 + b, Mix(ap.Pele, new Color32(255, 255, 255, 255), 0.4f));
            return;
        }
        Color32 claro = Mix(ap.Cabelo, new Color32(255, 255, 255, 255), 0.2f);
        for (int x = 0; x < L; x++)
            for (int y = 18; y < A; y++)
            {
                float nx = (x + 0.5f - cx) / 5.9f, ny = (y + 0.5f - cy) / 6.2f;
                if (nx * nx + ny * ny > 1f) continue;
                bool topo = y >= Mathf.RoundToInt(cy) + 2;
                bool franja = !lado && !costas && y >= Mathf.RoundToInt(cy) && (x <= 6 || x >= 13);
                bool atras = lado && x <= 9 && y >= Mathf.RoundToInt(cy) - 3;
                if (costas || topo || franja || atras) P(x, y, ny > 0.6f && nx < 0f ? claro : ap.Cabelo);
            }
        if (ap.Penteado == Penteado.Longo)
        {
            int[] colunas = costas ? new[] { 5, 6, 7, 8, 9, 10, 11, 12, 13, 14 } : lado ? new[] { 6, 7, 8 } : new[] { 4, 15 };
            foreach (int x in colunas)
                for (int y = 16; y <= 24; y++) P(x, y + b, ap.Cabelo);
        }
    }

    private static void Bola(float cx, float cy, float r, Color32 cor, System.Action<int, int, Color32> P)
    {
        for (int x = 0; x < L; x++)
            for (int y = 0; y < A; y++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r * r) P(x, y, cor);
            }
    }
}
