using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Liga a tela de Opções (menu principal e menu de pausa) às ConfiguracoesJogo, sem mexer nos prefabs:
// acha cada controle pelo nome dentro do painel de opções e, ao abrir o jogo,
//  - Áudio: põe o valor guardado nas 3 barras, desenha um pino e a porcentagem ao lado;
//  - Vídeo: preenche Resolução e Qualidade com as opções reais e liga a Tela Cheia;
//  - Controles: troca o texto antigo pela lista atual de teclas, em duas colunas;
//  - Linguagem: Português (BR) ou English (ver Idioma e Tradutor).
// É criado pelo MenuController (OpcoesMenu.Ligar).
public class OpcoesMenu : MonoBehaviour
{
    private Transform painel;
    private readonly List<(Slider barra, TextMeshProUGUI rotulo)> porcentagens = new List<(Slider, TextMeshProUGUI)>();
    private static Sprite spritePino;

    public static void Ligar(GameObject dono, GameObject painelOpcoes)
    {
        if (painelOpcoes == null || dono.GetComponent<OpcoesMenu>() != null) return;
        dono.AddComponent<OpcoesMenu>().painel = painelOpcoes.transform;
    }

    private void Start()
    {
        if (painel == null) return;
        Transform audio = Achar(painel, "AbaAudio"), video = Achar(painel, "AbaVideo");
        Transform controles = Achar(painel, "AbaControles"), idioma = Achar(painel, "AbaLinguagems");
        if (audio != null)
        {
            PrepararBarra(Achar(audio, "Geral"), ConfiguracoesJogo.VolumeGeral, v => ConfiguracoesJogo.VolumeGeral = v);
            PrepararBarra(Achar(audio, "Musica"), ConfiguracoesJogo.VolumeMusica, v => ConfiguracoesJogo.VolumeMusica = v);
            PrepararBarra(Achar(audio, "Ambiente"), ConfiguracoesJogo.VolumeAmbiente, v => ConfiguracoesJogo.VolumeAmbiente = v);
        }
        if (video != null) PrepararVideo(video);
        if (controles != null) EscreverControles(controles);
        if (idioma != null) PrepararIdioma(idioma);
        CorrigirRotulos();
    }

    // ---------- áudio ----------
    private void PrepararBarra(Transform t, float valor, System.Action<float> guardar)
    {
        Slider barra = t != null ? t.GetComponent<Slider>() : null;
        if (barra == null) return;
        barra.minValue = 0f; barra.maxValue = 1f; barra.wholeNumbers = false;
        barra.SetValueWithoutNotify(valor);
        CriarPino(barra);
        TextMeshProUGUI rotulo = CriarPorcentagem(barra);
        porcentagens.Add((barra, rotulo));
        barra.onValueChanged.AddListener(v => { guardar(v); AtualizarPorcentagem(barra, rotulo); });
        AtualizarPorcentagem(barra, rotulo);
    }

    // O prefab não tem pino na barra: cria uma área do tamanho da barra e um círculo na cor do preenchimento.
    private static void CriarPino(Slider barra)
    {
        if (barra.handleRect != null) return;
        RectTransform rb = (RectTransform)barra.transform;
        var area = new GameObject("AreaPino", typeof(RectTransform)).GetComponent<RectTransform>();
        area.SetParent(rb, false);
        area.anchorMin = Vector2.zero; area.anchorMax = Vector2.one;
        area.offsetMin = Vector2.zero; area.offsetMax = Vector2.zero;
        var pino = new GameObject("Pino", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
        pino.SetParent(area, false);
        // a barra desenhada é mais fina que o retângulo do Slider: o pino tem tamanho fixo, do jeito da arte
        const float lado = 36f;
        pino.anchorMin = new Vector2(0f, 0.5f); pino.anchorMax = new Vector2(0f, 0.5f);
        pino.sizeDelta = new Vector2(lado, lado);
        Image img = pino.GetComponent<Image>();
        img.sprite = SpritePino();
        img.preserveAspect = true;
        img.color = new Color(0.47f, 0.22f, 0.21f);   // o mesmo vermelho do preenchimento das barras
        img.raycastTarget = true;
        barra.handleRect = pino;
        barra.targetGraphic = img;
        barra.direction = Slider.Direction.LeftToRight;
    }

    // Círculo com borda clara, desenhado em memória (pixel art, filtro Point).
    private static Sprite SpritePino()
    {
        if (spritePino != null) return spritePino;
        const int n = 16;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        var px = new Color32[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                // miolo branco (a cor vem do Image), borda creme mais escura embaixo, para dar volume
                if (d <= n / 2f - 2.2f) px[y * n + x] = y > n / 2 + 1 && d < 3.2f ? new Color32(255, 255, 255, 255) : new Color32(235, 235, 235, 255);
                else if (d <= n / 2f - 0.6f) px[y * n + x] = new Color32(90, 90, 90, 255);
                else px[y * n + x] = new Color32(0, 0, 0, 0);
            }
        tex.SetPixels32(px); tex.Apply();
        spritePino = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 16f);
        return spritePino;
    }

