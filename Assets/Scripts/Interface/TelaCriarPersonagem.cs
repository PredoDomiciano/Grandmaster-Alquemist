using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Tela de criação de personagem, aberta pelo "NOVO JOGO" do menu (MenuSalvamento).
// No molde das telas de criação dos jogos de fazenda: à esquerda o boneco andando
// num canteiro, girado pelas setas; à direita nome, fazenda, coisa favorita e a
// escolha da aparência (as skins de Resources/Skins). "Começar" apaga o jogo antigo,
// grava as escolhas no save (EstadoMundo.DefinirPersonagem) e entra na fazenda.
// Tudo montado por código com o kit TemaUI; nada na cena do menu muda.
public class TelaCriarPersonagem : MonoBehaviour
{
    private const float EscalaBoneco = 7f;     // cada pixel da arte vira 7 pixels de tela
    private const float TempoQuadro = 0.15f;   // ritmo do andar na prévia
    private const int LimiteNome = 14, LimiteFazenda = 18, LimiteFavorito = 18;

    private static readonly string[] NomesMasc = { "Lin Feng", "Bai Chen", "Xiao Yun", "Han Li", "Mo Fan", "Lu Shen", "Qin Yu", "Jian Wu" };
    private static readonly string[] NomesFem = { "Bai Xue", "Lan Yue", "Su Mei", "Ling Er", "Yun Xi", "Hua Ying", "Qiu Shui", "Xia Lian" };
    private static readonly string[] Fazendas = { "Vale do Orvalho", "Colina da Névoa", "Terraço de Jade", "Pomar da Lua", "Campo das Garças", "Sítio do Pinheiro" };
    private static readonly string[] Favoritos = { "Chá de jasmim", "Pêssegos", "Chuva de verão", "Flor de lótus", "Bolinho de arroz", "Lua cheia" };
    private static readonly string[] NomesVistas = { "Frente", "Direita", "Costas", "Esquerda" };

    private static TelaCriarPersonagem aberta;

    private string cenaJogo;
    private SkinJogador[] skins;
    private int skinAtual, vista;
    private float relogio;
    private int quadro;

    private Image boneco;
    private TextMeshProUGUI rotuloVista, descricao, aviso;
    private TMP_InputField campoNome, campoFazenda, campoFavorito;
    private Image[] molduras;
    private bool comecou;

    public static void Abrir(string cenaJogo)
    {
        if (aberta != null) return;
        Canvas canvas = TemaUI.CriarCanvas("Tela Criar Personagem", 900);
        aberta = canvas.gameObject.AddComponent<TelaCriarPersonagem>();
        aberta.cenaJogo = cenaJogo;
        aberta.Montar(canvas.transform);
    }

    private void OnDestroy()
    {
        if (aberta == this) aberta = null;
    }

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    private void Montar(Transform raiz)
    {
        // Só as skins que existem (o menu do Editor cria os assets).
        var lista = new System.Collections.Generic.List<SkinJogador>();
        foreach (string id in SkinJogador.Todas)
        {
            SkinJogador s = SkinJogador.Carregar(id);
            if (s != null) lista.Add(s);
        }
        skins = lista.ToArray();

        // Fundo escuro que também bloqueia os cliques no menu de trás.
        Image veu = TemaUI.CriarImagem("Veu", raiz, null, new Color(0.04f, 0.02f, 0.03f, 0.82f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)veu.transform);

        RectTransform janela = TemaUI.CriarJanela(raiz, new Vector2(1400f, 820f));
        TemaUI.CriarTitulo(janela, 900f, 340f).text = "Novo Cultivador";

        MontarPrevia(janela);
        MontarCampos(janela);
        MontarAparencia(janela);

        aviso = TemaUI.CriarTexto("Aviso", janela, 30, TemaUI.VermelhoAviso, new Vector2(700f, 44f), new Vector2(260f, -268f));
        aviso.text = "";

        BotaoDialogo voltar = TemaUI.CriarBotao("Voltar", janela, new Vector2(260f, 84f), new Vector2(-470f, -340f));
        voltar.Rotulo = "Voltar";
        voltar.GetComponent<Button>().onClick.AddListener(Fechar);

        BotaoDialogo comecar = TemaUI.CriarBotao("Comecar", janela, new Vector2(300f, 84f), new Vector2(450f, -340f));
        comecar.Rotulo = "Começar";
        comecar.GetComponent<Button>().onClick.AddListener(Comecar);

        if (skins.Length == 0)
        {
            aviso.text = "Nenhuma aparência encontrada (Ferramentas/Itens/Montar Skins do Personagem).";
        }
        EscolherSkin(0);
        campoNome.Select();
    }

