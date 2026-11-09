using UnityEngine;

// Sprites da HUD do jogo (hotbar, mochila, barras de vida/estamina e
// ícones), desenhados em código com a mesma paleta do TemaUI:
// laca vermelha, friso dourado, madeira escura e jade.
public static class ArteHud
{
    private static readonly Color32 Contorno = new Color32(24, 10, 8, 255);
    private static readonly Color32 Ouro = new Color32(226, 184, 88, 255);
    private static readonly Color32 OuroClaro = new Color32(255, 230, 150, 255);
    private static readonly Color32 OuroEscuro = new Color32(130, 92, 34, 255);
    private static readonly Color32 Madeira = new Color32(46, 30, 26, 255);
    private static readonly Color32 MadeiraClara = new Color32(64, 44, 36, 255);
    private static readonly Color32 MadeiraEscura = new Color32(30, 18, 16, 255);
    private static readonly Color32 Jade = new Color32(90, 190, 140, 255);
    private static readonly Color32 Vazio = new Color32(0, 0, 0, 0);

    private static Sprite slot, slotSelecionado, moldura, preenchimento;
    private static Sprite coracao, raio, espiral;

    // Slot 24x24: madeira com friso dourado, luz em cima e sombra interna.
    public static Sprite Slot => slot != null ? slot : (slot = CriarSlot());

    // Moldura 24x24 de seleção (só a borda, dourada e brilhante).
    public static Sprite SlotSelecionado => slotSelecionado != null ? slotSelecionado : (slotSelecionado = CriarSelecao());

    // Moldura de barra 14x10 (fatiada, borda 4).
    public static Sprite MolduraBarra => moldura != null ? moldura : (moldura = CriarMolduraBarra());

    // Preenchimento de barra 4x7 em tons de cinza (tingido pela cor da barra).
    public static Sprite PreenchimentoBarra => preenchimento != null ? preenchimento : (preenchimento = CriarPreenchimento());


    public static Sprite Coracao => coracao != null ? coracao : (coracao = Icone(new[]
    {
        ".........",
        ".OO...OO.",
        "OrrO.OrrO",
        "OrLrOrrrO",
        "OrrrrrrrO",
        ".OrrrrrO.",
        "..OrrrO..",
        "...OrO...",
        "....O....",
    }));

    public static Sprite Raio => raio != null ? raio : (raio = Icone(new[]
    {
        ".....OOO.",
        "....OyyO.",
        "...OyyO..",
        "..OyyOOO.",
        ".OyyyyyO.",
        ".OOOyyO..",
        "...OyO...",
        "..OyO....",
        "..OO.....",
    }));

    private static Sprite gema;

    // Pedra Espiritual (o dinheiro): gema de jade lapidada.
    public static Sprite Gema => gema != null ? gema : (gema = Icone(new[]
    {
        "...OOO...",
        "..OjkjO..",
        ".OjkjjjO.",
        "OjkjjjjjO",
        "OjjjjjjgO",
        ".OjjjjgO.",
        "..OjjgO..",
        "...OgO...",
        "....O....",
    }));

    private static Sprite gotaQi;

    // Qi de uso (gasto pela espada voadora): gota de energia azul-celeste.
    public static Sprite GotaQi => gotaQi != null ? gotaQi : (gotaQi = Icone(new[]
    {
        "....O....",
        "...ObO...",
        "..ObbbO..",
        ".ObcbbbO.",
        ".ObcbbbO.",
        "ObcbbbbdO",
        "ObbbbbddO",
        ".ObbbddO.",
        "..OOOOO..",
    }));

    public static Sprite Espiral => espiral != null ? espiral : (espiral = Icone(new[]
    {
        "..OOOOO..",
        ".OjjjjjO.",
        "OjjOOOjjO",
        "OjO.OjOjO",
        "OjO.jjOjO",
        "OjjOOOjjO",
        ".OjjjjO..",
        "..OOOOjO.",
        "......O..",
    }));

    // ------------------------------------------------------------------

