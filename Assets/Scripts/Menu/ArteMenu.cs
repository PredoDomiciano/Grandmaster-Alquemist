using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Kit do menu novo (pixel art desenhada em Docs/Menu/gerador/menu_novo.js; peças em Resources/MenuNovo,
// gravadas com "node Docs/Menu/gerador/menu_novo.js --assets").
// Tudo é posicionado em "pixels da arte" de uma tela de 480x270, do mesmo jeito das prévias
// (Docs/Menu/previas): 1 pixel da arte = 4 unidades do Canvas de 1920x1080. Assim as medidas do
// gerador (x, y, largura, altura) são copiadas direto para cá.
public static class ArteMenu
{
    public const float E = 4f;

    public static readonly Color OuroTexto = new Color32(255, 226, 140, 255);
    public static readonly Color CremeTexto = new Color32(240, 228, 200, 255);
    public static readonly Color AbaApagada = new Color32(200, 180, 150, 255);
    public static readonly Color Apagado = new Color32(150, 132, 112, 255);
    public static readonly Color Dica = new Color32(214, 196, 170, 255);
    public static readonly Color TextoTecla = new Color32(58, 36, 24, 255);
    public static readonly Color Contorno = new Color32(24, 10, 8, 255);
    public static readonly Color ContornoTitulo = new Color32(58, 12, 8, 255);
    public static readonly Color Escuro = new Color(10f / 255f, 4f / 255f, 8f / 255f, 0.55f);

    // as mesmas cores do gerador (madeira, laca, ouro escuro e contorno)
    public static readonly Color32 CONT = new Color32(24, 10, 8, 255), OURO_E = new Color32(130, 92, 34, 255);
    public static readonly Color32[] MAD = { new Color32(30, 19, 17, 255), new Color32(44, 28, 24, 255), new Color32(58, 38, 31, 255), new Color32(76, 51, 40, 255), new Color32(96, 66, 50, 255) };
    public static readonly Color32[] LACA = { new Color32(84, 16, 16, 255), new Color32(124, 26, 24, 255), new Color32(166, 40, 34, 255), new Color32(204, 66, 52, 255), new Color32(234, 112, 86, 255) };

    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite S(string nome)
    {
        if (cache.TryGetValue(nome, out Sprite s) && s != null) return s;
        s = Resources.Load<Sprite>("MenuNovo/" + nome);
        if (s == null) Debug.LogWarning("[MenuNovo] Falta a peça " + nome + " em Resources/MenuNovo (rode node Docs/Menu/gerador/menu_novo.js --assets).");
        cache[nome] = s;
        return s;
    }

    // As peças estão no projeto? (sem elas fica o menu antigo)
    public static bool TemArte => Resources.Load<Sprite>("MenuNovo/Fundo") != null;

    // ------------------------------------------------------------------
    // Telas e grupos
    // ------------------------------------------------------------------

    // Canvas próprio + a "tela" de 1920x1080 no meio (onde valem as coordenadas da arte).
    public static RectTransform CriarTela(string nome, int ordem, out Canvas canvas)
    {
        canvas = TemaUI.CriarCanvas(nome, ordem);
        var tela = new GameObject("Tela", typeof(RectTransform)).GetComponent<RectTransform>();
        tela.SetParent(canvas.transform, false);
        tela.anchorMin = tela.anchorMax = new Vector2(0.5f, 0.5f);
        tela.pivot = new Vector2(0.5f, 0.5f);
        tela.sizeDelta = new Vector2(480f * E, 270f * E);
        return tela;
    }

    // Grupo do tamanho do pai (as coordenadas de dentro continuam as da tela inteira).
    public static RectTransform Grupo(string nome, Transform pai)
    {
        var g = new GameObject(nome, typeof(RectTransform)).GetComponent<RectTransform>();
        g.SetParent(pai, false);
        TemaUI.Esticar(g);
        return g;
    }

    // Retângulo com o canto de cima à esquerda em (x, y), em pixels da arte.
    public static void Por(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x * E, -y * E);
        rt.sizeDelta = new Vector2(w * E, h * E);
    }

    public static Image Imagem(string nome, Transform pai, string peca, float x, float y)
    {
        Sprite s = S(peca);
        var img = new GameObject(nome, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(pai, false);
        img.sprite = s;
        img.raycastTarget = false;
        Por(img.rectTransform, x, y, s != null ? s.rect.width : 8f, s != null ? s.rect.height : 8f);
        return img;
    }

    // Retângulo de uma cor só (sem sprite).
    public static Image Bloco(string nome, Transform pai, Color cor, float x, float y, float w, float h)
    {
        var img = new GameObject(nome, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(pai, false);
        img.color = cor;
        img.raycastTarget = false;
        Por(img.rectTransform, x, y, w, h);
        return img;
    }

    // Escurece a tela inteira (cobre também as bordas fora dos 16:9) e segura os cliques.
    public static Image Veu(Transform canvas, Color cor)
    {
        var img = new GameObject("Veu", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        img.transform.SetParent(canvas, false);
        img.transform.SetAsFirstSibling();
        TemaUI.Esticar(img.rectTransform);
        img.color = cor;
        return img;
    }

    // Fundo pintado cobrindo a tela toda (corta as sobras se a janela não for 16:9).
    public static Image Fundo(Transform canvas)
    {
        var img = new GameObject("Fundo", typeof(RectTransform), typeof(Image), typeof(AspectRatioFitter)).GetComponent<Image>();
        img.transform.SetParent(canvas, false);
        img.transform.SetAsFirstSibling();
        img.sprite = S("Fundo");
        img.raycastTarget = true;
        var ajuste = img.GetComponent<AspectRatioFitter>();
        ajuste.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        ajuste.aspectRatio = 16f / 9f;
        return img;
    }

    // Texto na fonte do jogo, numa linha só (encolhe para caber, útil no inglês), com contorno escuro.
    // tamanho = o mesmo número das prévias (px numa tela de 1920x1080).
    public static TextMeshProUGUI Texto(string nome, Transform pai, string texto, float x, float y, float w, float h,
        float tamanho, Color cor, TextAlignmentOptions alinhar = TextAlignmentOptions.Center, bool contorno = true, Color? corContorno = null)
    {
        var t = new GameObject(nome, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.transform.SetParent(pai, false);
        t.font = TemaUI.Fonte;
        t.text = texto;
        t.fontSize = tamanho;
        t.color = cor;
        t.alignment = alinhar;
        t.raycastTarget = false;
        t.characterSpacing = 2f;
        Por(t.rectTransform, x, y, w, h);
        TemaUI.CaberNumaLinha(t, tamanho * 0.6f);
        t.overflowMode = TextOverflowModes.Overflow;
        if (contorno)
        {
            // criado com o painel ligado (contorno em texto desligado dá erro no TMP)
            t.outlineWidth = 0.22f;
            t.outlineColor = corContorno ?? Contorno;
        }
        return t;
    }

    // ------------------------------------------------------------------
    // Botão: placa de laca (normal / em foco / apertado / desligado) com a seta de jade ao lado
    // ------------------------------------------------------------------

    public static Button Botao(string nome, Transform pai, string texto, float x, float y, int largura, Action aoClicar)
    {
        Image img = Imagem(nome, pai, "Botao" + largura + "_normal", x, y);
        img.raycastTarget = true;
        var b = img.gameObject.AddComponent<Button>();
        b.targetGraphic = img;
        b.transition = Selectable.Transition.SpriteSwap;
        Sprite foco = S("Botao" + largura + "_foco");
        b.spriteState = new SpriteState
        {
            highlightedSprite = foco,
            selectedSprite = foco,
            pressedSprite = S("Botao" + largura + "_apertado"),
            disabledSprite = Resources.Load<Sprite>("MenuNovo/Botao" + largura + "_desligado") ?? img.sprite,
        };
        if (aoClicar != null) b.onClick.AddListener(() => aoClicar());

        float alto = img.sprite != null ? img.sprite.rect.height - 2f : 16f;   // a peça tem 2 px de sombra embaixo
        TextMeshProUGUI rotulo = Texto("Rotulo", img.transform, texto, 0f, -1f, largura, alto, alto >= 18f ? 34f : 28f, CremeTexto);
        Image seta = Imagem("Seta", img.transform, "Seta", -11f, Mathf.Floor(alto / 2f) - 5f);
        Foco.Ligar(b, rotulo, seta, CremeTexto, OuroTexto);
        return b;
    }

    // ------------------------------------------------------------------
    // Linha de opção: rótulo à esquerda (com a seta quando em foco) e o controle à direita.
    // A linha inteira é a área do mouse; passar por cima já põe o foco no controle.
    // ------------------------------------------------------------------

    public static TextMeshProUGUI Rotulo(Transform pai, string texto, float y, out Image seta)
    {
        seta = Imagem("Seta", pai, "Seta", 84f, y + 1f);
        return Texto("Rotulo " + texto, pai, texto, 96f, y, 160f, 13f, 30f, CremeTexto, TextAlignmentOptions.MidlineLeft);
    }

    private static Image AreaDaLinha(Transform pai, float y, GameObject alvo)
    {
        Image area = Bloco("Linha", pai, new Color(0f, 0f, 0f, 0f), 82f, y - 2f, 318f, 17f);
        area.raycastTarget = true;
        area.transform.SetAsFirstSibling();
        area.gameObject.AddComponent<FocoAoPassar>().alvo = alvo;
        return area;
    }

    // Caixa de seleção: a linha inteira é o Toggle (clicar no texto também liga/desliga).
    public static Toggle Caixa(Transform pai, string texto, float y, bool valor, Action<bool> aoMudar)
    {
        TextMeshProUGUI rotulo = Rotulo(pai, texto, y, out Image seta);
        Image area = Bloco("Linha " + texto, pai, new Color(0f, 0f, 0f, 0f), 82f, y - 2f, 318f, 17f);
        area.raycastTarget = true;
        Image caixa = Imagem("Caixa", pai, valor ? "CaixaLigada" : "CaixaDesligada", 372f, y);
        var tg = area.gameObject.AddComponent<Toggle>();
        tg.transition = Selectable.Transition.None;
        tg.targetGraphic = area;
        tg.SetIsOnWithoutNotify(valor);
        tg.onValueChanged.AddListener(v => aoMudar(v));
        area.gameObject.AddComponent<FocoAoPassar>();
        Foco f = Foco.Ligar(tg, rotulo, seta, CremeTexto, OuroTexto);
        f.caixa = caixa;
        return tg;
    }

    // Barra de volume com o pino de moeda e a porcentagem à direita.
    public static Slider Barra(Transform pai, string texto, float y, float valor, Action<float> aoMudar)
    {
        TextMeshProUGUI rotulo = Rotulo(pai, texto, y, out Image seta);
        const float bx = 210f, largura = 140f;
        Image fundo = Imagem("Barra " + texto, pai, "BarraVazia", bx, y + 3f);
        fundo.raycastTarget = true;
        Image cheia = Imagem("Cheia", fundo.transform, "BarraCheia", 0f, 0f);
        cheia.type = Image.Type.Filled;
        cheia.fillMethod = Image.FillMethod.Horizontal;
        cheia.fillOrigin = (int)Image.OriginHorizontal.Left;

        // área do pino: do 2º ao penúltimo pixel da barra (onde a parte cheia começa e termina)
        var area = new GameObject("AreaPino", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(fundo.transform, false);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(2f * E, 0f); area.offsetMax = new Vector2(-2f * E, 0f);
        Image pino = Imagem("Pino", area, "Moeda", 0f, 0f);
        pino.raycastTarget = true;
        RectTransform rp = pino.rectTransform;
        rp.pivot = new Vector2(0.5f, 0.5f);
        rp.sizeDelta = new Vector2(13f * E, 6f * E);   // a altura soma com a da área (8 px): moeda de 14 px

        TextMeshProUGUI pct = Texto("Porcentagem", pai, "", 356f, y, 36f, 13f, 30f, CremeTexto, TextAlignmentOptions.MidlineRight);

        var barra = fundo.gameObject.AddComponent<Slider>();
        barra.direction = Slider.Direction.LeftToRight;
        barra.minValue = 0f; barra.maxValue = 1f;
        barra.handleRect = rp;
        barra.targetGraphic = pino;
        barra.transition = Selectable.Transition.SpriteSwap;
        barra.spriteState = new SpriteState { highlightedSprite = S("MoedaFoco"), selectedSprite = S("MoedaFoco"), pressedSprite = S("MoedaFoco") };
        Action<float> mostrar = v =>
        {
            cheia.fillAmount = Mathf.Clamp01((2f + (largura - 4f) * v + 1f) / largura);
            pct.text = Mathf.RoundToInt(v * 100f) + "%";
        };
        barra.SetValueWithoutNotify(valor);
        mostrar(valor);
        barra.onValueChanged.AddListener(v => { mostrar(v); aoMudar(v); });
        fundo.gameObject.AddComponent<FocoAoPassar>();
        AreaDaLinha(pai, y, barra.gameObject);
        Foco f = Foco.Ligar(barra, rotulo, seta, CremeTexto, OuroTexto);
        f.extra = pct;
        return barra;
    }

    // Lista (escolha entre opções), aberta por clique: ver ListaMenu.
    public static ListaMenu Lista(Transform pai, RectTransform tela, string texto, float y, List<string> opcoes, int valor, Action<int> aoMudar)
    {
        TextMeshProUGUI rotulo = Rotulo(pai, texto, y, out Image seta);
        ListaMenu lista = ListaMenu.Criar(pai, tela, 236f, y - 2f, opcoes, valor, aoMudar);
        AreaDaLinha(pai, y, lista.gameObject);
        Foco.Ligar(lista.Botao, rotulo, seta, CremeTexto, OuroTexto);
        return lista;
    }

    // Tecla desenhada (dica de controle) com o texto em cima e a legenda ao lado.
    public static void DicaTecla(Transform pai, string tecla, string legenda, float x, float y)
    {
        int larg = tecla.Length > 1 ? 20 : 14;
        Imagem("Tecla " + tecla, pai, "Tecla" + larg, x, y);
        Texto("Letra " + tecla, pai, tecla, x, y - 0.5f, larg, 12f, tecla.Length > 1 ? 22f : 24f, TextoTecla, TextAlignmentOptions.Center, false);
        Texto("Legenda " + legenda, pai, legenda, x + larg + 3f, y, 60f, 13f, 24f, CremeTexto, TextAlignmentOptions.MidlineLeft);
    }

    // ------------------------------------------------------------------
    // Teclado: E confirma o que está em foco (além de Enter/Espaço); setas sem nada em foco escolhem o primeiro.
    // ------------------------------------------------------------------

    public static void TeclasDoMenu(GameObject padrao)
    {
        EventSystem es = EventSystem.current;
        Keyboard k = Keyboard.current;
        if (es == null || k == null || ListaMenu.AlgumaAberta) return;
        GameObject atual = es.currentSelectedGameObject;
        if (atual == null || !atual.activeInHierarchy)
        {
            bool mexeu = k.upArrowKey.wasPressedThisFrame || k.downArrowKey.wasPressedThisFrame || k.leftArrowKey.wasPressedThisFrame ||
                         k.rightArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame || k.eKey.wasPressedThisFrame;
            if (mexeu && padrao != null) es.SetSelectedGameObject(padrao);
            return;
        }
        if (!k.eKey.wasPressedThisFrame) return;
        Button b = atual.GetComponent<Button>();
        if (b != null && b.IsInteractable()) { b.onClick.Invoke(); return; }
        Toggle t = atual.GetComponent<Toggle>();
        if (t != null && t.IsInteractable()) t.isOn = !t.isOn;
    }
}

// Mostra o foco de um item do menu: rótulo dourado e seta de jade quando ele está escolhido
// (pelo mouse ou pelo teclado); caixa de seleção troca entre as 4 peças (ligada/desligada, com/sem foco).
public class Foco : MonoBehaviour
{
    public Selectable alvo;
    public TextMeshProUGUI rotulo, extra;
    public Graphic seta;
    public Image caixa;
    public Color normal, emFoco;
    private int ultimo = -1;

    public static Foco Ligar(Selectable alvo, TextMeshProUGUI rotulo, Graphic seta, Color normal, Color emFoco)
    {
        Foco f = alvo.gameObject.AddComponent<Foco>();
        f.alvo = alvo; f.rotulo = rotulo; f.seta = seta; f.normal = normal; f.emFoco = emFoco;
        if (seta != null) seta.enabled = false;
        return f;
    }

    public bool EmFoco => EventSystem.current != null && EventSystem.current.currentSelectedGameObject == gameObject;

    private void LateUpdate()
    {
        bool f = EmFoco && alvo.IsInteractable();
        Toggle t = alvo as Toggle;
        int estado = (f ? 1 : 0) + (alvo.IsInteractable() ? 2 : 0) + (t != null && t.isOn ? 4 : 0);
        if (estado == ultimo) return;
        ultimo = estado;
        Color cor = !alvo.IsInteractable() ? ArteMenu.Apagado : f ? emFoco : normal;
        if (rotulo != null) rotulo.color = cor;
        if (extra != null) extra.color = cor;
        if (seta != null) seta.enabled = f;
        if (caixa != null && t != null) caixa.sprite = ArteMenu.S((t.isOn ? "CaixaLigada" : "CaixaDesligada") + (f ? "Foco" : ""));
    }
}

// Passar o mouse por cima põe o foco no item (o mesmo que andar até ele com o teclado).
public class FocoAoPassar : MonoBehaviour, IPointerEnterHandler
{
    public GameObject alvo;

    public void OnPointerEnter(PointerEventData dados)
    {
        GameObject g = alvo != null ? alvo : gameObject;
        Selectable s = g.GetComponent<Selectable>();
        if (s != null && s.IsInteractable() && EventSystem.current != null && !ListaMenu.AlgumaAberta)
            EventSystem.current.SetSelectedGameObject(g);
    }
}

// Lista de opções (resolução, qualidade, idioma): caixa fechada com o valor e a setinha; clicar abre
// as opções logo abaixo, em fileiras de madeira, com a escolhida em laca. Mostra até 7 de cada vez
// (roda do mouse e setas descem a lista). Esc ou clicar fora fecha sem mudar.
public class ListaMenu : MonoBehaviour
{
    private const int Visiveis = 7;
    private const float AlturaLinha = 14f, Largura = 150f;

    public static ListaMenu Aberta { get; private set; }
    public static bool AlgumaAberta => Aberta != null;

    public Button Botao { get; private set; }
    private Image caixa;
    private TextMeshProUGUI valorTexto;
    private RectTransform tela;
    private float x, y;
    private List<string> opcoes;
    private int valor, cursor, inicio;
    private Action<int> aoMudar;
    private GameObject painel;
    private readonly List<(Image fundo, Image brilho, Image sombra, TextMeshProUGUI texto, Button botao)> linhas = new List<(Image, Image, Image, TextMeshProUGUI, Button)>();
    private Foco foco;
    private int quadroAbriu = -1;

    public static ListaMenu Criar(Transform pai, RectTransform tela, float x, float y, List<string> opcoes, int valor, Action<int> aoMudar)
    {
        Image img = ArteMenu.Imagem("Lista", pai, "Lista", x, y);
        img.raycastTarget = true;
        var lista = img.gameObject.AddComponent<ListaMenu>();
        lista.caixa = img; lista.tela = tela; lista.x = x; lista.y = y;
        lista.Botao = img.gameObject.AddComponent<Button>();
        lista.Botao.transition = Selectable.Transition.None;
        lista.Botao.targetGraphic = img;
        lista.Botao.onClick.AddListener(lista.Abrir);
        img.gameObject.AddComponent<FocoAoPassar>();
        lista.valorTexto = ArteMenu.Texto("Valor", img.transform, "", 4f, 0f, 128f, 16f, 28f, ArteMenu.CremeTexto, TextAlignmentOptions.MidlineLeft);
        lista.Mudar(opcoes, valor);
        lista.aoMudar = aoMudar;
        return lista;
    }

    public void Mudar(List<string> novas, int novo)
    {
        opcoes = novas;
        valor = Mathf.Clamp(novo, 0, Mathf.Max(0, opcoes.Count - 1));
        valorTexto.text = opcoes.Count > 0 ? opcoes[valor] : "";
    }

    private void LateUpdate()
    {
        if (foco == null) foco = GetComponent<Foco>();
        bool emFoco = foco != null && foco.EmFoco;
        string peca = painel != null ? "ListaAberta" : emFoco ? "ListaFoco" : "Lista";
        if (caixa.sprite == null || caixa.sprite.name != peca) caixa.sprite = ArteMenu.S(peca);
        if (painel == null) return;

        // teclado com a lista aberta: setas andam (rolando a janela), Enter/E/Espaço escolhem
        // (no quadro em que abriu, a mesma tecla que abriu não pode já escolher)
        Keyboard k = Keyboard.current;
        if (k != null && Time.frameCount != quadroAbriu)
        {
            if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) MoverCursor(-1);
            if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) MoverCursor(1);
            if (k.eKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) { Escolher(cursor); return; }
        }
        if (Mouse.current != null)
        {
            float roda = Mouse.current.scroll.ReadValue().y;
            if (roda > 0.1f) Rolar(-1); else if (roda < -0.1f) Rolar(1);
        }
        Pintar();
    }

    private void Abrir()
    {
        if (painel != null || opcoes.Count == 0) return;
        if (Aberta != null) Aberta.Fechar();
        Aberta = this;
        quadroAbriu = Time.frameCount;
        int n = Mathf.Min(Visiveis, opcoes.Count);
        cursor = valor;
        inicio = Mathf.Clamp(valor - n / 2, 0, opcoes.Count - n);

        // fundo invisível do tamanho da tela: clicar fora fecha
        painel = new GameObject("Lista aberta", typeof(RectTransform), typeof(Image), typeof(Button)).gameObject;
        painel.transform.SetParent(tela, false);
        TemaUI.Esticar((RectTransform)painel.transform);
        painel.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        painel.GetComponent<Button>().transition = Selectable.Transition.None;
        painel.GetComponent<Button>().onClick.AddListener(Fechar);

        // moldura: contorno, fio dourado, contorno; as fileiras por dentro (como no gerador)
        float alto = n * AlturaLinha + 6f, topo = y + 16f;
        ArteMenu.Bloco("Sombra", painel.transform, ArteMenu.CONT, x + 2f, topo + alto, Largura - 2f, 2f);
        ArteMenu.Bloco("Moldura", painel.transform, ArteMenu.CONT, x, topo, Largura, alto).raycastTarget = true;
        ArteMenu.Bloco("Fio", painel.transform, ArteMenu.OURO_E, x + 1f, topo + 1f, Largura - 2f, alto - 2f);
        ArteMenu.Bloco("Dentro", painel.transform, ArteMenu.CONT, x + 2f, topo + 2f, Largura - 4f, alto - 4f);
        linhas.Clear();
        for (int i = 0; i < n; i++)
        {
            float ly = topo + 3f + i * AlturaLinha;
            Image fundo = ArteMenu.Bloco("Opcao " + i, painel.transform, ArteMenu.MAD[2], x + 3f, ly, Largura - 6f, AlturaLinha);
            fundo.raycastTarget = true;
            Image brilho = ArteMenu.Bloco("Brilho", fundo.transform, ArteMenu.LACA[3], 0f, 0f, Largura - 6f, 1f);
            Image sombra = ArteMenu.Bloco("Sombra", fundo.transform, ArteMenu.MAD[0], 0f, AlturaLinha - 1f, Largura - 6f, 1f);
            TextMeshProUGUI t = ArteMenu.Texto("Texto", fundo.transform, "", 5f, 0f, Largura - 14f, AlturaLinha, 26f, ArteMenu.CremeTexto, TextAlignmentOptions.MidlineLeft);
            Button b = fundo.gameObject.AddComponent<Button>();
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            int k = i;
            b.onClick.AddListener(() => Escolher(inicio + k));
            var passar = fundo.gameObject.AddComponent<PassarNaLinha>();
            passar.aoPassar = () => cursor = inicio + k;
            linhas.Add((fundo, brilho, sombra, t, b));
        }
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        Pintar();
    }

    private void MoverCursor(int d)
    {
        cursor = Mathf.Clamp(cursor + d, 0, opcoes.Count - 1);
        if (cursor < inicio) inicio = cursor;
        if (cursor >= inicio + linhas.Count) inicio = cursor - linhas.Count + 1;
    }

    private void Rolar(int d)
    {
        inicio = Mathf.Clamp(inicio + d, 0, opcoes.Count - linhas.Count);
        cursor = Mathf.Clamp(cursor, inicio, inicio + linhas.Count - 1);
    }

    private void Pintar()
    {
        for (int i = 0; i < linhas.Count; i++)
        {
            int idx = inicio + i;
            bool marcada = idx == cursor;
            var (fundo, brilho, sombra, texto, _) = linhas[i];
            fundo.color = marcada ? ArteMenu.LACA[2] : (Color)(idx % 2 == 1 ? ArteMenu.MAD[1] : ArteMenu.MAD[2]);
            brilho.enabled = marcada;
            sombra.color = marcada ? ArteMenu.LACA[0] : ArteMenu.MAD[0];
            texto.text = opcoes[idx];
            texto.color = marcada ? ArteMenu.OuroTexto : ArteMenu.CremeTexto;
        }
    }

    private void Escolher(int i)
    {
        bool mudou = i != valor;
        Mudar(opcoes, i);
        Fechar();
        if (mudou) aoMudar?.Invoke(valor);
    }

    public void Fechar()
    {
        if (painel != null) Destroy(painel);
        painel = null;
        linhas.Clear();
        if (Aberta == this) Aberta = null;
        if (EventSystem.current != null && gameObject.activeInHierarchy) EventSystem.current.SetSelectedGameObject(gameObject);
    }

    private void OnDisable() { if (painel != null) Fechar(); }
    private void OnDestroy() { if (Aberta == this) Aberta = null; }
}

// Mouse sobre uma fileira da lista aberta: ela vira a marcada.
public class PassarNaLinha : MonoBehaviour, IPointerEnterHandler
{
    public Action aoPassar;
    public void OnPointerEnter(PointerEventData dados) => aoPassar?.Invoke();
}
