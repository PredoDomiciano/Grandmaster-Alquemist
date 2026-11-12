using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Peças da interface no tema do jogo (xianxia): moldura de laca vermelha com
// friso dourado e nuvens nos cantos, fundo de madeira escura, botões em forma
// de placa de laca, divisor dourado com uma joia de jade e setas douradas.
// Tudo é desenhado em pixel art por código (sem arquivos de imagem) e
// guardado em cache; as janelas (diálogo, seletor de andar, avisos) só
// montam os pedaços.
public static class TemaUI
{
    // Paleta.
    public static readonly Color Ouro = new Color32(236, 196, 104, 255);
    public static readonly Color OuroClaro = new Color32(255, 232, 160, 255);
    public static readonly Color Creme = new Color32(240, 228, 200, 255);
    public static readonly Color CremeApagado = new Color32(190, 170, 140, 255);
    public static readonly Color Jade = new Color32(120, 210, 160, 255);
    public static readonly Color VermelhoAviso = new Color32(240, 110, 90, 255);

    private static readonly Color32 Contorno = new Color32(24, 10, 8, 255);
    private static readonly Color32[] Laca = { new Color32(84, 16, 16, 255), new Color32(124, 26, 24, 255), new Color32(166, 40, 34, 255), new Color32(204, 66, 52, 255), new Color32(234, 112, 86, 255) };
    private static readonly Color32 OuroPx = new Color32(226, 184, 88, 255);
    private static readonly Color32 OuroEscuroPx = new Color32(130, 92, 34, 255);
    private static readonly Color32 Madeira = new Color32(34, 22, 20, 255);
    private static readonly Color32 JadePx = new Color32(90, 190, 140, 255);
    private static readonly Color32 JadeClaroPx = new Color32(170, 236, 196, 255);

    // Cada pixel da arte vira 4 pixels de tela (no Canvas de referência 1920x1080).
    public const float EscalaPixel = 4f;

    private static Sprite painel, botao, botaoDestaque, divisor, seta, placaPequena;
    private static TMP_FontAsset fonte;

    public static Sprite Painel => painel != null ? painel : (painel = CriarPainel());
    public static Sprite Botao => botao != null ? botao : (botao = CriarBotao(false));
    public static Sprite BotaoDestaque => botaoDestaque != null ? botaoDestaque : (botaoDestaque = CriarBotao(true));
    public static Sprite Divisor => divisor != null ? divisor : (divisor = CriarDivisor());
    public static Sprite Seta => seta != null ? seta : (seta = CriarSeta());
    public static Sprite PlacaPequena => placaPequena != null ? placaPequena : (placaPequena = CriarPlacaPequena());

    // A mesma fonte do HUD do jogo (Teachers); se não estiver carregada, a padrão.
    public static TMP_FontAsset Fonte
    {
        get
        {
            if (fonte != null) return fonte;
            foreach (TMP_FontAsset f in Resources.FindObjectsOfTypeAll<TMP_FontAsset>())
            {
                if (f.name.StartsWith("Teachers-Bold")) { fonte = f; break; }
                if (fonte == null && f.name.StartsWith("Teachers")) fonte = f;
            }
            return fonte != null ? fonte : TMP_Settings.defaultFontAsset;
        }
    }

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    public static Canvas CriarCanvas(string nome, int ordem)
    {
        GarantirEventSystem();
        var raiz = new GameObject(nome);
        var canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = ordem;
        var escala = raiz.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        raiz.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static Image CriarImagem(string nome, Transform pai, Sprite sprite, Color cor, Vector2 tamanho, bool fatiada)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(pai, false);
        var img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.color = cor;
        if (sprite != null && fatiada)
        {
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f / EscalaPixel;
        }
        ((RectTransform)go.transform).sizeDelta = tamanho;
        return img;
    }

    // Janela: sombra + moldura temática.
    public static RectTransform CriarJanela(Transform pai, Vector2 tamanho)
    {
        Image sombra = CriarImagem("Sombra", pai, Painel, new Color(0f, 0f, 0f, 0.45f), tamanho, true);
        ((RectTransform)sombra.transform).anchoredPosition = new Vector2(10f, -12f);
        Image janela = CriarImagem("Janela", pai, Painel, Color.white, tamanho, true);
        return (RectTransform)janela.transform;
    }