    private void MontarPrevia(RectTransform janela)
    {
        var centro = new Vector2(-430f, 30f);

        // Moldura do canteiro: placa escura com um céu de fim de tarde e grama embaixo.
        Image placa = TemaUI.CriarImagem("Previa", janela, TemaUI.PlacaPequena, Color.white, new Vector2(420f, 520f), true);
        ((RectTransform)placa.transform).anchoredPosition = centro;
        Image ceu = TemaUI.CriarImagem("Ceu", placa.transform, Ceu(), Color.white, new Vector2(372f, 472f), false);
        ceu.raycastTarget = false;

        Image chao = TemaUI.CriarImagem("Canteiro", placa.transform, Canteiro(), Color.white, new Vector2(46f, 16f) * EscalaBoneco, false);
        ((RectTransform)chao.transform).anchoredPosition = new Vector2(0f, -15.5f * EscalaBoneco);
        chao.raycastTarget = false;

        boneco = TemaUI.CriarImagem("Boneco", placa.transform, null, Color.white, new Vector2(20f, 36f) * EscalaBoneco, false);
        boneco.raycastTarget = false;
        boneco.preserveAspect = true;

        Button esquerda = TemaUI.CriarSeta(janela, true, centro + new Vector2(-150f, -310f));
        esquerda.onClick.AddListener(() => Girar(-1));
        Button direita = TemaUI.CriarSeta(janela, false, centro + new Vector2(150f, -310f));
        direita.onClick.AddListener(() => Girar(1));
        rotuloVista = TemaUI.CriarTexto("Vista", janela, 32, TemaUI.Creme, new Vector2(220f, 50f), centro + new Vector2(0f, -310f));
    }

    private void MontarCampos(RectTransform janela)
    {
        campoNome = Linha(janela, "Nome", 240f, "Seu nome", LimiteNome, () => Sortear(campoNome, NomeDaSkin()));
        campoFazenda = Linha(janela, "Fazenda", 145f, "Nome da fazenda", LimiteFazenda, () => Sortear(campoFazenda, Fazendas));
        campoFavorito = Linha(janela, "Coisa favorita", 50f, "O que mais ama", LimiteFavorito, () => Sortear(campoFavorito, Favoritos));
        campoNome.onValueChanged.AddListener(_ => { if (aviso != null) aviso.text = ""; });
    }

    // Rótulo à esquerda, campo de texto e o dado que sorteia uma sugestão.
    private TMP_InputField Linha(RectTransform janela, string rotulo, float y, string dica, int limite, System.Action sortear)
    {
        TextMeshProUGUI t = TemaUI.CriarTexto("Rotulo " + rotulo, janela, 34, TemaUI.Ouro, new Vector2(250f, 60f), new Vector2(-30f, y));
        t.alignment = TextAlignmentOptions.MidlineRight;
        TemaUI.CaberNumaLinha(t, 22f);

        TMP_InputField campo = CriarCampo(janela, new Vector2(420f, 72f), new Vector2(330f, y), dica, limite);

        Button dado = TemaUI.CriarImagem("Dado " + rotulo, janela, TemaUI.Botao, Color.white, new Vector2(72f, 72f), true).gameObject.AddComponent<Button>();
        ((RectTransform)dado.transform).anchoredPosition = new Vector2(590f, y);
        Image icone = TemaUI.CriarImagem("Icone", dado.transform, Dado(), Color.white, new Vector2(11f, 11f) * TemaUI.EscalaPixel, false);
        icone.raycastTarget = false;
        dado.onClick.AddListener(() => sortear());
        return campo;
    }

