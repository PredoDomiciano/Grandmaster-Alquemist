using UnityEngine;

// Cenário das escolas na vila, criado ao carregar a MainVillage (PovoarVila),
// sem mexer na cena:
//  - Templo dos Cinco Elementos (Lan Yue), na beira do lago;
//  - boneco de treino de madeira ao lado da barraca do Tie Shan (Corpo).
// Desenhos em pixel art feitos em memória (16 px por unidade, vista 3/4, luz
// de cima/esquerda, contorno na cor escura de cada parte). Desenhar() também é
// usado pela prévia (Editor/PreviaEscolas.cs).
public static class CenarioEscolas
{
    private const int PPU = 16;

    public static void Montar(Material material)
    {
        var raiz = new GameObject("Escolas (cenario)").transform;

        // Templo: tira as árvores e moitas que nasceram no terreno dele.
        Vector2 templo = BancoNpcs.TemploElementos;
        LimparTerreno(new Rect(templo.x - 3.8f, templo.y - 1.2f, 7.6f, 7.4f));
        GameObject t = Peca("Templo dos Cinco Elementos", raiz, templo, Templo, material);
        var parede = t.AddComponent<BoxCollider2D>();
        parede.size = new Vector2(5.4f, 1.3f);
        parede.offset = new Vector2(0f, 1.45f);

        // Boneco de treino ao lado da barraca do Corpo.
        Vector2 boneco = BancoNpcs.BarracaCorpo + new Vector2(2.1f, 0.2f);
        LimparTerreno(new Rect(boneco.x - 0.6f, boneco.y - 0.3f, 1.2f, 1.2f));
        GameObject b = Peca("Boneco de Treino", raiz, boneco, Boneco, material);
        var pe = b.AddComponent<BoxCollider2D>();
        pe.size = new Vector2(0.6f, 0.35f);
        pe.offset = new Vector2(0f, 0.18f);

        OrdenarPelaBase.Ajustar(raiz.gameObject);
    }