    private static TextMeshProUGUI CriarPorcentagem(Slider barra)
    {
        TextMeshProUGUI modelo = barra.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault();
        var go = new GameObject("Porcentagem", typeof(RectTransform), typeof(TextMeshProUGUI));
        RectTransform r = go.GetComponent<RectTransform>();
        r.SetParent(barra.transform, false);
        r.anchorMin = new Vector2(1f, 0.5f); r.anchorMax = new Vector2(1f, 0.5f);
        r.pivot = new Vector2(0f, 0.5f);
        r.anchoredPosition = new Vector2(14f, 0f);
        r.sizeDelta = new Vector2(70f, 30f);
        var t = go.GetComponent<TextMeshProUGUI>();
        if (modelo != null) { t.font = modelo.font; t.fontSize = modelo.fontSize; t.color = modelo.color; }
        t.alignment = TextAlignmentOptions.MidlineLeft;
        t.raycastTarget = false;
        return t;
    }

    private static void AtualizarPorcentagem(Slider barra, TextMeshProUGUI rotulo)
    {
        if (rotulo != null) rotulo.text = Mathf.RoundToInt(barra.value * 100f) + "%";
    }

    // ---------- vídeo ----------
    private static void PrepararVideo(Transform aba)
    {
        Toggle cheia = Achar(aba, "ToggleTelaCheia")?.GetComponent<Toggle>();
        AjustarRotulos(aba);
        if (cheia != null)
        {
            cheia.SetIsOnWithoutNotify(ConfiguracoesJogo.TelaCheia);
            cheia.onValueChanged.AddListener(v => ConfiguracoesJogo.TelaCheia = v);
        }

        TMP_Dropdown resolucao = Achar(aba, "DropdownResolucao")?.GetComponent<TMP_Dropdown>();
        if (resolucao != null)
        {
            List<Vector2Int> lista = ConfiguracoesJogo.Resolucoes();
            resolucao.ClearOptions();
            resolucao.AddOptions(lista.Select(r => r.x + " x " + r.y).ToList());
            resolucao.SetValueWithoutNotify(Mathf.Max(0, lista.IndexOf(ConfiguracoesJogo.ResolucaoAtual())));
            resolucao.RefreshShownValue();
            resolucao.onValueChanged.AddListener(i => ConfiguracoesJogo.DefinirResolucao(lista[i]));
        }

        TMP_Dropdown qualidade = Achar(aba, "DropdownGrafico")?.GetComponent<TMP_Dropdown>();
        if (qualidade != null)
        {
            qualidade.ClearOptions();
            qualidade.AddOptions(QualitySettings.names.Select(ConfiguracoesJogo.NomeQualidade).ToList());
            qualidade.SetValueWithoutNotify(ConfiguracoesJogo.Qualidade);
            qualidade.RefreshShownValue();
            qualidade.onValueChanged.AddListener(i => ConfiguracoesJogo.Qualidade = i);
        }
    }

    // ---------- idioma ----------
    private static void PrepararIdioma(Transform aba)
    {
        TMP_Dropdown idioma = Achar(aba, "DropdownLinguagem")?.GetComponent<TMP_Dropdown>();
        if (idioma == null) return;
        AjustarRotulos(aba);
        // os nomes dos idiomas ficam sempre na própria língua (não estão no dicionário)
        idioma.ClearOptions();
        idioma.AddOptions(new List<string> { "Português (BR)", "English" });
        idioma.SetValueWithoutNotify(Idioma.EmIngles ? 1 : 0);
        idioma.RefreshShownValue();
        idioma.onValueChanged.AddListener(i => Idioma.Atual = i == 1 ? Idioma.Ingles : Idioma.Portugues);
    }

    // Rótulos ao lado das listas ("Idioma", "Resolução", "Tela Cheia"): em inglês podem ficar mais
    // compridos que o espaço do prefab; diminuem a letra para caber em vez de passar por cima da lista.
    private static void AjustarRotulos(Transform aba)
    {
        foreach (TextMeshProUGUI t in aba.GetComponentsInChildren<TextMeshProUGUI>(true))
        {
            if (t.name != "DropdownResolucaoText" && t.name != "DropdownLinguagemText" && !(t.name == "Label" && t.GetComponentInParent<Toggle>(true) != null)) continue;
            float tamanho = t.fontSize;
            t.enableWordWrapping = false;
            t.enableAutoSizing = true;
            t.fontSizeMax = tamanho;
            t.fontSizeMin = Mathf.Round(tamanho * 0.6f);
        }
    }