    private static TMP_InputField CriarCampo(Transform pai, Vector2 tamanho, Vector2 posicao, string dica, int limite)
    {
        Image fundo = TemaUI.CriarImagem("Campo", pai, TemaUI.PlacaPequena, Color.white, tamanho, true);
        ((RectTransform)fundo.transform).anchoredPosition = posicao;
        fundo.gameObject.SetActive(false);   // o TMP_InputField só pode acordar já configurado

        var area = new GameObject("Area", typeof(RectTransform), typeof(RectMask2D));
        area.transform.SetParent(fundo.transform, false);
        var rtArea = (RectTransform)area.transform;
        TemaUI.Esticar(rtArea);
        rtArea.offsetMin = new Vector2(22f, 8f);
        rtArea.offsetMax = new Vector2(-22f, -8f);

        TextMeshProUGUI textoDica = TemaUI.CriarTexto("Dica", area.transform, 32, new Color(0.75f, 0.67f, 0.55f, 0.55f), Vector2.zero, Vector2.zero);
        TextMeshProUGUI texto = TemaUI.CriarTexto("Texto", area.transform, 32, TemaUI.Creme, Vector2.zero, Vector2.zero);
        foreach (TextMeshProUGUI t in new[] { textoDica, texto })
        {
            TemaUI.Esticar((RectTransform)t.transform);
            t.alignment = TextAlignmentOptions.MidlineLeft;
            t.textWrappingMode = TextWrappingModes.NoWrap;
        }
        textoDica.text = dica;
        textoDica.fontStyle = FontStyles.Italic;

        var campo = fundo.gameObject.AddComponent<TMP_InputField>();
        campo.textViewport = rtArea;
        campo.textComponent = texto;
        campo.placeholder = textoDica;
        campo.fontAsset = TemaUI.Fonte;
        campo.pointSize = 32;
        campo.characterLimit = limite;
        campo.lineType = TMP_InputField.LineType.SingleLine;
        campo.customCaretColor = true;
        campo.caretColor = TemaUI.OuroClaro;
        campo.caretWidth = 3;
        campo.selectionColor = new Color(0.93f, 0.77f, 0.4f, 0.45f);
        fundo.gameObject.SetActive(true);
        return campo;
    }

    // Um retrato por aparência; o escolhido fica com a moldura acesa.
    private void MontarAparencia(RectTransform janela)
    {
        TextMeshProUGUI t = TemaUI.CriarTexto("Rotulo Aparencia", janela, 34, TemaUI.Ouro, new Vector2(250f, 60f), new Vector2(-30f, -60f));
        t.alignment = TextAlignmentOptions.MidlineRight;

        molduras = new Image[skins.Length];
        for (int i = 0; i < skins.Length; i++)
        {
            int indice = i;
            var pos = new Vector2(175f + i * 165f, -75f);   // cabem 3 retratos (masculino, feminina e a clássica)
            Image moldura = TemaUI.CriarImagem("Retrato " + skins[i].id, janela, TemaUI.PlacaPequena, Color.white, new Vector2(150f, 170f), true);
            ((RectTransform)moldura.transform).anchoredPosition = pos;
            moldura.gameObject.AddComponent<Button>().onClick.AddListener(() => EscolherSkin(indice));
            molduras[i] = moldura;

            Sprite retrato = skins[i].retrato;
            if (retrato != null)
            {
                Image img = TemaUI.CriarImagem("Boneco", moldura.transform, retrato, Color.white, retrato.rect.size * 3f, false);
                ((RectTransform)img.transform).anchoredPosition = new Vector2(0f, 18f);
                img.raycastTarget = false;
            }
            TextMeshProUGUI nome = TemaUI.CriarTexto("Nome", moldura.transform, 24, TemaUI.Creme, new Vector2(130f, 30f), new Vector2(0f, -62f));   // dentro da moldura, embaixo do boneco
            nome.text = skins[i].nome;
            TemaUI.CaberNumaLinha(nome, 16f);
        }
        t.text = "Aparência";

        descricao = TemaUI.CriarTexto("Descricao", janela, 27, TemaUI.CremeApagado, new Vector2(760f, 80f), new Vector2(260f, -215f));
        descricao.fontStyle = FontStyles.Italic;
    }