    private static GameObject Peca(string nome, Transform pai, Vector2 pos, Sprite sprite, Material material)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.position = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 5;
        if (material != null) sr.sharedMaterial = material;
        return go;
    }

    // Some com a natureza (árvores, moitas, pedras soltas) cuja base cai no terreno.
    private static void LimparTerreno(Rect area)
    {
        GameObject vila = GameObject.Find("VilaPrincipal_Gerada/Natureza");
        if (vila == null) return;
        foreach (Transform filho in vila.GetComponentsInChildren<Transform>(true))
        {
            if (filho.parent != vila.transform) continue;
            if (area.Contains((Vector2)filho.position)) filho.gameObject.SetActive(false);
        }
    }

    // ------------------------------------------------------------------
    // Desenhos
    // ------------------------------------------------------------------

    private static Sprite templo, boneco;
    public static Sprite Templo => templo != null ? templo : (templo = Criar(DesenharTemplo(), 96, 92));
    public static Sprite Boneco => boneco != null ? boneco : (boneco = Criar(DesenharBoneco(), 20, 34));

    private static Sprite Criar(Color32[] px, int w, int h)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), PPU);
    }

    private static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);
    private static Color32 Escurecer(Color32 c, float k) => new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);

    private class Tela
    {
        public readonly int W, H;
        public readonly Color32[] Px;
        public Tela(int w, int h) { W = w; H = h; Px = new Color32[w * h]; }
        public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < W && y < H) Px[y * W + x] = c; }
        public Color32 G(int x, int y) => x >= 0 && y >= 0 && x < W && y < H ? Px[y * W + x] : new Color32(0, 0, 0, 0);
        public void Ret(int x0, int y0, int x1, int y1, Color32 c) { for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) P(x, y, c); }

        // Contorno de 1 px na cor escura da parte vizinha (regra de arte do Pedro).
        public void Contornar()
        {
            var copia = (Color32[])Px.Clone();
            for (int x = 0; x < W; x++)
                for (int y = 0; y < H; y++)
                {
                    if (copia[y * W + x].a > 0) continue;
                    Color32 viz = default;
                    bool achou = false;
                    int[] dx = { 0, 0, -1, 1 }, dy = { -1, 1, 0, 0 };
                    for (int k = 0; k < 4 && !achou; k++)
                    {
                        int xx = x + dx[k], yy = y + dy[k];
                        if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                        Color32 c = copia[yy * W + xx];
                        if (c.a > 200) { viz = c; achou = true; }
                    }
                    if (achou) Px[y * W + x] = Escurecer(viz, 0.42f);
                }
        }
    }

    // Templo de 96×92 px (6 × 5,75 unidades): base de pedra com degraus,
    // colunas vermelhas, porta com a placa dos cinco elementos e telhado de
    // telhas verde-azuladas com as pontas viradas para cima.
    public static Color32[] DesenharTemplo()
    {
        var t = new Tela(96, 92);
        Color32 pedraTopo = C(196, 190, 176), pedraFrente = C(150, 144, 132), pedraSombra = C(118, 112, 104);
        Color32 vermelho = C(176, 44, 38), vermelhoClaro = C(212, 74, 58), vermelhoEscuro = C(122, 28, 28);
        Color32 madeira = C(96, 48, 36), madeiraEscura = C(66, 32, 26), trelica = C(190, 140, 70);
        Color32 telha = C(46, 98, 106), telhaClara = C(76, 140, 146), telhaEscura = C(30, 66, 74);
        Color32 ouro = C(222, 184, 86), ouroEscuro = C(160, 120, 48), dentro = C(36, 22, 24);

        // Sombra de contato no chão.
        for (int x = 2; x < 94; x++) { t.P(x, 0, C(0, 0, 0, 70)); t.P(x, 1, C(0, 0, 0, 90)); }

        // Base de pedra (frente e topo) com degraus no meio.
        t.Ret(5, 2, 90, 8, pedraFrente);
        t.Ret(5, 9, 90, 13, pedraTopo);
        for (int x = 5; x <= 90; x += 9) for (int y = 2; y <= 8; y++) t.P(x, y, pedraSombra);   // juntas das pedras
        for (int x = 5; x <= 90; x++) t.P(x, 8, pedraSombra);
        for (int k = 0; k < 3; k++)
        {
            t.Ret(36 - k * 2, 2 + k * 2, 59 + k * 2, 3 + k * 2, k % 2 == 0 ? pedraTopo : C(176, 170, 158));
        }

        // Parede do fundo, porta e janelas de trelica.
        t.Ret(10, 14, 85, 50, madeira);
        t.Ret(10, 14, 85, 16, madeiraEscura);
        t.Ret(39, 14, 56, 40, dentro);                                    // porta aberta
        for (int y = 14; y <= 40; y++) { t.P(39, y, madeiraEscura); t.P(56, y, madeiraEscura); }
        foreach (int x0 in new[] { 20, 63 })
        {
            t.Ret(x0, 24, x0 + 12, 40, C(60, 30, 24));
            for (int x = x0; x <= x0 + 12; x += 3) for (int y = 24; y <= 40; y++) t.P(x, y, trelica);
            for (int y = 24; y <= 40; y += 4) for (int x = x0; x <= x0 + 12; x++) t.P(x, y, trelica);
        }

        // Placa sobre a porta com os cinco elementos (pontos coloridos, sem letras).
        t.Ret(38, 42, 57, 49, ouroEscuro);
        t.Ret(39, 43, 56, 48, C(30, 40, 46));
        Color32[] elementos = { C(200, 150, 80), C(230, 230, 236), C(90, 160, 230), C(100, 190, 90), C(240, 100, 50) };
        for (int i = 0; i < 5; i++) t.Ret(41 + i * 3, 45, 42 + i * 3, 46, elementos[i]);

        // Colunas vermelhas (claro à esquerda, escuro à direita).
        foreach (int x0 in new[] { 12, 33, 59, 80 })
        {
            t.Ret(x0, 14, x0 + 4, 52, vermelho);
            for (int y = 14; y <= 52; y++) { t.P(x0, y, vermelhoClaro); t.P(x0 + 4, y, vermelhoEscuro); }
            t.Ret(x0 - 1, 13, x0 + 5, 14, pedraSombra);   // pé da coluna
        }

        // Viga com faixa dourada.
        t.Ret(7, 51, 88, 56, telhaEscura);
        for (int x = 7; x <= 88; x++) t.P(x, 54, ouro);
        for (int x = 9; x <= 86; x += 6) t.P(x, 52, ouro);

        // Telhado: alarga para baixo, pontas viradas para cima nos cantos.
        for (int y = 57; y <= 82; y++)
        {
            float k = (y - 57) / 25f;                   // 0 embaixo, 1 no topo
            int meia = Mathf.RoundToInt(Mathf.Lerp(47f, 25f, Mathf.Pow(k, 0.8f)));
            for (int x = 48 - meia; x <= 47 + meia; x++)
            {
                bool linha = (x - 48 + 100) % 4 == 0;
                bool esquerda = x < 48 - meia / 3;
                Color32 c = linha ? telhaEscura : esquerda || y > 76 ? telhaClara : telha;
                t.P(x, y, c);
            }
        }
        // Beiral (fileira de pontas das telhas) e as pontas curvas.
        for (int x = 1; x <= 94; x++) t.P(x, 57, x % 4 == 0 ? ouro : telhaEscura);
        for (int k = 0; k < 6; k++)
        {
            t.P(0 + k / 2, 58 + k, telha); t.P(1 + k / 2, 58 + k, telhaClara);
            t.P(95 - k / 2, 58 + k, telha); t.P(94 - k / 2, 58 + k, telha);
        }
        // Cumeeira dourada com enfeites nas pontas.
        t.Ret(22, 83, 73, 85, ouro);
        for (int x = 22; x <= 73; x++) t.P(x, 83, ouroEscuro);
        for (int k = 0; k < 5; k++) { t.P(21 - k / 2, 85 + k, ouro); t.P(74 + k / 2, 85 + k, ouro); t.P(22 - k / 2, 85 + k, ouroEscuro); }
        t.Ret(46, 86, 49, 89, ouro);   // pérola no meio da cumeeira
        t.P(46, 89, C(255, 240, 180));

        t.Contornar();
        return t.Px;
    }

    // Boneco de treino de madeira (20×34 px): poste com três braços curtos.
    public static Color32[] DesenharBoneco()
    {
        var t = new Tela(20, 34);
        Color32 claro = C(190, 138, 82), meio = C(150, 102, 58), escuro = C(108, 70, 40), faixa = C(196, 52, 46);
        for (int x = 3; x < 17; x++) t.P(x, 0, C(0, 0, 0, 80));
        t.Ret(6, 1, 13, 3, escuro);                          // base
        t.Ret(7, 3, 12, 30, meio);
        for (int y = 3; y <= 30; y++) { t.P(7, y, claro); t.P(8, y, claro); t.P(12, y, escuro); }
        t.Ret(7, 31, 12, 32, claro);                          // topo
        t.Ret(2, 22, 6, 24, meio); t.Ret(2, 24, 6, 24, claro);    // braço esquerdo
        t.Ret(13, 18, 17, 20, meio); t.Ret(13, 20, 17, 20, claro); // braço direito
        t.Ret(5, 12, 6, 14, meio); t.Ret(13, 12, 14, 14, escuro);   // perna
        t.Ret(7, 26, 12, 27, faixa);                          // faixa vermelha
        t.P(13, 27, faixa); t.P(14, 26, faixa); t.P(14, 25, C(150, 36, 32));
        t.Contornar();
        return t.Px;
    }
}
