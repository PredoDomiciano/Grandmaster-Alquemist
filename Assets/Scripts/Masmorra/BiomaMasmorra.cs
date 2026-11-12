using System.Collections.Generic;
using UnityEngine;

// Biomas da mina: um a cada 20 andares (a mesma faixa dos minérios e dos reinos).
//   0 Caverna (1–20)                1 Veios de Jade (21–40)
//   2 Obsidiana (41–60)             3 Pântano Tóxico (61–80)
//   4 Céu Estrelado e Trovão (81–100)
// Muda só a arte: a paleta das peças do ArteCaverna (topo, paredão, chão) e os
// enfeites do chão. O tamanho dos andares (ParametrosAndar) não muda, então os
// números dos testes do gerador continuam valendo.
// Prévia aprovada em 10/11/2026 (Prints/previa_biomas.png).
public static class BiomaMasmorra
{
    public const int Quantidade = 5, AndaresPorBioma = 20;
    public static readonly string[] Nomes = { "Caverna", "Veios de Jade", "Obsidiana", "Pântano Tóxico", "Céu Estrelado" };

    public static int DoAndar(int andar) => Mathf.Clamp((andar - 1) / AndaresPorBioma, 0, Quantidade - 1);

    // ------------------------------------------------------------------
    // Paletas das peças
    // ------------------------------------------------------------------

    public class Paleta
    {
        public Color32 Topo, TopoClaro, TopoEscuro, Borda, BordaMeio, Musgo;
        public Color32 PedraClara, Pedra, PedraEscura, Junta, Pe;
        public Color32 Chao, ChaoClaro, ChaoEscuro, Racha, Pedrinha, PedrinhaSombra;

        public Paleta(params int[] v)
        {
            int i = 0;
            Color32 C() { var c = new Color32((byte)v[i], (byte)v[i + 1], (byte)v[i + 2], 255); i += 3; return c; }
            Topo = C(); TopoClaro = C(); TopoEscuro = C(); Borda = C(); BordaMeio = C(); Musgo = C();
            PedraClara = C(); Pedra = C(); PedraEscura = C(); Junta = C(); Pe = C();
            Chao = C(); ChaoClaro = C(); ChaoEscuro = C(); Racha = C(); Pedrinha = C(); PedrinhaSombra = C();
        }
    }

    public static readonly Paleta[] Paletas =
    {
        // Caverna: rocha cinza-amarronzada, chão de terra (a de sempre).
        new Paleta(66, 60, 57, 86, 78, 72, 46, 42, 40, 132, 120, 106, 102, 92, 83, 78, 116, 80,
                   136, 124, 110, 110, 100, 90, 82, 74, 67, 48, 43, 40, 34, 30, 29,
                   116, 99, 82, 136, 118, 99, 96, 82, 68, 80, 67, 55, 162, 150, 134, 84, 72, 60),
        // Veios de Jade: rocha verde-acinzentada, chão de pedra.
        new Paleta(46, 62, 60, 62, 82, 78, 30, 42, 42, 120, 160, 140, 84, 118, 104, 90, 200, 150,
                   118, 136, 126, 92, 108, 100, 66, 80, 74, 34, 46, 44, 22, 32, 30,
                   88, 98, 92, 106, 118, 110, 72, 82, 76, 58, 70, 64, 140, 190, 160, 56, 68, 62),
        // Obsidiana: pedra preta-arroxeada, chão de basalto (o "musgo" vira brasa).
        new Paleta(30, 26, 38, 48, 42, 62, 16, 14, 22, 110, 92, 140, 70, 58, 92, 255, 120, 40,
                   74, 66, 92, 48, 42, 62, 30, 26, 40, 14, 12, 18, 8, 6, 10,
                   58, 50, 52, 72, 62, 64, 44, 38, 40, 34, 28, 32, 96, 84, 110, 32, 28, 34),
        // Pântano Tóxico: rocha oliva com limo, chão de lama.
        new Paleta(46, 54, 36, 62, 74, 46, 30, 36, 24, 120, 140, 80, 86, 102, 58, 160, 220, 60,
                   112, 116, 86, 88, 92, 66, 64, 68, 48, 36, 40, 28, 22, 26, 18,
                   80, 84, 52, 96, 100, 62, 64, 68, 42, 52, 56, 34, 120, 130, 80, 50, 54, 34),
        // Céu Estrelado: rocha índigo com estrelas, chão azul-noite.
        new Paleta(28, 30, 62, 44, 48, 92, 16, 18, 40, 150, 160, 230, 96, 104, 170, 255, 240, 150,
                   120, 124, 180, 88, 92, 146, 62, 64, 110, 26, 26, 54, 14, 14, 32,
                   52, 56, 98, 64, 70, 118, 40, 44, 80, 36, 40, 74, 230, 230, 255, 30, 32, 60),
    };

