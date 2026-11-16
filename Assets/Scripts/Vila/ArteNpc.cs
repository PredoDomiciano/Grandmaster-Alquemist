using System.Collections.Generic;
using UnityEngine;

// Desenho dos moradores em pixel art, gerado em código a partir da Aparencia.
// Mesmo formato da jogadora (20x36 px a 16 px por unidade) e as mesmas
// proporções chibi dela: cabeça grande (quase metade da altura), olhos de
// 2 px com íris e brilho, franja e mechas, roupa em camadas (túnica clara por
// dentro, roupa aberta por fora, cinto), botas, e contorno escuro na cor de
// cada parte (não preto chapado). Luz de cima/esquerda.
// Para cada direção (0 baixo, 1 cima, 2 lado direito; o esquerdo é espelhado)
// há 4 quadros de caminhada; o quadro 0 é o parado. Pés embaixo (pivô).
public static class ArteNpc
{
    private const int L = 20, A = 36, PPU = 16;
    private static readonly Dictionary<string, Sprite[][]> cache = new Dictionary<string, Sprite[][]>();

    public static Sprite[][] Quadros(DadosNpc npc)
    {
        // Quadros criados no Play são apagados ao sair dele, mas o cache (estático) continua: confere antes de usar.
        if (cache.TryGetValue(npc.Id, out Sprite[][] pronto) && pronto[0][0] != null) return pronto;
        Sprite[][] doGerador = DoGerador(npc.Id);
        if (doGerador != null) { cache[npc.Id] = doGerador; return doGerador; }
        var dirs = new Sprite[3][];
        for (int d = 0; d < 3; d++)
        {
            dirs[d] = new Sprite[4];
            for (int f = 0; f < 4; f++) dirs[d][f] = Desenhar(npc.Aparencia, d, f);
        }
        cache[npc.Id] = dirs;
        return dirs;
    }

    // Moradores desenhados pelo gerador Docs/Moradores/gerador/moradores.js (a partir dos dois personagens
    // principais novos): Resources/Moradores/<id> Down|Up|Right.png, 4 quadros lado a lado na mesma ordem
    // daqui (parado, um pé, parado, outro pé). Se faltar alguma folha, o morador é desenhado aqui como antes.
    // Os pés ficam 2 px acima da borda de baixo; o mestre dos elementos é mais alto (quadro de 40 px).
    private static Sprite[][] DoGerador(string id)
    {
        string[] vistas = { "Down", "Up", "Right" };   // 0 baixo, 1 cima, 2 lado direito (o esquerdo é espelhado)
        var dirs = new Sprite[3][];
        for (int d = 0; d < 3; d++)
        {
            Texture2D tex = Resources.Load<Texture2D>("Moradores/" + id + " " + vistas[d]);
            if (tex == null) return null;
            tex.filterMode = FilterMode.Point;
            int w = tex.width / 4, h = tex.height;
            dirs[d] = new Sprite[4];
            for (int f = 0; f < 4; f++)
                dirs[d][f] = Sprite.Create(tex, new Rect(f * w, 0, w, h), new Vector2(0.5f, 2.5f / h), PPU);
        }
        return dirs;
    }

    private static Color32 Mix(Color32 a, Color32 b, float t) => Color32.Lerp(a, b, t);
    private static Color32 Escuro(Color32 c, float k) => new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
    private static Color32 Claro(Color32 c, float t) => Mix(c, new Color32(255, 255, 255, 255), t);

