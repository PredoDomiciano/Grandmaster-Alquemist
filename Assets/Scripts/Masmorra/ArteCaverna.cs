using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Paredes e chão da mina e da masmorra em 3/4, desenhados em código (no lugar
// das peças do pack antigo):
//  - topo da rocha (calombos, borda clara onde encontra o chão);
//  - paredão da frente com 2 células de altura (crista clara em cima, base
//    escura embaixo), feito de blocos de pedra com luz de cima/esquerda;
//  - chão de terra batida com pedrinhas e rachaduras, e sombra de contato
//    junto às paredes.
// Cada peça ocupa só a própria célula, então o desenho bate com o colisor das
// paredes (célula inteira): antes a borda escura da parede era desenhada em
// cima do chão e parecia que a jogadora entrava nela.
// As peças ficam salvas em Resources/TilesCaverna (menu Ferramentas/Pedreira/
// Gerar Pecas da Caverna e Repintar, que também repinta a cena Mines). A
// masmorra chama Pintar ao montar cada andar. Sem o asset, as peças são
// geradas em memória (só no jogo).
public static class ArteCaverna
{
    private const int T = 16, PPU = 16;
    public const int VarTopo = 3, VarFace = 3, VarChao = 4;
    public const int NTopos = VarTopo * 8, NFacesBaixo = VarFace * 8, NFacesAlto = VarFace * 4, NChaos = VarChao * 8;

    // Um conjunto de peças por bioma (BiomaMasmorra): só a Caverna fica salva no
    // asset; os outros são gerados em memória na primeira vez que aparecem.
    private static readonly Tile[][] cacheTopos = new Tile[BiomaMasmorra.Quantidade][], cacheFacesBaixo = new Tile[BiomaMasmorra.Quantidade][],
        cacheFacesAlto = new Tile[BiomaMasmorra.Quantidade][], cacheChaos = new Tile[BiomaMasmorra.Quantidade][];
    private static Tile[] topos;       // [variação * 8 + máscara chão N|E|W]
    private static Tile[] facesBaixo;  // [variação * 8 + máscara aberto W|E|N]
    private static Tile[] facesAlto;   // [variação * 4 + máscara aberto W|E]
    private static Tile[] chaos;       // [variação * 8 + máscara parede N|W|E]

    private enum Tipo { Chao, FaceBaixo, FaceAlto, Topo }

    // Paletas em BiomaMasmorra.Paletas (a 0 é a caverna de sempre).

    // ------------------------------------------------------------------
    // Pintura
    // ------------------------------------------------------------------

    // ehChao em coordenadas do mapa; a célula do tilemap é origem + (x, y).
    public static void Pintar(Tilemap fundo, Tilemap paredes, Tilemap chao, Func<int, int, bool> ehChao,
        int xMin, int yMin, int xMax, int yMax, Vector3Int origem, int bioma = 0)
    {
        Preparar(bioma);
        foreach (Tilemap t in new[] { fundo, paredes, chao }) if (t != null) { t.ClearAllTiles(); t.color = Color.white; }

        Tipo TipoDe(int x, int y)
        {
            if (ehChao(x, y)) return Tipo.Chao;
            if (ehChao(x, y - 1)) return Tipo.FaceBaixo;
            if (ehChao(x, y - 2)) return Tipo.FaceAlto;
            return Tipo.Topo;
        }

        for (int x = xMin; x < xMax; x++)
            for (int y = yMin; y < yMax; y++)
            {
                var celula = new Vector3Int(origem.x + x, origem.y + y, 0);
                int h = Hash(celula.x, celula.y);
                if (fundo != null) fundo.SetTile(celula, topos[(h % VarTopo) * 8]);

                Tipo tipo = TipoDe(x, y);
                switch (tipo)
                {
                    case Tipo.Chao:
                    {
                        int m = (ehChao(x, y + 1) ? 0 : 1) | (ehChao(x - 1, y) ? 0 : 2) | (ehChao(x + 1, y) ? 0 : 4);
                        chao?.SetTile(celula, chaos[(h % VarChao) * 8 + m]);
                        break;
                    }
                    case Tipo.FaceBaixo:
                    {
                        int m = (TipoDe(x - 1, y) != tipo ? 1 : 0) | (TipoDe(x + 1, y) != tipo ? 2 : 0) | (ehChao(x, y + 1) ? 4 : 0);
                        paredes?.SetTile(celula, facesBaixo[(h % VarFace) * 8 + m]);
                        break;
                    }
                    case Tipo.FaceAlto:
                    {
                        int m = (TipoDe(x - 1, y) != tipo ? 1 : 0) | (TipoDe(x + 1, y) != tipo ? 2 : 0);
                        paredes?.SetTile(celula, facesAlto[(h % VarFace) * 4 + m]);
                        break;
                    }
                    default:
                    {
                        int m = (ehChao(x, y + 1) ? 1 : 0) | (ehChao(x + 1, y) ? 2 : 0) | (ehChao(x - 1, y) ? 4 : 0);
                        paredes?.SetTile(celula, topos[(h % VarTopo) * 8 + m]);
                        break;
                    }
                }
            }
    }

    // A pedreira foi montada no editor: lê o chão que está na cena e repinta
    // (chamado pelo menu do editor, que depois salva a cena).
    public static bool RepintarPedreira(Scene cena)
    {
        GameObject grid = GameObject.Find("Grid Pedreira");
        if (grid == null || grid.scene != cena) return false;
        Tilemap fundo = Achar(grid, "Fundo"), paredes = Achar(grid, "Paredoes"), chao = Achar(grid, "Chao");
        if (chao == null || paredes == null) return false;

        // Os tilemaps guardam limites antigos e inchados (o editor não encolhe
        // sozinho): compacta antes de ler, senão pinta milhares de células à toa.
        paredes.CompressBounds();
        chao.CompressBounds();
        BoundsInt b = paredes.cellBounds;
        b.SetMinMax(Vector3Int.Min(b.min, chao.cellBounds.min), Vector3Int.Max(b.max, chao.cellBounds.max));
        var mascara = new bool[b.size.x, b.size.y];
        for (int x = 0; x < b.size.x; x++)
            for (int y = 0; y < b.size.y; y++)
            {
                var c = new Vector3Int(b.xMin + x, b.yMin + y, 0);
                mascara[x, y] = chao.HasTile(c) && !paredes.HasTile(c);
            }
        bool EhChao(int x, int y) => x >= 0 && y >= 0 && x < b.size.x && y < b.size.y && mascara[x, y];
        Pintar(fundo, paredes, chao, EhChao, 0, 0, b.size.x, b.size.y, new Vector3Int(b.xMin, b.yMin, 0));
        foreach (Tilemap t in new[] { fundo, paredes, chao }) if (t != null) t.CompressBounds();
        return true;
    }

    private static Tilemap Achar(GameObject grid, string nome)
    {
        Transform t = grid.transform.Find(nome);
        return t != null ? t.GetComponent<Tilemap>() : null;
    }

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
    // Peças (geradas uma vez por sessão)
    // ------------------------------------------------------------------

    // Esquece as peças carregadas (o editor chama depois de gerar o asset).
    public static void Recarregar() => cacheTopos[0] = null;

    private static void Preparar(int bioma)
    {
        bioma = Mathf.Clamp(bioma, 0, BiomaMasmorra.Quantidade - 1);
        if (cacheTopos[bioma] == null) Gerar(bioma);
        topos = cacheTopos[bioma]; facesBaixo = cacheFacesBaixo[bioma]; facesAlto = cacheFacesAlto[bioma]; chaos = cacheChaos[bioma];
    }

    private static void Gerar(int bioma)
    {
        if (bioma == 0)
        {
            var salvas = Resources.Load<TilesCaverna>("TilesCaverna");
            if (salvas != null && salvas.Completo(NTopos, NFacesBaixo, NFacesAlto, NChaos))
            {
                cacheTopos[0] = salvas.topos; cacheFacesBaixo[0] = salvas.facesBaixo; cacheFacesAlto[0] = salvas.facesAlto; cacheChaos[0] = salvas.chaos;
                return;
            }
        }
        var t = new Tile[VarTopo * 8];
        for (int v = 0; v < VarTopo; v++)
            for (int m = 0; m < 8; m++) t[v * 8 + m] = Fazer(Topo(v, m, bioma), true);
        var fb = new Tile[VarFace * 8];
        var fa = new Tile[VarFace * 4];
        for (int v = 0; v < VarFace; v++)
        {
            for (int m = 0; m < 8; m++) fb[v * 8 + m] = Fazer(Face(v, m, false, bioma), true);
            for (int m = 0; m < 4; m++) fa[v * 4 + m] = Fazer(Face(v, m, true, bioma), true);
        }
        var c = new Tile[VarChao * 8];
        for (int v = 0; v < VarChao; v++)
            for (int m = 0; m < 8; m++) c[v * 8 + m] = Fazer(ChaoTile(v, m, bioma), false);
        cacheTopos[bioma] = t; cacheFacesBaixo[bioma] = fb; cacheFacesAlto[bioma] = fa; cacheChaos[bioma] = c;
    }

    private static Tile Fazer(Color32[] px, bool solido)
    {
        var tex = new Texture2D(T, T, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        var tile = ScriptableObject.CreateInstance<Tile>();
        tile.sprite = Sprite.Create(tex, new Rect(0, 0, T, T), new Vector2(0.5f, 0.5f), PPU);
        tile.colliderType = solido ? Tile.ColliderType.Grid : Tile.ColliderType.None;
        return tile;
    }

    // Ruído fixo por pixel (a mesma peça sempre igual).
    private static int Ruido(int x, int y, int semente) => Hash(x + semente * 31, y - semente * 17) % 100;

    private static Color32 Escurecer(Color32 c, float k) => new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);

    // Bolinha com volume (luz em cima/esquerda) dentro da peça.
    private static void Calombo(Color32[] px, float cx, float cy, float r, Color32 claro, Color32 medio, Color32 escuro)
    {
        for (int x = 0; x < T; x++)
            for (int y = 0; y < T; y++)
            {
                float nx = (x + 0.5f - cx) / r, ny = (y + 0.5f - cy) / r;
                float d = nx * nx + ny * ny;
                if (d > 1f) continue;
                float luz = -0.6f * nx + 0.6f * ny;
                px[y * T + x] = luz > 0.45f ? claro : luz < -0.35f ? escuro : medio;
            }
    }

    // Topo da rocha: textura com calombos; borda clara (2 px) nos lados com chão.
    public static Color32[] Topo(int v, int m, int bioma = 0)
    {
        BiomaMasmorra.Paleta P = BiomaMasmorra.Paletas[bioma];
        var px = new Color32[T * T];
        for (int x = 0; x < T; x++)
            for (int y = 0; y < T; y++)
            {
                int r = Ruido(x, y, 7 + v);
                px[y * T + x] = r < 10 ? P.TopoClaro : r > 86 ? P.TopoEscuro : P.Topo;
            }
        float[][] calombos =
        {
            new[] { 4.5f, 11f, 3.2f, 11.5f, 5f, 2.6f },
            new[] { 10f, 12f, 3f, 5f, 4.5f, 2.4f },
            new[] { 7.5f, 7.5f, 3.6f, 13f, 12.5f, 2f },
        };
        float[] k = calombos[v];
        Calombo(px, k[0], k[1], k[2], P.TopoClaro, P.Topo, P.TopoEscuro);
        Calombo(px, k[3], k[4], k[5], P.TopoClaro, P.Topo, P.TopoEscuro);
        if (v == 1) { px[3 * T + 12] = P.Musgo; px[3 * T + 13] = P.Musgo; px[4 * T + 12] = P.Musgo; }
        BiomaMasmorra.DetalheTopo(bioma, px, v, T);

        bool n = (m & 1) != 0, e = (m & 2) != 0, w = (m & 4) != 0;
        for (int i = 0; i < T; i++)
        {
            if (n) { px[(T - 1) * T + i] = P.Borda; px[(T - 2) * T + i] = P.BordaMeio; }
            if (w) { px[i * T + 0] = P.Borda; px[i * T + 1] = P.BordaMeio; }
            if (e) { px[i * T + T - 1] = P.Pe; px[i * T + T - 2] = P.TopoEscuro; }   // lado direito na sombra
        }
        return px;
    }

    // Paredão da frente (2 células). Blocos de pedra em fileiras desencontradas,
    // cada bloco com luz em cima/esquerda e sombra embaixo/direita, juntas
    // escuras. A célula de cima tem a crista clara; a de baixo escurece até o pé.
    public static Color32[] Face(int v, int m, bool alto, int bioma = 0)
    {
        BiomaMasmorra.Paleta P = BiomaMasmorra.Paletas[bioma];
        var px = new Color32[T * T];
        for (int i = 0; i < px.Length; i++) px[i] = P.Junta;

        // Fileiras (de baixo para cima) e o deslocamento de cada uma.
        int[] alturas = alto ? new[] { 5, 5, 6 } : new[] { 5, 6, 5 };
        int y0 = 0;
        for (int f = 0; f < alturas.Length; f++)
        {
            int h = alturas[f];
            int desloca = (f * 5 + v * 3) % 7;
            int x0 = -desloca;
            int bloco = 0;
            while (x0 < T)
            {
                int largura = 5 + (bloco + f + v) % 3;
                Color32 claro = P.PedraClara, medio = P.Pedra, escuro = P.PedraEscura;
                // Mais escuro descendo (luz de cima).
                float k = alto ? 1f - 0.04f * (2 - f) : 0.86f - 0.05f * (2 - f);
                if ((bloco + v + f) % 4 == 0) k *= 0.92f;   // blocos com tom diferente
                claro = Escurecer(claro, k); medio = Escurecer(medio, k); escuro = Escurecer(escuro, k);
                for (int x = Mathf.Max(0, x0); x < Mathf.Min(T, x0 + largura - 1); x++)
                    for (int y = y0; y < Mathf.Min(T, y0 + h - 1); y++)
                    {
                        bool topoBloco = y == y0 + h - 2, esq = x == x0, baixo = y == y0, dir = x == x0 + largura - 2;
                        Color32 c = topoBloco || esq ? claro : baixo || dir ? escuro : medio;
                        if (Ruido(x, y, 40 + v) > 90) c = escuro;
                        px[y * T + x] = c;
                    }
                x0 += largura;
                bloco++;
            }
            y0 += h;
        }

        BiomaMasmorra.DetalheFace(bioma, px, v, T);

        bool w = (m & 1) != 0, e = (m & 2) != 0, n = (m & 4) != 0;
        if (alto || n)
        {
            // Crista no alto do paredão.
            for (int x = 0; x < T; x++) { px[(T - 1) * T + x] = P.Borda; px[(T - 2) * T + x] = P.BordaMeio; px[(T - 3) * T + x] = P.TopoEscuro; }
        }
        if (!alto)
        {
            // Pé do paredão: sombra escura encostando no chão.
            for (int x = 0; x < T; x++) { px[x] = P.Pe; px[T + x] = Escurecer(px[T + x], 0.7f); }
        }
        if (w) for (int y = 0; y < T; y++) px[y * T] = Color32.Lerp(px[y * T], P.Borda, 0.5f);   // quina iluminada
        if (e) for (int y = 0; y < T; y++) { px[y * T + T - 1] = P.Pe; px[y * T + T - 2] = Escurecer(px[y * T + T - 2], 0.7f); }
        return px;
    }

    // Chão de terra batida com pedrinhas e rachaduras; sombra junto às
    // paredes (mais forte embaixo do paredão ao norte).
    public static Color32[] ChaoTile(int v, int m, int bioma = 0)
    {
        BiomaMasmorra.Paleta P = BiomaMasmorra.Paletas[bioma];
        var px = new Color32[T * T];
        for (int x = 0; x < T; x++)
            for (int y = 0; y < T; y++)
            {
                int r = Ruido(x, y, 21 + v);
                px[y * T + x] = r < 18 ? P.ChaoClaro : r > 80 ? P.ChaoEscuro : P.Chao;
            }
        // Rachadura fina.
        if (v % 2 == 0)
        {
            int cx = 3 + v * 2, cy = 9 - v;
            for (int i = 0; i < 6; i++) px[Mathf.Clamp(cy + (i % 3 == 0 ? 1 : 0), 0, T - 1) * T + Mathf.Clamp(cx + i, 0, T - 1)] = P.Racha;
        }
        // Pedrinhas com sombra (2x2).
        int[,] pedras = { { 3, 4 }, { 11, 10 }, { 7, 13 }, { 12, 3 } };
        for (int i = 0; i <= v % 3; i++)
        {
            int px0 = pedras[(i + v) % 4, 0], py0 = pedras[(i + v) % 4, 1];
            px[py0 * T + px0] = P.Pedrinha; px[py0 * T + px0 + 1] = P.ChaoClaro;
            px[(py0 - 1) * T + px0] = P.PedrinhaSombra; px[(py0 - 1) * T + px0 + 1] = P.PedrinhaSombra;
        }

        BiomaMasmorra.DetalheChao(bioma, px, v, T);

        bool n = (m & 1) != 0, w = (m & 2) != 0, e = (m & 4) != 0;
        for (int x = 0; x < T; x++)
            for (int y = 0; y < T; y++)
            {
                float k = 1f;
                if (n && y >= T - 5) k *= 0.5f + 0.1f * (T - 1 - y);
                if (w && x < 2) k *= 0.7f + 0.15f * x;
                if (e && x > T - 3) k *= 0.7f + 0.15f * (T - 1 - x);
                if (k < 1f) px[y * T + x] = Escurecer(px[y * T + x], k);
            }
        return px;
    }
}