    private static Sprite CriarSlot()
    {
        const int T = 24;
        var px = new Color32[T * T];
        for (int x = 0; x < T; x++)
            for (int y = 0; y < T; y++)
            {
                int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(T - 1 - x, T - 1 - y));
                bool luz = y >= T - 1 - x;   // metade de cima/esquerda
                Color32 c;
                if (d == 0) c = Contorno;
                else if (d == 1) c = luz ? Ouro : OuroEscuro;
                else if (d == 2) c = Contorno;
                else if (d == 3) c = luz ? MadeiraEscura : MadeiraClara;   // sombra interna
                else c = (x + y * 3) % 11 == 0 ? MadeiraClara : Madeira;
                if ((x == 0 || x == T - 1) && (y == 0 || y == T - 1)) c = Vazio;
                px[y * T + x] = c;
            }
        // Cravos dourados nos cantos.
        foreach (var (cx, cy) in new[] { (3, 3), (T - 4, 3), (3, T - 4), (T - 4, T - 4) })
            px[cy * T + cx] = OuroEscuro;
        return Fazer(px, T, T, Vector4.zero);
    }

    private static Sprite CriarSelecao()
    {
        const int T = 24;
        var px = new Color32[T * T];
        for (int x = 0; x < T; x++)
            for (int y = 0; y < T; y++)
            {
                int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(T - 1 - x, T - 1 - y));
                Color32 c = d == 0 ? OuroClaro : d == 1 ? Ouro : d == 2 ? new Color32(255, 230, 150, 110) : Vazio;
                if ((x == 0 || x == T - 1) && (y == 0 || y == T - 1)) c = Vazio;
                px[y * T + x] = c;
            }
        // Pontas em losango no meio de cada lado.
        foreach (var (cx, cy) in new[] { (T / 2, 0), (T / 2 - 1, 0), (T / 2, T - 1), (T / 2 - 1, T - 1), (0, T / 2), (0, T / 2 - 1), (T - 1, T / 2), (T - 1, T / 2 - 1) })
            px[cy * T + cx] = Jade;
        return Fazer(px, T, T, Vector4.zero);
    }

    private static Sprite CriarMolduraBarra()
    {
        const int L = 14, A = 10;
        var px = new Color32[L * A];
        for (int x = 0; x < L; x++)
            for (int y = 0; y < A; y++)
            {
                int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(L - 1 - x, A - 1 - y));
                Color32 c = d == 0 ? Contorno : d == 1 ? (y >= A / 2 ? Ouro : OuroEscuro) : d == 2 ? Contorno : MadeiraEscura;
                if ((x == 0 || x == L - 1) && (y == 0 || y == A - 1)) c = Vazio;
                px[y * L + x] = c;
            }
        return Fazer(px, L, A, new Vector4(4, 4, 4, 4));
    }

    private static Sprite CriarPreenchimento()
    {
        // De baixo para cima: sombra, corpo, brilho, corpo.
        float[] tons = { 0.55f, 0.72f, 0.82f, 0.88f, 0.94f, 1f, 0.8f };
        const int L = 4, A = 7;
        var px = new Color32[L * A];
        for (int y = 0; y < A; y++)
            for (int x = 0; x < L; x++)
            {
                byte v = (byte)(tons[y] * 255);
                px[y * L + x] = new Color32(v, v, v, 255);
            }
        return Fazer(px, L, A, Vector4.zero);
    }

    private static Sprite Icone(string[] grade)
    {
        int a = grade.Length, l = grade[0].Length;
        var px = new Color32[l * a];
        for (int y = 0; y < a; y++)
            for (int x = 0; x < l; x++)
            {
                char ch = grade[a - 1 - y][x];
                px[y * l + x] = ch switch
                {
                    'O' => Contorno,
                    'r' => new Color32(220, 60, 50, 255),
                    'L' => new Color32(255, 170, 150, 255),
                    'y' => new Color32(150, 220, 90, 255),
                    'j' => new Color32(120, 210, 170, 255),
                    'k' => new Color32(205, 255, 225, 255),
                    'g' => new Color32(40, 120, 90, 255),
                    'b' => new Color32(90, 170, 240, 255),
                    'c' => new Color32(210, 240, 255, 255),
                    'd' => new Color32(40, 90, 170, 255),
                    _ => Vazio,
                };
            }
        return Fazer(px, l, a, Vector4.zero);
    }

    private static Sprite Fazer(Color32[] px, int l, int a, Vector4 borda)
    {
        var tex = new Texture2D(l, a, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, l, a), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, borda);
    }
}