    // ------------------------------------------------------------------
    // Interação
    // ------------------------------------------------------------------

    private void Update()
    {
        if (comecou) return;
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Fechar();
            return;
        }

        relogio += Time.unscaledDeltaTime;
        if (relogio >= TempoQuadro)
        {
            relogio -= TempoQuadro;
            quadro++;
            MostrarQuadro();
        }
    }

    private void EscolherSkin(int i)
    {
        if (skins.Length == 0) return;
        skinAtual = Mathf.Clamp(i, 0, skins.Length - 1);
        for (int k = 0; k < molduras.Length; k++)
        {
            molduras[k].color = k == skinAtual ? Color.white : new Color(0.55f, 0.5f, 0.48f, 1f);
            molduras[k].transform.localScale = k == skinAtual ? new Vector3(1.06f, 1.06f, 1f) : Vector3.one;
        }
        descricao.text = skins[skinAtual].descricao;
        MostrarQuadro();
    }

    private void Girar(int passo)
    {
        vista = (vista + passo + 4) % 4;
        MostrarQuadro();
    }

    private void MostrarQuadro()
    {
        rotuloVista.text = NomesVistas[vista];
        if (skins.Length == 0) return;
        Sprite[] quadros = skins[skinAtual].Previa(vista);
        if (quadros == null || quadros.Length == 0) return;
        Sprite s = quadros[quadro % quadros.Length];
        boneco.sprite = s;
        // Cada folha tem um tamanho de célula, mas todas com o corpo no meio: o mesmo
        // tamanho de pixel deixa os dois do mesmo tamanho na tela.
        ((RectTransform)boneco.transform).sizeDelta = s.rect.size * EscalaBoneco;
        ((RectTransform)boneco.transform).anchoredPosition = Vector2.zero;
    }

    private string[] NomeDaSkin() => skins.Length > 0 && skins[skinAtual].id == SkinJogador.Masculino ? NomesMasc : NomesFem;

    private static void Sortear(TMP_InputField campo, string[] opcoes)
    {
        string atual = campo.text, novo = atual;
        for (int i = 0; i < 6 && novo == atual; i++) novo = opcoes[Random.Range(0, opcoes.Length)];
        campo.text = novo;
    }

    private void Fechar()
    {
        Destroy(gameObject);
    }

    private void Comecar()
    {
        if (comecou) return;
        string nome = campoNome.text.Trim();
        if (nome.Length == 0)
        {
            aviso.text = "Escreva o nome do seu cultivador.";
            campoNome.Select();
            return;
        }
        string fazenda = campoFazenda.text.Trim();
        if (fazenda.Length == 0) fazenda = Fazendas[0];

        comecou = true;
        Time.timeScale = 1f;
        EstadoMundo.NovoJogo();
        EstadoMundo.DefinirPersonagem(nome, fazenda, campoFavorito.text.Trim(), skins.Length > 0 ? skins[skinAtual].id : "");
        TransicaoTela.TrocarCena(cenaJogo);
        Destroy(gameObject, 0.5f);
    }

    // ------------------------------------------------------------------
    // Desenhos pequenos (pixel art por código, como o resto do TemaUI)
    // ------------------------------------------------------------------

    private static Sprite ceu, canteiro, dado;

    // Céu de fim de tarde em faixas, com montanhas azuladas ao fundo.
    private static Sprite Ceu()
    {
        if (ceu != null) return ceu;
        const int l = 93, a = 118;
        var px = new Color32[l * a];
        Color32[] faixas = { new Color32(64, 44, 74, 255), new Color32(96, 58, 84, 255), new Color32(146, 78, 86, 255), new Color32(204, 120, 96, 255), new Color32(236, 176, 120, 255) };
        for (int y = 0; y < a; y++)
        {
            int f = Mathf.Clamp((y - 40) / 14, 0, faixas.Length - 1);
            f = faixas.Length - 1 - f;
            for (int x = 0; x < l; x++) px[y * l + x] = faixas[f];
        }
        // duas cadeias de montanhas (a de trás mais clara)
        for (int x = 0; x < l; x++)
        {
            int atras = 52 + (int)(10f * Mathf.Abs(Mathf.Sin(x * 0.07f + 1.2f)) + 4f * Mathf.Sin(x * 0.23f));
            int frente = 40 + (int)(9f * Mathf.Abs(Mathf.Sin(x * 0.05f + 0.3f)) + 3f * Mathf.Sin(x * 0.31f + 2f));
            for (int y = 0; y < a; y++)
            {
                if (y < frente) px[y * l + x] = new Color32(52, 46, 70, 255);
                else if (y < atras) px[y * l + x] = new Color32(86, 72, 98, 255);
            }
        }
        // grama embaixo
        for (int y = 0; y < 30; y++)
            for (int x = 0; x < l; x++)
                px[y * l + x] = ((x * 7 + y * 13) % 11 == 0) ? new Color32(86, 120, 72, 255) : new Color32(70, 104, 62, 255);
        return ceu = Fazer(px, l, a);
    }

    // Canteiro redondo de terra com borda de pedrinhas, onde o boneco pisa.
    private static Sprite Canteiro()
    {
        if (canteiro != null) return canteiro;
        const int l = 46, a = 16;
        var px = new Color32[l * a];
        float cx = (l - 1) / 2f, cy = (a - 1) / 2f;
        for (int y = 0; y < a; y++)
            for (int x = 0; x < l; x++)
            {
                float d = Mathf.Pow((x - cx) / (l / 2f), 2f) + Mathf.Pow((y - cy) / (a / 2f), 2f);
                if (d > 1f) continue;
                Color32 c = d > 0.78f ? new Color32(150, 140, 128, 255)
                          : d > 0.62f ? new Color32(96, 66, 46, 255)
                          : y > cy ? new Color32(132, 92, 60, 255) : new Color32(114, 78, 52, 255);
                if (d > 0.78f && (x + y) % 4 == 0) c = new Color32(110, 102, 96, 255);
                px[y * l + x] = c;
            }
        return canteiro = Fazer(px, l, a);
    }

    // Dado de 11x11 (face com 5 pintas) para o botão de sortear.
    private static Sprite Dado()
    {
        if (dado != null) return dado;
        const int n = 11;
        var px = new Color32[n * n];
        var borda = new Color32(40, 14, 10, 255);
        var face = new Color32(240, 228, 200, 255);
        var pinta = new Color32(166, 40, 34, 255);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                bool canto = (x == 0 || x == n - 1) && (y == 0 || y == n - 1);
                if (canto) continue;
                px[y * n + x] = (x == 0 || y == 0 || x == n - 1 || y == n - 1) ? borda : face;
            }
        foreach (var (x, y) in new[] { (3, 3), (7, 3), (5, 5), (3, 7), (7, 7) }) px[y * n + x] = pinta;
        return dado = Fazer(px, n, n);
    }

    private static Sprite Fazer(Color32[] px, int l, int a)
    {
        var tex = new Texture2D(l, a, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, l, a), new Vector2(0.5f, 0.5f), 16f);
    }
}