    // Tela de pintura de um quadro.
    private class Tela
    {
        public readonly Color32[] Px = new Color32[L * A];
        public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < L && y < A) Px[y * L + x] = c; }
        public bool Opaco(int x, int y) => x >= 0 && y >= 0 && x < L && y < A && Px[y * L + x].a > 0;
        public Color32 Ler(int x, int y) => Px[y * L + x];

        // Elipse com volume: claro à esquerda/em cima, escuro à direita/embaixo.
        public void Volume(float cx, float cy, float rx, float ry, Color32 cor, System.Func<int, int, bool> filtro = null)
        {
            Color32 claro = Claro(cor, 0.18f), escuro = Escuro(cor, 0.78f);
            for (int x = 0; x < L; x++)
                for (int y = 0; y < A; y++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny > 1f || (filtro != null && !filtro(x, y))) continue;
                    float luz = -0.6f * nx + 0.5f * ny;
                    P(x, y, luz > 0.45f ? claro : luz < -0.4f ? escuro : cor);
                }
        }

        public void Ret(int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) P(x, y, c);
        }
    }

    private static Sprite Desenhar(Aparencia ap, int dir, int quadro)
    {
        var t = new Tela();
        int passo = new[] { 0, 1, 0, -1 }[quadro];
        int b = passo != 0 ? 1 : 0;   // o corpo sobe 1 px no meio da passada
        bool lado = dir == 2, costas = dir == 1, frente = dir == 0;

        Color32 bota = new Color32(64, 40, 34, 255);
        Color32 calca = Escuro(ap.Faixa, 0.9f);
        Color32 roupa = ap.Roupa, roupaClara = Claro(ap.Roupa, 0.2f), roupaEscura = Escuro(ap.Roupa, 0.72f);
        Color32 dentro = ap.Barra;   // túnica de baixo / barra
        Color32 pele = ap.Pele, peleSombra = Escuro(ap.Pele, 0.86f);

        if (!costas) Espada(t, ap, b, false);
        if (costas) Cajado(t, ap, b);

        // ---------------- Pernas e botas ----------------
        if (lado)
        {
            // Uma perna à frente, outra atrás.
            int f = passo, tr = -passo;
            t.Ret(9 + tr, 2, 10 + tr, 5, Escuro(calca, 0.8f));
            t.Ret(8 + tr, 1 + (tr < 0 ? 1 : 0), 10 + tr, 2 + (tr < 0 ? 1 : 0), Escuro(bota, 0.8f));
            t.Ret(10 + f, 2, 11 + f, 5, calca);
            t.Ret(10 + f, 1 + (f < 0 ? 1 : 0), 12 + f, 2 + (f < 0 ? 1 : 0), bota);
        }
        else
        {
            int sobeE = passo > 0 ? 1 : 0, sobeD = passo < 0 ? 1 : 0;
            t.Ret(7, 2 + sobeE, 8, 5, calca);
            t.Ret(11, 2 + sobeD, 12, 5, Escuro(calca, 0.85f));
            t.Ret(6, 1 + sobeE, 8, 2 + sobeE, bota);
            t.Ret(11, 1 + sobeD, 13, 2 + sobeD, Escuro(bota, 0.85f));
        }

        // ---------------- Corpo (roupa em camadas) ----------------
        int topoCorpo = 17 + b, baseCorpo = 5 + b;
        if (lado)
        {
            for (int y = baseCorpo; y <= topoCorpo; y++)
            {
                int x0 = y < baseCorpo + 3 ? 6 : 7, x1 = y < baseCorpo + 3 ? 14 : 13;
                for (int x = x0; x <= x1; x++)
                {
                    Color32 c = x == x0 ? roupaClara : x >= x1 - 1 ? roupaEscura : roupa;
                    t.P(x, y, c);
                }
            }
            // Frente da túnica aparecendo na lateral e barra.
            for (int y = baseCorpo; y <= topoCorpo - 2; y++) t.P(13, y, dentro);
            t.Ret(6, baseCorpo, 14, baseCorpo, Escuro(dentro, 0.85f));
            // Cinto.
            t.Ret(7, 10 + b, 13, 11 + b, ap.Faixa);
            t.P(13, 10 + b, Claro(ap.Faixa, 0.3f));
        }
        else
        {
            for (int y = baseCorpo; y <= topoCorpo; y++)
            {
                int abre = y < baseCorpo + 3 ? 1 : 0;   // barra mais larga
                int x0 = 5 - abre, x1 = 14 + abre;
                for (int x = x0; x <= x1; x++)
                {
                    Color32 c = x <= x0 ? roupaClara : x >= x1 - 1 ? roupaEscura : roupa;
                    t.P(x, y, c);
                }
            }
            if (frente)
            {
                // Túnica clara no meio (a roupa de fora fica aberta) e gola em V.
                for (int y = baseCorpo; y <= topoCorpo; y++)
                    for (int x = 8; x <= 11; x++) t.P(x, y, x <= 9 ? dentro : Escuro(dentro, 0.9f));
                t.P(8, topoCorpo, roupaClara); t.P(9, topoCorpo - 1, roupaClara);
                t.P(11, topoCorpo, roupaEscura); t.P(10, topoCorpo - 1, roupaEscura);
                t.P(9, topoCorpo, Escuro(pele, 0.9f)); t.P(10, topoCorpo, Escuro(pele, 0.9f));   // pescoço
            }
            else
            {
                // Costas: costura no meio e barra.
                for (int y = baseCorpo + 1; y <= topoCorpo - 2; y++) t.P(10, y, Escuro(roupa, 0.85f));
                t.Ret(7, topoCorpo, 12, topoCorpo, dentro);
            }
            t.Ret(4, baseCorpo, 15, baseCorpo, Escuro(dentro, 0.85f));   // barra
            // Cinto com nó.
            t.Ret(5, 10 + b, 14, 11 + b, ap.Faixa);
            if (frente) { t.P(9, 10 + b, Claro(ap.Faixa, 0.35f)); t.P(10, 11 + b, Claro(ap.Faixa, 0.35f)); t.P(10, 9 + b, ap.Faixa); }
        }

        // ---------------- Mangas e mãos ----------------
        if (lado)
        {
            int dx = -passo;
            t.Ret(9 + dx, 9 + b, 11 + dx, 16 + b, Escuro(roupa, 0.88f));
            t.Ret(9 + dx, 9 + b, 9 + dx, 16 + b, roupa);
            t.Ret(9 + dx, 8 + b, 11 + dx, 8 + b, dentro);   // punho
            t.P(10 + dx, 7 + b, pele); t.P(11 + dx, 7 + b, peleSombra);
        }
        else
        {
            int dyE = passo > 0 ? 1 : 0, dyD = passo < 0 ? 1 : 0;
            t.Ret(3, 9 + b + dyE, 4, 16 + b, roupaClara);
            t.Ret(15, 9 + b + dyD, 16, 16 + b, roupaEscura);
            t.Ret(3, 9 + b + dyE, 4, 9 + b + dyE, dentro);
            t.Ret(15, 9 + b + dyD, 16, 9 + b + dyD, Escuro(dentro, 0.85f));
            t.Ret(3, 7 + b + dyE, 4, 8 + b + dyE, pele);
            t.Ret(15, 7 + b + dyD, 16, 8 + b + dyD, peleSombra);
        }

        // ---------------- Cabeça ----------------
        float cx = lado ? 10.5f : 10f, cy = 25.5f + b;
        t.Volume(cx, cy, 7.2f, 7f, pele);
        if (lado) t.P(16, 22 + b, peleSombra);   // nariz/queixo de perfil

        Color32 cabelo = ap.Cabelo, cabeloClaro = Claro(ap.Cabelo, 0.22f), cabeloEscuro = Escuro(ap.Cabelo, 0.7f);
        if (ap.Penteado != Penteado.Capuz) Cabelo(t, ap, lado, costas, cx, cy, b, cabelo, cabeloClaro, cabeloEscuro);

        // ---------------- Rosto ----------------
        if (!costas && ap.Penteado != Penteado.Capuz)
        {
            Color32 iris = ap.Mulher ? new Color32(150, 86, 50, 255) : new Color32(96, 64, 46, 255);
            Color32 cilio = Escuro(ap.Cabelo, 0.6f);
            if (ap.Penteado == Penteado.Careca || ap.Cabelo.r > 150) cilio = new Color32(60, 44, 40, 255);
            int ey = 22 + b;
            if (lado)
            {
                Olho(t, 13, ey, iris, cilio, true);
                t.P(14, 20 + b, Escuro(pele, 0.78f));   // boca
                t.P(8, 23 + b, peleSombra); t.P(8, 22 + b, peleSombra);   // orelha
            }
            else
            {
                Olho(t, 6, ey, iris, cilio, false);
                Olho(t, 12, ey, iris, cilio, false);
                t.P(10, 20 + b, Escuro(pele, 0.75f));   // boca
                if (ap.Mulher) { t.P(5, 21 + b, new Color32(240, 150, 150, 255)); t.P(14, 21 + b, new Color32(240, 150, 150, 255)); }
            }
        }

        // Barba de ancião (por cima do queixo e do peito).
        if (ap.Barba && !costas)
        {
            Color32 barba = ap.Penteado == Penteado.Capuz ? new Color32(232, 232, 226, 255) : ap.Cabelo;
            int bx = lado ? 13 : 10;
            for (int y = 13; y <= 20; y++)
            {
                int meia = Mathf.Clamp((y - 13) / 2 + 1, 1, 3);
                for (int x = bx - meia; x <= bx + meia - (lado ? 1 : 0); x++)
                    t.P(x, y + b, x < bx ? Claro(barba, 0.15f) : x > bx ? Escuro(barba, 0.85f) : barba);
            }
        }

        if (ap.Penteado == Penteado.Capuz) Capuz(t, ap, lado, costas, cx, cy, b, roupa, roupaClara, roupaEscura);
        if (costas) Espada(t, ap, b, true);
        if (!costas) Cajado(t, ap, b);

        // ---------------- Contorno na cor escura de cada parte ----------------
        var contorno = new List<(int, Color32)>();
        for (int x = 0; x < L; x++)
            for (int y = 0; y < A; y++)
            {
                if (t.Opaco(x, y)) continue;
                Color32? vizinho = null;
                foreach (var (vx, vy) in new[] { (x, y + 1), (x - 1, y), (x + 1, y), (x, y - 1) })
                    if (t.Opaco(vx, vy)) { vizinho = t.Ler(vx, vy); break; }
                if (vizinho.HasValue) contorno.Add((y * L + x, Mix(Escuro(vizinho.Value, 0.32f), new Color32(20, 16, 30, 255), 0.35f)));
            }
        foreach (var (i, c) in contorno) t.Px[i] = c;

        // Sombra de contato.
        for (int x = 0; x < L; x++)
            for (int y = 0; y < 3; y++)
            {
                float nx = (x + 0.5f - 10f) / 6f, ny = (y + 0.5f - 1.2f) / 1.4f;
                if (nx * nx + ny * ny <= 1f && !t.Opaco(x, y)) t.P(x, y, new Color32(0, 0, 0, 80));
            }

        var tex = new Texture2D(L, A, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(t.Px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, L, A), new Vector2(0.5f, 1.5f / A), PPU);
    }

    // Olho grande de 2x3 (de perfil, 1x3): cílio em cima, íris, brilho.
    private static void Olho(Tela t, int x, int y, Color32 iris, Color32 cilio, bool perfil)
    {
        int largura = perfil ? 1 : 2;
        for (int i = 0; i < largura; i++)
        {
            t.P(x + i, y + 2, cilio);
            t.P(x + i, y + 1, Escuro(iris, 0.7f));
            t.P(x + i, y, iris);
        }
        t.P(x, y + 1, new Color32(255, 250, 240, 255));   // brilho
    }

    // Cabelo: topo da cabeça, franja recortada, mechas dos lados (de frente),
    // a parte de trás (de lado) ou a cabeça toda (de costas), e o penteado.
    private static void Cabelo(Tela t, Aparencia ap, bool lado, bool costas, float cx, float cy, int b,
        Color32 cor, Color32 claro, Color32 escuro)
    {
        if (ap.Penteado == Penteado.Careca)
        {
            // Careca: brilho no topo e um pouco de cabelo nas têmporas.
            t.P(7, 30 + b, Claro(ap.Pele, 0.45f)); t.P(8, 31 + b, Claro(ap.Pele, 0.45f));
            // Um pouco de cabelo curto nas têmporas e na nuca.
            if (lado) t.Ret(5, 22 + b, 6, 24 + b, cor);
            else if (costas) for (int x = 5; x <= 14; x++) t.P(x, 21 + b, x % 2 == 0 ? cor : escuro);
            else { t.Ret(3, 23 + b, 3, 25 + b, cor); t.Ret(16, 23 + b, 16, 25 + b, escuro); }
            return;
        }

        int linhaFranja = Mathf.RoundToInt(cy) + 1;   // até onde a franja desce
        for (int x = 0; x < L; x++)
            for (int y = 17; y < A; y++)
            {
                float nx = (x + 0.5f - cx) / 7.8f, ny = (y + 0.5f - (cy + 0.6f)) / 7.6f;
                if (nx * nx + ny * ny > 1f) continue;
                bool pinta;
                if (costas) pinta = y >= 19 + b;
                else if (lado) pinta = y >= linhaFranja + 1 || (x <= 10 && y >= 19 + b);
                else
                {
                    // Franja em pontas (como a da jogadora) e mechas que descem pelos lados.
                    int ponta = (x % 3 == 0) ? 1 : 0;
                    pinta = y >= linhaFranja - ponta || x <= 3 || x >= 16;
                    if ((x == 4 || x == 15) && y >= 20 + b) pinta = true;
                }
                if (!pinta) continue;
                float luz = -0.6f * nx + 0.6f * ny;
                t.P(x, y, luz > 0.5f ? claro : luz < -0.35f ? escuro : cor);
            }
        // Fios de brilho no topo.
        t.P(7, 31 + b, Claro(cor, 0.4f)); t.P(8, 32 + b, Claro(cor, 0.4f));

        switch (ap.Penteado)
        {
            case Penteado.Coque:
                t.Volume(10f, 33.6f + b, 2.6f, 2.2f, cor);
                t.Ret(8, 32 + b, 12, 32 + b, ap.Faixa);   // fita do coque
                break;
            case Penteado.CoqueDuplo:
                t.Volume(3.8f, 31.5f + b, 2.4f, 2.4f, cor);
                t.Volume(16.2f, 31.5f + b, 2.4f, 2.4f, cor);
                t.P(5, 30 + b, ap.Faixa); t.P(14, 30 + b, ap.Faixa);
                break;
            case Penteado.Topete:
                t.Volume(10f, 33.8f + b, 1.8f, 1.8f, cor);
                t.P(9, 32 + b, ap.Faixa); t.P(10, 32 + b, ap.Faixa); t.P(11, 32 + b, ap.Faixa);
                break;
            case Penteado.Longo:
                // Cabelo solto descendo pelas costas/ombros.
                if (costas) t.Ret(4, 11 + b, 15, 20 + b, cor);
                else if (lado) t.Ret(4, 12 + b, 7, 20 + b, cor);
                else { t.Ret(2, 13 + b, 4, 21 + b, cor); t.Ret(15, 13 + b, 17, 21 + b, escuro); }
                break;
            case Penteado.ChapeuPalha:
                // Chapéu cônico largo de palha, com faixa e sombra no rosto.
                Color32 palha = new Color32(222, 188, 108, 255), palhaClara = new Color32(246, 220, 150, 255), palhaEscura = new Color32(168, 130, 66, 255);
                for (int y = 28; y <= 35; y++)
                {
                    int meia = Mathf.RoundToInt((35 - y) * 1.35f) + 1;
                    for (int x = 10 - meia; x <= 9 + meia; x++)
                    {
                        Color32 c = x < 10 - meia / 2 ? palhaClara : x > 9 + meia / 2 ? palhaEscura : palha;
                        if ((x + y) % 4 == 0) c = palhaEscura;
                        t.P(x, y + b - 1, c);
                    }
                }
                t.Ret(1, 27 + b, 18, 27 + b, palhaEscura);   // aba
                t.Ret(4, 29 + b, 15, 29 + b, ap.Faixa);       // faixa do chapéu
                break;
        }
    }

    // Capuz cobrindo a cabeça, rosto na sombra e só os olhos brilhando (o Mestre).
    private static void Capuz(Tela t, Aparencia ap, bool lado, bool costas, float cx, float cy, int b,
        Color32 roupa, Color32 claro, Color32 escuro)
    {
        for (int x = 0; x < L; x++)
            for (int y = 16; y < A; y++)
            {
                float nx = (x + 0.5f - cx) / 8f, ny = (y + 0.5f - (cy + 0.8f)) / 8f;
                if (nx * nx + ny * ny > 1f) continue;
                float luz = -0.6f * nx + 0.5f * ny;
                t.P(x, y, luz > 0.45f ? claro : luz < -0.35f ? escuro : roupa);
            }
        t.P(10, 34 + b, escuro);   // ponta do capuz
        if (costas) return;
        int fx0 = lado ? 10 : 5, fx1 = lado ? 16 : 14;
        for (int x = fx0; x <= fx1; x++)
            for (int y = 19; y <= 26; y++)
            {
                float nx = (x + 0.5f - (fx0 + fx1 + 1) * 0.5f) / ((fx1 - fx0 + 1) * 0.5f), ny = (y + 0.5f - 22.5f) / 4f;
                if (nx * nx + ny * ny <= 1f) t.P(x, y + b, new Color32(30, 26, 36, 255));
            }
        Color32 brilho = new Color32(190, 220, 255, 255);
        if (lado) t.P(14, 23 + b, brilho);
        else { t.P(7, 23 + b, brilho); t.P(12, 23 + b, brilho); }
    }

    // Espada nas costas: a bainha cruza o corpo e o punho sai pelo ombro.
    private static void Espada(Tela t, Aparencia ap, int b, bool porCima)
    {
        if (!ap.Espada) return;
        Color32 bainha = new Color32(58, 40, 30, 255), ouro = new Color32(224, 180, 82, 255), punho = new Color32(150, 40, 34, 255);
        for (int i = 0; i <= 16; i++)
        {
            int x = 3 + i * 13 / 16, y = 5 + i + b;
            t.P(x, y, bainha); t.P(x + 1, y, Escuro(bainha, 0.7f));
        }
        t.P(3, 5 + b, ouro); t.P(4, 5 + b, ouro);
        t.P(15, 22 + b, ouro); t.P(16, 22 + b, ouro); t.P(17, 21 + b, ouro);
        for (int i = 0; i < 4; i++) t.P(17 + i / 2, 23 + i + b, punho);
        t.P(19, 27 + b, ouro);
    }

    // Cajado em pé ao lado do corpo (mestra dos Cinco Elementos): madeira com a
    // joia azul no topo, segura pela mão do lado direito do desenho.
    private static void Cajado(Tela t, Aparencia ap, int b)
    {
        if (!ap.Cajado) return;
        Color32 madeira = new Color32(122, 80, 42, 255), clara = new Color32(168, 116, 64, 255), escura = new Color32(64, 38, 20, 255);
        Color32 joia = new Color32(150, 205, 255, 255), joiaEsc = new Color32(52, 92, 160, 255), contorno = new Color32(30, 20, 30, 255);
        for (int y = 1; y <= 29; y++)
        {
            t.P(17, y + b, escura); t.P(18, y + b, clara); t.P(19, y + b, madeira);
        }
        t.P(17, 30 + b, escura); t.P(19, 30 + b, escura);
        for (int x = 16; x <= 19; x++) for (int y = 31; y <= 34; y++) t.P(x, y + b, contorno);
        t.P(17, 32 + b, joia); t.P(18, 32 + b, joiaEsc); t.P(17, 33 + b, new Color32(255, 255, 255, 255)); t.P(18, 33 + b, joia);
    }
}