    public static TextMeshProUGUI CriarTexto(string nome, Transform pai, float tamanho, Color cor, Vector2 caixa, Vector2 posicao)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.font = Fonte;
        tmp.fontSize = tamanho;
        tmp.color = cor;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = caixa;
        rt.anchoredPosition = posicao;
        return tmp;
    }

    // Texto que não pode quebrar linha: encolhe a fonte (até "minimo") para caber
    // na caixa, em vez de cair por cima da linha de baixo.
    public static TextMeshProUGUI CaberNumaLinha(TextMeshProUGUI t, float minimo)
    {
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.fontSizeMax = t.fontSize;
        t.fontSizeMin = Mathf.Min(minimo, t.fontSize);
        t.enableAutoSizing = true;
        t.overflowMode = TextOverflowModes.Ellipsis;
        return t;
    }

    // Título dourado com sombra escura e o divisor logo abaixo.
    public static TextMeshProUGUI CriarTitulo(Transform pai, float largura, float y)
    {
        TextMeshProUGUI titulo = CriarTexto("Titulo", pai, 54, Ouro, new Vector2(largura, 70f), new Vector2(0f, y));
        titulo.fontStyle = FontStyles.Bold;
        titulo.outlineWidth = 0.18f;
        titulo.outlineColor = new Color32(40, 14, 10, 255);
        Image linha = CriarImagem("Divisor", pai, Divisor, Color.white, new Vector2(Divisor.rect.width, Divisor.rect.height) * EscalaPixel, false);
        ((RectTransform)linha.transform).anchoredPosition = new Vector2(0f, y - 46f);
        return titulo;
    }

    public static BotaoDialogo CriarBotao(string nome, Transform pai, Vector2 tamanho, Vector2 posicao)
    {
        Image img = CriarImagem(nome, pai, Botao, Color.white, tamanho, true);
        var rt = (RectTransform)img.transform;
        rt.anchoredPosition = posicao;
        var botao = img.gameObject.AddComponent<Button>();
        botao.transition = Selectable.Transition.None; // o destaque é feito pelo BotaoDialogo

        TextMeshProUGUI rotulo = CriarTexto("Rotulo", img.transform, 38, Creme, tamanho, Vector2.zero);
        rotulo.fontStyle = FontStyles.Bold;
        rotulo.textWrappingMode = TextWrappingModes.NoWrap;
        rotulo.enableAutoSizing = true;
        rotulo.fontSizeMin = 20;
        rotulo.fontSizeMax = tamanho.y * 0.42f;
        rotulo.margin = new Vector4(24f, 0f, 24f, 6f);

        var componente = img.gameObject.AddComponent<BotaoDialogo>();
        componente.Configurar(img, rotulo);
        return componente;
    }

    public static Button CriarSeta(Transform pai, bool esquerda, Vector2 posicao)
    {
        Image img = CriarImagem(esquerda ? "Seta Esquerda" : "Seta Direita", pai, Seta, Ouro, new Vector2(Seta.rect.width, Seta.rect.height) * EscalaPixel, false);
        var rt = (RectTransform)img.transform;
        rt.anchoredPosition = posicao;
        if (esquerda) rt.localScale = new Vector3(-1f, 1f, 1f);
        var botao = img.gameObject.AddComponent<Button>();
        var cores = botao.colors;
        cores.normalColor = Ouro;
        cores.highlightedColor = OuroClaro;
        cores.pressedColor = new Color(0.8f, 0.6f, 0.3f);
        cores.selectedColor = Ouro;
        cores.disabledColor = new Color(0.4f, 0.35f, 0.3f, 0.5f);
        botao.colors = cores;
        img.color = Color.white;
        return botao;
    }

    public static void Esticar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    public static void GarantirEventSystem()
    {
        if (EventSystem.current != null) return;
        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    // ------------------------------------------------------------------
    // Desenho dos sprites (pixel art)
    // ------------------------------------------------------------------

    // Moldura 32x32 fatiada (borda de 11 px): contorno, laca vermelha com luz
    // em cima, friso dourado duplo, nuvenzinha dourada em cada canto e fundo
    // de madeira escura com veio.
    private static Sprite CriarPainel()
    {
        const int T = 32, B = 11;
        var px = new Color32[T * T];
        for (int x = 0; x < T; x++)
            for (int y = 0; y < T; y++)
            {
                int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(T - 1 - x, T - 1 - y));
                bool cimaEsq = y >= T - 1 - x;                 // metade de cima/esquerda pega luz
                Color32 c;
                if (d == 0) c = Contorno;
                else if (d == 1) c = cimaEsq ? Laca[4] : Laca[2];
                else if (d == 2) c = cimaEsq ? Laca[3] : Laca[1];
                else if (d == 3) c = Laca[1];
                else if (d == 4) c = OuroPx;
                else if (d == 5) c = OuroEscuroPx;
                else if (d == 6) c = Contorno;
                else
                {
                    int veio = (y * 7 + (x / 5) * 3) % 9 == 0 ? 6 : 0;
                    c = new Color32((byte)(Madeira.r + veio), (byte)(Madeira.g + veio / 2), (byte)(Madeira.b + veio / 2), 248);
                }
                px[y * T + x] = c;
            }

        // Nuvem dourada (espiral em "L") dentro de cada canto.
        int[,] nuvem = { { 0, 0 }, { 1, 0 }, { 2, 0 }, { 0, 1 }, { 0, 2 }, { 2, 1 }, { 2, 2 }, { 1, 2 } };
        foreach (var (sx, sy) in new[] { (1, 1), (-1, 1), (1, -1), (-1, -1) })
        {
            int cx = sx > 0 ? 7 : T - 8, cy = sy > 0 ? 7 : T - 8;
            for (int i = 0; i < nuvem.GetLength(0); i++)
                px[(cy + nuvem[i, 1] * sy) * T + cx + nuvem[i, 0] * sx] = OuroPx;
            px[(cy + sy) * T + cx + sx] = JadePx;      // joia no meio da espiral
        }
        return Fazer(px, T, T, new Vector4(B, B, B, B));
    }

    // Placa de botão 32x16 (borda 6): laca com friso; a versão destacada é mais
    // clara, com friso dourado forte e brilho no topo.
    private static Sprite CriarBotao(bool destaque)
    {
        const int L = 32, A = 16;
        var px = new Color32[L * A];
        for (int x = 0; x < L; x++)
            for (int y = 0; y < A; y++)
            {
                int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(L - 1 - x, A - 1 - y));
                Color32 c;
                if (d == 0) c = Contorno;
                else if (d == 1) c = destaque ? OuroPx : OuroEscuroPx;
                else if (d == 2 && destaque) c = new Color32(255, 226, 140, 255);
                else
                {
                    float k = y / (float)(A - 1);
                    int tom = destaque ? (k > 0.7f ? 4 : k > 0.35f ? 3 : 2) : (k > 0.7f ? 3 : k > 0.35f ? 2 : 1);
                    c = Laca[tom];
                    if (y == 2 && d > 1) c = Laca[Mathf.Max(0, tom - 1)];   // sombra embaixo
                }
                // Cantos arredondados.
                if ((x == 0 || x == L - 1) && (y == 0 || y == A - 1)) c = new Color32(0, 0, 0, 0);
                px[y * L + x] = c;
            }
        // Pinos dourados nas pontas (decoração).
        foreach (int x in new[] { 4, L - 5 }) { px[(A / 2) * L + x] = destaque ? JadeClaroPx : OuroPx; }
        return Fazer(px, L, A, new Vector4(6, 6, 6, 6));
    }

    // Divisor 96x7: linha dourada que some nas pontas e joia de jade no centro.
    private static Sprite CriarDivisor()
    {
        const int L = 96, A = 7;
        var px = new Color32[L * A];
        int meio = L / 2;
        for (int x = 4; x < L - 4; x++)
        {
            float k = 1f - Mathf.Abs(x - meio) / (float)(meio - 4);
            byte alfa = (byte)Mathf.Clamp(255 * Mathf.Sqrt(k) * 1.2f, 0, 255);
            px[3 * L + x] = new Color32(OuroPx.r, OuroPx.g, OuroPx.b, alfa);
            px[2 * L + x] = new Color32(OuroEscuroPx.r, OuroEscuroPx.g, OuroEscuroPx.b, (byte)(alfa / 2));
        }
        for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
            {
                int dist = Mathf.Abs(dx) + Mathf.Abs(dy);
                if (dist > 3) continue;
                Color32 c = dist == 3 ? OuroPx : (dx + dy < 0 ? JadeClaroPx : JadePx);
                px[(3 + dy) * L + meio + dx] = c;
            }
        foreach (int x in new[] { meio - 12, meio + 12 }) { px[3 * L + x] = JadeClaroPx; }
        return Fazer(px, L, A, Vector4.zero);
    }

    // Seta 10x12 apontando para a direita (a esquerda é espelhada).
    private static Sprite CriarSeta()
    {
        const int L = 10, A = 12;
        var px = new Color32[L * A];
        for (int y = 0; y < A; y++)
        {
            int meia = 5 - Mathf.Abs(y - 5);
            if (y == 11) meia = -1;
            for (int x = 0; x <= meia * 2 && x < L; x++)
            {
                bool borda = x == meia * 2 || x == 0 || y == 0 || y == 10;
                px[y * L + x + 1] = borda ? Contorno : (y > 5 ? new Color32(255, 255, 255, 255) : new Color32(220, 220, 220, 255));
            }
        }
        return Fazer(px, L, A, Vector4.zero);
    }

    // Placa pequena 24x12 (borda 5) para o HUD do andar.
    private static Sprite CriarPlacaPequena()
    {
        const int L = 24, A = 12;
        var px = new Color32[L * A];
        for (int x = 0; x < L; x++)
            for (int y = 0; y < A; y++)
            {
                int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(L - 1 - x, A - 1 - y));
                Color32 c = d == 0 ? Contorno : d == 1 ? OuroPx : d == 2 ? Laca[1] : new Color32(Madeira.r, Madeira.g, Madeira.b, 235);
                if ((x == 0 || x == L - 1) && (y == 0 || y == A - 1)) c = new Color32(0, 0, 0, 0);
                px[y * L + x] = c;
            }
        return Fazer(px, L, A, new Vector4(5, 5, 5, 5));
    }

    private static Sprite Fazer(Color32[] px, int l, int a, Vector4 borda)
    {
        var tex = new Texture2D(l, a, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, l, a), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, borda);
    }
}