    private static Color32 Cor(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    private static int Hash(int x, int y)
    {
        unchecked
        {
            int h = x * 73856093 ^ y * 19349663;
            h ^= h >> 13;
            return h & 0x7fffffff;
        }
    }

    // ------------------------------------------------------------------
    // Detalhes próprios de cada bioma nas peças (px de baixo para cima, como no Texture2D)
    // ------------------------------------------------------------------

    // Luz das lanternas e das caixas em cada bioma (a Caverna fica com o
    // laranja de sempre).
    public static Color CorLuz(int bioma)
    {
        switch (bioma)
        {
            case 1: return new Color(0.55f, 1f, 0.7f);     // jade
            case 2: return new Color(1f, 0.5f, 0.3f);      // brasa
            case 3: return new Color(0.7f, 1f, 0.45f);     // limo
            case 4: return new Color(0.65f, 0.75f, 1f);    // luar
            default: return new Color(1f, 0.75f, 0.45f);
        }
    }

    // Tinta leve por cima de baús e lanternas, para não destoarem da pedra.
    public static Color TintaObjetos(int bioma)
    {
        switch (bioma)
        {
            case 1: return new Color(0.88f, 1f, 0.92f);
            case 2: return new Color(0.85f, 0.75f, 0.8f);
            case 3: return new Color(0.88f, 0.95f, 0.8f);
            case 4: return new Color(0.85f, 0.88f, 1f);
            default: return Color.white;
        }
    }

    public static void DetalheTopo(int bioma, Color32[] px, int v, int T)
    {
        switch (bioma)
        {
            case 1:   // veio de jade aflorando no topo
                if (v == 2) for (int i = 0; i < 4; i++) px[(4 + i) * T + 3 + i] = Cor(70, 180, 130);
                break;
            case 2:   // lascas de vidro vulcânico refletindo + uma fresta de brasa
                for (int i = 0; i < 3; i++)
                {
                    int x = Hash(i, v + 7) % 13 + 1, y = Hash(v + 3, i) % 12 + 2;
                    px[y * T + x] = Cor(120, 96, 150);
                    px[y * T + x + 1] = Cor(170, 150, 210);
                }
                if (v % 2 == 1) for (int i = 0; i < 3; i++) px[(3 + i) * T + 9 + i % 2] = Cor(230, 110, 50);
                break;
            case 3:   // pontinhos de limo
                for (int i = 0; i < 6; i++) px[((v * 5 + i * 3) % 12 + 2) * T + (i * 5 + v) % 14 + 1] = Cor(130, 180, 60);
                break;
            case 4:   // estrelas
                for (int i = 0; i < 5; i++)
                {
                    int x = Hash(i, v) % 14 + 1, y = Hash(v, i) % 14 + 1;
                    px[y * T + x] = i % 2 == 1 ? Cor(255, 250, 200) : Cor(200, 220, 255);
                }
                break;
        }
    }

    public static void DetalheFace(int bioma, Color32[] px, int v, int T)
    {
        switch (bioma)
        {
            case 1:   // veio de jade ondulado cortando os blocos
                for (int x = 0; x < T; x++)
                {
                    int y = 7 + Mathf.RoundToInt(2f * Mathf.Sin((x + v * 5) / 2.5f));
                    px[y * T + x] = Cor(80, 210, 150);
                    px[(y - 1) * T + x] = Cor(40, 130, 96);
                }
                px[(8 + v) * T + 3 + v * 3] = Cor(200, 255, 220);
                break;
            case 2:   // reflexo vítreo em diagonal
                for (int i = 0; i < 5; i++)
                {
                    int x = 3 + v * 4 + i, y = 4 + i;
                    if (x < T) px[y * T + x] = Cor(150, 130, 190);
                }
                break;
            case 3:   // limo escorrendo do alto
                foreach (int x in new[] { 2 + v, 9 + v })
                {
                    int l = 4 + (x * 3 + v) % 5;
                    for (int i = 0; i < l; i++)
                    {
                        int y = T - 4 - i;
                        if (y >= 0) px[y * T + x] = i == l - 1 ? Cor(200, 255, 90) : Cor(120, 180, 50);
                    }
                }
                break;
            case 4:   // runa dourada gravada
                if (v == 0)
                    foreach (Vector2Int p in new[] { new Vector2Int(6, 5), new Vector2Int(7, 6), new Vector2Int(8, 7), new Vector2Int(7, 8),
                                                     new Vector2Int(6, 9), new Vector2Int(9, 6), new Vector2Int(9, 8) })
                        px[p.y * T + p.x] = Cor(240, 200, 90);
                break;
        }
    }

    public static void DetalheChao(int bioma, Color32[] px, int v, int T)
    {
        if (bioma == 4)   // pontos de estrela no chão
        {
            px[(3 + v) * T + 4] = Cor(220, 230, 255);
            px[(11 - v) * T + 12] = Cor(255, 240, 180);
        }
    }

    // ------------------------------------------------------------------
    // Enfeites (sprites gerados em memória, pivô na base, PPU 16)
    // ------------------------------------------------------------------

    public enum Tipo { Cristais, PocaLava, FendaLava, PocaToxica, Cogumelos, Nevoa, CristalFlutuante, SombraCristal, Constelacao }

    public class Enfeite
    {
        public Tipo tipo;
        public Sprite sprite;
        public bool solido;      // bloqueia a passagem
        public int ordem;        // 3 = no chão (por baixo da jogadora), 5 = de pé, 40 = névoa por cima
        public bool temLuz;
        public Color luz;
        public float raioLuz, intensidadeLuz;
    }

    private static readonly Dictionary<int, Enfeite[]> cache = new Dictionary<int, Enfeite[]>();

    // Peças de enfeite de cada bioma (o Gerenciador sorteia entre elas). A
    // Caverna usa as rochas, ruínas e cogumelos de sempre (lista vazia).
    public static Enfeite[] EnfeitesDo(int bioma)
    {
        if (cache.TryGetValue(bioma, out Enfeite[] e)) return e;
        var lista = new List<Enfeite>();
        switch (bioma)
        {
            case 1:
                for (int i = 0; i < 2; i++)
                    lista.Add(Novo(Tipo.Cristais, Cristais(i, Cor(150, 240, 190), Cor(70, 190, 130), Cor(36, 120, 86), Cor(18, 60, 44), Cor(240, 255, 245), 1f),
                        true, 5, new Color(0.45f, 1f, 0.7f), 3f, 0.7f));
                break;
            case 2:
                for (int i = 0; i < 2; i++)
                    lista.Add(Novo(Tipo.Cristais, Cristais(i, Cor(120, 104, 160), Cor(54, 46, 74), Cor(26, 22, 36), Cor(8, 6, 12), Cor(210, 200, 255), 1.1f), true, 5));
                lista.Add(Novo(Tipo.PocaLava, Poca(11, 5, Cor(255, 140, 40), Cor(120, 40, 20), Cor(255, 240, 160)), false, 3, new Color(1f, 0.55f, 0.2f), 4f, 1f));
                for (int i = 0; i < 2; i++) lista.Add(Novo(Tipo.FendaLava, Fenda(i), false, 3, new Color(1f, 0.5f, 0.2f), 2f, 0.5f));
                break;
            case 3:
                lista.Add(Novo(Tipo.PocaToxica, Poca(8, 4, Cor(150, 220, 40), Cor(60, 80, 30), Cor(230, 255, 150)), false, 3, new Color(0.7f, 1f, 0.3f), 3f, 0.6f));
                lista.Add(Novo(Tipo.Cogumelos, Cogumelos(), false, 5, new Color(0.8f, 0.5f, 1f), 2.5f, 0.6f));
                lista.Add(Novo(Tipo.Nevoa, Nevoa(), false, 40));
                break;
            case 4:
                lista.Add(Novo(Tipo.CristalFlutuante, CristalFlutuante(), true, 5, new Color(0.55f, 0.75f, 1f), 3.5f, 0.9f));
                lista.Add(Novo(Tipo.SombraCristal, SombraCristal(), false, 3));
                for (int i = 0; i < 2; i++) lista.Add(Novo(Tipo.Constelacao, Constelacao(i), false, 3));
                break;
        }
        e = lista.ToArray();
        cache[bioma] = e;
        return e;
    }

    public static Enfeite Achar(int bioma, Tipo tipo, int variacao = 0)
    {
        Enfeite[] todos = EnfeitesDo(bioma);
        var deste = System.Array.FindAll(todos, x => x.tipo == tipo);
        return deste.Length == 0 ? null : deste[Mathf.Abs(variacao) % deste.Length];
    }

    private static Enfeite Novo(Tipo tipo, Sprite s, bool solido, int ordem, Color? luz = null, float raio = 0f, float intensidade = 0f) =>
        new Enfeite { tipo = tipo, sprite = s, solido = solido, ordem = ordem, temLuz = luz.HasValue, luz = luz ?? Color.white, raioLuz = raio, intensidadeLuz = intensidade };

    // Tela de desenho com y de cima para baixo (mais fácil de pensar); vira sprite invertida.
    private class Tela
    {
        public readonly int W, H;
        private readonly Color32[] px;
        public Tela(int w, int h) { W = w; H = h; px = new Color32[w * h]; }
        public void Set(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) px[(H - 1 - y) * W + x] = c; }
        public Color32 Get(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? px[(H - 1 - y) * W + x] : default;
        public void Somar(int x, int y, Color32 c, float a)   // mistura por cima (mantém a transparência)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return;
            Color32 o = px[(H - 1 - y) * W + x];
            if (o.a == 0) { px[(H - 1 - y) * W + x] = new Color32(c.r, c.g, c.b, (byte)Mathf.Clamp(a * 255f, 0, 255)); return; }
            px[(H - 1 - y) * W + x] = Color32.Lerp(o, new Color32(c.r, c.g, c.b, o.a), a);
        }
        public Sprite Sprite(string nome, float pivoY = 0f)
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = nome };
            tex.SetPixels32(px);
            tex.Apply();
            var s = UnityEngine.Sprite.Create(tex, new Rect(0, 0, W, H), new Vector2(0.5f, pivoY), 16f);
            s.name = nome;
            return s;
        }
    }

    private static readonly Color32 SombraCor = new Color32(0, 0, 0, 90);

    private static void Sombra(Tela t, int cx, int cy, int rx, int ry)
    {
        for (int y = -ry; y <= ry; y++)
            for (int x = -rx; x <= rx; x++)
                if ((float)(x * x) / (rx * rx) + (float)(y * y) / (ry * ry) <= 1f && t.Get(cx + x, cy + y).a == 0) t.Set(cx + x, cy + y, SombraCor);
    }

    // Prisma em 3/4 com ponta: face esquerda clara, direita escura, contorno escuro.
    private static void Prisma(Tela t, int bx, int by, int h, int w, int inclina, Color32 claro, Color32 medio, Color32 escuro, Color32 contorno, Color32 brilho)
    {
        var linhas = new List<Vector3Int>();   // (centro x, y, largura)
        for (int y = 0; y < h; y++)
        {
            int cx = bx + Mathf.RoundToInt(inclina * (h - y) / (float)h);
            linhas.Add(new Vector3Int(cx, by - h + y, Mathf.Max(1, y < w ? y + 1 : w)));
        }
        foreach (Vector3Int l in linhas)
        {
            int x0 = l.x - l.z / 2;
            for (int i = -1; i <= l.z; i++) t.Set(x0 + i, l.y, contorno);
        }
        foreach (Vector3Int l in linhas)
        {
            int x0 = l.x - l.z / 2;
            for (int i = 0; i < l.z; i++)
                t.Set(x0 + i, l.y, i < l.z / 2f - 0.5f ? claro : (i == l.z / 2 && l.z > 2) ? medio : escuro);
        }
        for (int i = -w / 2 - 1; i <= (w + 1) / 2; i++) t.Set(bx + i, by, contorno);
        Vector3Int topo = linhas[Mathf.Min(2, linhas.Count - 1)];
        t.Set(topo.x - 1, topo.y + 1, brilho);
    }

    private static Sprite Cristais(int variacao, Color32 claro, Color32 medio, Color32 escuro, Color32 contorno, Color32 brilho, float esc)
    {
        var t = new Tela(26, 22);
        int x = 13, y = 19;
        Sombra(t, x, y + 1, Mathf.RoundToInt(8 * esc), 2);
        int lado = variacao == 0 ? 1 : -1;
        Prisma(t, x - 4 * lado, y, Mathf.RoundToInt(9 * esc), 3, -2 * lado, claro, medio, escuro, contorno, brilho);
        Prisma(t, x + 4 * lado, y, Mathf.RoundToInt((variacao == 0 ? 8 : 6) * esc), 3, 2 * lado, claro, medio, escuro, contorno, brilho);
        Prisma(t, x, y + 1, Mathf.RoundToInt((variacao == 0 ? 14 : 12) * esc), 5, 0, claro, medio, escuro, contorno, brilho);
        return t.Sprite("Cristais_" + variacao, 2f / 22f);
    }

    private static Sprite Poca(int rx, int ry, Color32 cor, Color32 borda, Color32 brilho)
    {
        var t = new Tela(rx * 2 + 5, ry * 2 + 5);
        int cx = t.W / 2, cy = t.H / 2;
        for (int y = -ry - 1; y <= ry + 1; y++)
            for (int x = -rx - 1; x <= rx + 1; x++)
            {
                float e = (float)(x * x) / (rx * rx) + (float)(y * y) / (ry * ry);
                if (e <= 1f) t.Set(cx + x, cy + y, y < -ry * 0.4f && e > 0.5f ? Escurecer(cor, 0.8f) : cor);
                else if ((float)(x * x) / ((rx + 1) * (rx + 1)) + (float)(y * y) / ((ry + 1) * (ry + 1)) <= 1f) t.Set(cx + x, cy + y, borda);
            }
        t.Set(cx - 2, cy, brilho); t.Set(cx - 1, cy, brilho); t.Set(cx + 3, cy + 1, brilho);
        return t.Sprite("Poca", 0.5f);
    }

    private static Sprite Fenda(int variacao)
    {
        var t = new Tela(28, 8);
        int y = 4;
        for (int x = 2; x < 26; x++)
        {
            y = Mathf.Clamp(y + (Hash(x, variacao + 3) % 3) - 1, 2, 5);
            t.Somar(x, y - 1, Cor(255, 120, 40), 0.45f);
            t.Set(x, y, Cor(255, 180, 70));
            t.Set(x, y + 1, Cor(190, 60, 25));
        }
        return t.Sprite("Fenda_" + variacao, 0.5f);
    }

    private static void Cogumelo(Tela t, int x, int y)
    {
        Color32 chapeu = Cor(170, 90, 200), chapeuEsc = Cor(110, 50, 140), ponto = Cor(240, 220, 255);
        Sombra(t, x, y + 1, 4, 1);
        for (int i = 0; i < 4; i++) { t.Set(x, y - i, Cor(214, 206, 180)); t.Set(x + 1, y - i, Cor(170, 160, 140)); }
        for (int yy = -3; yy <= 0; yy++)
            for (int xx = -4; xx <= 5; xx++)
                if ((xx - 0.5f) * (xx - 0.5f) / 20f + yy * yy / 9f <= 1f) t.Set(x + xx, y - 4 + yy, xx < 1 ? chapeu : chapeuEsc);
        for (int xx = -4; xx <= 5; xx++) t.Set(x + xx, y - 3, Escurecer(chapeuEsc, 0.7f));
        t.Set(x - 2, y - 6, ponto); t.Set(x + 2, y - 5, ponto);
    }

    private static Sprite Cogumelos()
    {
        var t = new Tela(22, 14);
        Cogumelo(t, 6, 10);
        Cogumelo(t, 14, 12);
        return t.Sprite("Cogumelos_Toxicos", 1f / 14f);
    }

    // Mancha de névoa: verde claro, mais forte no meio, pontilhada na borda.
    private static Sprite Nevoa()
    {
        int r = 26;
        var t = new Tela(r * 2 + 1, r * 2 + 1);
        for (int y = -r; y <= r; y++)
            for (int x = -r; x <= r; x++)
            {
                float d = Mathf.Sqrt(x * x + y * y) / r;
                if (d > 1f) continue;
                float a = 0.3f * (1f - d);
                if (((x + y) & 1) == 0 || a > 0.15f) t.Set(r + x, r + y, Cor(170, 230, 80, (int)(a * 255)));
            }
        return t.Sprite("Nevoa_Toxica", 0.5f);
    }

    // Cristal do céu: flutua (a sombra fica no chão, numa peça à parte), com um raiozinho.
    private static Sprite CristalFlutuante()
    {
        var t = new Tela(16, 22);
        Prisma(t, 7, 20, 12, 5, 0, Cor(220, 240, 255), Cor(130, 180, 255), Cor(70, 90, 200), Cor(30, 30, 80), Cor(255, 255, 255));
        int[,] z = { { 0, 0 }, { 1, 1 }, { 2, 2 }, { 1, 3 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
        for (int i = 0; i < z.GetLength(0); i++) { t.Set(11 + z[i, 0], z[i, 1], Cor(255, 240, 120)); t.Set(12 + z[i, 0], z[i, 1], Cor(255, 255, 255)); }
        return t.Sprite("Cristal_do_Ceu", 0f);
    }

    private static Sprite SombraCristal()
    {
        var t = new Tela(16, 6);
        Sombra(t, 8, 3, 6, 2);
        return t.Sprite("Sombra_Cristal", 0.5f);
    }

    private static Sprite Constelacao(int variacao)
    {
        var t = new Tela(60, 26);
        var pts = new List<Vector2Int> { new Vector2Int(4, 13) };
        for (int j = 0; j < 4; j++)
        {
            Vector2Int p = pts[pts.Count - 1];
            pts.Add(new Vector2Int(p.x + 10 + Hash(variacao, j) % 4, Mathf.Clamp(p.y + Hash(j, variacao + 9) % 15 - 7, 3, 22)));
        }
        for (int j = 0; j < 4; j++)
            for (int k = 0; k <= 20; k++)
            {
                Vector2 a = pts[j], b = pts[j + 1];
                Vector2 p = Vector2.Lerp(a, b, k / 20f);
                t.Set(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), Cor(110, 150, 230, 160));
            }
        foreach (Vector2Int p in pts)
        {
            Color32 halo = Cor(180, 200, 255);
            t.Set(p.x, p.y, Cor(255, 255, 230));
            t.Set(p.x - 1, p.y, halo); t.Set(p.x + 1, p.y, halo); t.Set(p.x, p.y - 1, halo); t.Set(p.x, p.y + 1, halo);
        }
        return t.Sprite("Constelacao_" + variacao, 0.5f);
    }

    private static Color32 Escurecer(Color32 c, float k) => new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), c.a);
}