    // ---------- controles ----------
    private const string ColunaEsquerda =
        "<b>MOVIMENTO</b>\n" +
        "W A S D<pos=260>Andar\n" +
        "Shift<pos=260>Correr (segurando)\n" +
        "\n<b>AÇÕES</b>\n" +
        "Clique esquerdo<pos=260>Usar o item na mão\n" +
        "1 a 9<pos=260>Escolher item da barra\n" +
        "E<pos=260>Conversar e interagir\n" +
        "I<pos=260>Mochila";

    // Só o essencial: os minijogos explicam os próprios controles na primeira vez que aparecem.
    private const string ColunaDireita =
        "<b>CULTIVO E COMBATE</b>\n" +
        "M<pos=260>Meditar\n" +
        "Z X C V B<pos=260>Técnicas da escola\n" +
        "\n<b>MENUS</b>\n" +
        "Esc<pos=260>Pausar / fechar janela";

    // O texto antigo listava atalhos de ferramenta que não existem mais (Q, Z, X, C).
    // Troca por duas colunas, cada uma ocupando metade da aba.
    private static void EscreverControles(Transform aba)
    {
        TextMeshProUGUI antigo = aba.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault(t => t.name == "Controles");
        if (antigo == null || aba.Find("ControlesDireita") != null) return;
        RectTransform r = antigo.rectTransform;
        TextMeshProUGUI direita = Instantiate(antigo, antigo.transform.parent);
        direita.name = "ControlesDireita";
        // A aba é estreita no prefab: as colunas partem do canto de cima à esquerda do texto antigo
        // e têm largura fixa (em unidades do Canvas de 1920).
        Vector2 canto = CantoSuperiorEsquerdo(r);
        Colocar(r, canto);
        Colocar(direita.rectTransform, canto + new Vector2(LarguraColuna + 20f, 0f));
        foreach (var (t, texto) in new[] { (antigo, ColunaEsquerda), (direita, ColunaDireita) })
        {
            t.text = texto;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.enableWordWrapping = false;
            t.overflowMode = TextOverflowModes.Overflow;
            // um pouco menor que o texto antigo, para as duas colunas caberem ao lado do menu
            t.enableAutoSizing = false;
            t.fontSize = Mathf.Round(t.fontSize * 0.85f);
            t.lineSpacing = 22f;   // um respiro entre as linhas (antes ficavam coladas)
            // as colunas cobrem o botão Voltar: sem isto, o texto "engolia" o clique e o Voltar não funcionava
            t.raycastTarget = false;
            // algum ajuste de tamanho automático do prefab desfaria a largura das colunas
            foreach (var ajuste in t.GetComponents<ContentSizeFitter>()) Destroy(ajuste);
        }
        // a imagem do mouse que acompanhava o texto antigo não serve mais
        foreach (Image img in aba.GetComponentsInChildren<Image>(true))
            if (img.name == "Image" && img.transform.parent == antigo.transform.parent) img.gameObject.SetActive(false);
    }

    private const float LarguraColuna = 610f, AlturaColuna = 520f;

    // Canto de cima à esquerda do texto, nas coordenadas do pai (medidas a partir do centro do pai).
    private static Vector2 CantoSuperiorEsquerdo(RectTransform r)
    {
        RectTransform pai = (RectTransform)r.parent;
        var cantos = new Vector3[4];
        r.GetWorldCorners(cantos);   // 0 = baixo-esq, 1 = cima-esq
        Vector2 local = pai.InverseTransformPoint(cantos[1]);
        return local - pai.rect.center;
    }

    // Uma coluna de tamanho fixo com o canto de cima à esquerda no ponto dado.
    private static void Colocar(RectTransform r, Vector2 canto)
    {
        r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
        r.pivot = new Vector2(0f, 1f);
        r.sizeDelta = new Vector2(LarguraColuna, AlturaColuna);
        r.anchoredPosition = canto;
    }

    // O botão de voltar ao menu (só na pausa) mostra o nome do objeto, "TelaInicial", sem espaço.
    private void CorrigirRotulos()
    {
        Transform raiz = painel.root;
        foreach (TextMeshProUGUI t in raiz.GetComponentsInChildren<TextMeshProUGUI>(true))
            if (t.text == "TelaInicial") t.text = "Tela Inicial";
    }

    // ---------- ajuda ----------
    private static Transform Achar(Transform raiz, string nome)
    {
        if (raiz == null) return null;
        return raiz.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == nome);
    }
}
