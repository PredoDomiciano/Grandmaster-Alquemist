using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD nova do jogo, no estilo das janelas (laca, friso dourado, madeira):
//  - painel de vida/estamina (sem retrato), barras com moldura,
//    ícone e número;
//  - hotbar com base de laca, slots de madeira e números 1 a 9;
//  - mochila num painel de laca, com os mesmos slots;
//  - placa atrás do relógio.
//
// Não troca o prefab HudsGameplay: quando a cena carrega, reaproveita os
// mesmos objetos (sliders, slots, painéis) e só muda aparência e posição, então
// a lógica (PlayerHUD, UIInventory, UISlot) continua igual. Chamado pelo
// Cultivo.PrepararCena antes da barra de cultivo ser copiada.
public class HudNova : MonoBehaviour
{
    // Cada pixel da arte das barras vira 2 pixels de tela; slots e painéis, 3-4.
    private const float EscalaBarra = 2f;

    private const float LarguraBarra = 272f;
    private const float XBarras = 64f;   // início das barras no painel (o ícone fica à esquerda)
    private const float AlturaBarra = 28f;
    private const float PassoBarras = 38f;
    private const float TopoBarras = 40f;   // do topo do painel ao centro da 1ª barra

    private PlayerHealth vida;
    private TextMeshProUGUI textoVida;
    private TextMeshProUGUI textoEstamina;
    private TextMeshProUGUI textoQi;
    private Slider barraQi;
    private TextMeshProUGUI textoCultivo;
    private Transform painelVital;
    private Image iconeCultivo;
    private TextMeshProUGUI textoPedras;

    public static void Aplicar()
    {
        UIInventory inventario = FindAnyObjectByType<UIInventory>();
        Transform raiz = inventario != null ? inventario.transform.root : null;
        if (raiz == null || raiz.GetComponentInChildren<HudNova>(true) != null) return;

        Transform status = Achar(raiz, "PlayerStatusHud");
        var hud = (status != null ? status.gameObject : raiz.gameObject).AddComponent<HudNova>();
        hud.vida = FindAnyObjectByType<PlayerHealth>();

        hud.EstilizarVitais(raiz);
        EstilizarHotbar(raiz);
        EstilizarMochila(raiz);
        EstilizarRelogio(raiz);
        hud.CriarPlacaPedras(raiz);
    }

    private void Update()
    {
        if (vida != null)
        {
            if (textoVida != null) textoVida.text = $"{vida.CurrentHealth}/{vida.MaxHealth}";
            if (textoEstamina != null) textoEstamina.text = $"{vida.CurrentStamina}/{vida.MaxStamina}";
            if (barraQi != null)
            {
                // Qi de uso (espada voadora): só faz sentido depois de aprender a cultivar.
                barraQi.gameObject.SetActive(Cultivo.Cultivador);
                barraQi.value = vida.GetQiNormalized();
                if (textoQi != null) textoQi.text = $"{vida.CurrentQi}/{vida.MaxQi}";
            }
        }

        if (textoPedras != null) textoPedras.text = Dinheiro.Pedras.ToString();
        AtualizarToxina();

        if (painelVital == null) return;

        // A barra de cultivo é copiada da estamina depois (HudCultivo) e vem
        // com o ícone de raio: troca pela espiral de Qi.
        Transform cultivo = painelVital.Find("Barra de Cultivo");
        if (iconeCultivo == null && cultivo != null)
        {
            Transform icone = cultivo.Find("Icone");
            if (icone != null)
            {
                iconeCultivo = icone.GetComponent<Image>();
                iconeCultivo.sprite = ArteHud.Espiral;
            }
        }
        int barras = 2;
        bool qiVisivel = barraQi != null && barraQi.gameObject.activeSelf;
        if (qiVisivel) barras++;
        if (cultivo != null && cultivo.gameObject.activeSelf)
        {
            // Cultivo fica embaixo da barra de Qi, com a porcentagem até a próxima camada.
            var rtCultivo = (RectTransform)cultivo;
            rtCultivo.anchoredPosition = new Vector2(XBarras, -TopoBarras - PassoBarras * (qiVisivel ? 3 : 2));
            if (textoCultivo == null)
            {
                Transform valor = cultivo.Find("Valor");
                if (valor != null) textoCultivo = valor.GetComponent<TextMeshProUGUI>();
            }
            if (textoCultivo != null)
            {
                textoCultivo.gameObject.SetActive(true);
                textoCultivo.text = Cultivo.NoMaximo ? "Cultivo: auge" : $"Cultivo {Mathf.FloorToInt(Cultivo.Progresso * 100f)}%";
            }
            barras++;
        }
        AjustarAlturaPainel(barras);
    }

    // ------------------------------------------------------------------
    // Vida e estamina
    // ------------------------------------------------------------------

    private void EstilizarVitais(Transform raiz)
    {
        Transform status = Achar(raiz, "PlayerStatusHud");
        Slider barraVida = Achar(raiz, "SliderVida")?.GetComponent<Slider>();
        Slider barraEstamina = Achar(raiz, "SliderEstamina")?.GetComponent<Slider>();
        Transform retrato = Achar(raiz, "MolduraEnfeite");
        if (status == null || barraVida == null || barraEstamina == null) return;

        // Painel no canto de cima à esquerda, atrás de tudo do status.
        Image painel = TemaUI.CriarImagem("Painel Vital", status.parent, TemaUI.PlacaPequena, Color.white, new Vector2(XBarras + LarguraBarra + 24f, 164f), true);
        var rtPainel = (RectTransform)painel.transform;
        rtPainel.anchorMin = rtPainel.anchorMax = rtPainel.pivot = new Vector2(0f, 1f);
        rtPainel.anchoredPosition = new Vector2(16f, -16f);
        painel.transform.SetSiblingIndex(status.GetSiblingIndex());
        painel.raycastTarget = false;
        painelVital = painel.transform;

        // Sem retrato: o painel mostra só as barras.
        if (retrato != null) retrato.gameObject.SetActive(false);

        // Barras presas no topo do painel; a de cultivo (cópia da estamina)
        // cai um passo abaixo, e o painel cresce só quando ela aparece.
        textoVida = EstilizarBarra(barraVida, painel.transform, -TopoBarras, new Color32(214, 58, 48, 255), ArteHud.Coracao);
        // Barra de Qi: cópia da estamina antes de estilizar (o PlayerHUD não a conhece; o Update dela fica aqui).
        GameObject copiaQi = Instantiate(barraEstamina.gameObject, barraEstamina.transform.parent);
        copiaQi.name = "Barra de Qi";
        foreach (TextMeshProUGUI t in copiaQi.GetComponentsInChildren<TextMeshProUGUI>(true)) t.gameObject.SetActive(false);
        barraQi = copiaQi.GetComponent<Slider>();
        barraQi.interactable = false;
        barraQi.minValue = 0f;
        barraQi.maxValue = 1f;
        textoEstamina = EstilizarBarra(barraEstamina, painel.transform, -TopoBarras - PassoBarras, new Color32(110, 196, 92, 255), ArteHud.Raio);
        textoQi = EstilizarBarra(barraQi, painel.transform, -TopoBarras - PassoBarras * 2f, new Color32(80, 160, 240, 255), ArteHud.GotaQi);
        barraQi.gameObject.SetActive(Cultivo.Cultivador);
        AjustarAlturaPainel(2);
        CriarToxina(painel.transform);
    }

    // Gota verde com a % de toxina, à direita do painel; só aparece com toxina
    // acima de 0 e fica vermelha quando passa do limiar (PlayerHealth.Intoxicada).
    private Image iconeToxina;
    private TextMeshProUGUI textoToxina;

    private void CriarToxina(Transform painel)
    {
        iconeToxina = TemaUI.CriarImagem("Toxina", painel, ArteHud.GotaQi, new Color(0.45f, 0.9f, 0.35f), new Vector2(27f, 27f), false);
        var rt = (RectTransform)iconeToxina.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(1f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(10f, -TopoBarras);
        iconeToxina.raycastTarget = false;

        textoToxina = TemaUI.CriarTexto("Valor", iconeToxina.transform, 19, TemaUI.Creme, new Vector2(80f, 28f), new Vector2(54f, 0f));
        textoToxina.fontStyle = FontStyles.Bold;
        textoToxina.alignment = TextAlignmentOptions.Left;
        textoToxina.textWrappingMode = TextWrappingModes.NoWrap;
        iconeToxina.gameObject.SetActive(false);
    }

    private void AtualizarToxina()
    {
        if (iconeToxina == null || vida == null) return;
        bool mostrar = vida.Toxicity > 0.5f;
        if (iconeToxina.gameObject.activeSelf != mostrar) iconeToxina.gameObject.SetActive(mostrar);
        if (!mostrar) return;

        bool forte = vida.Intoxicada;
        float pisca = forte ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f) : 1f;
        iconeToxina.color = forte ? new Color(0.95f, 0.35f, 0.3f, pisca) : new Color(0.45f, 0.9f, 0.35f);
        textoToxina.text = $"{Mathf.FloorToInt(vida.Toxicity)}%";
        textoToxina.color = forte ? TemaUI.VermelhoAviso : TemaUI.Creme;
    }

    // Altura do painel para a quantidade de barras visíveis.
    private void AjustarAlturaPainel(int barras)
    {
        var rt = (RectTransform)painelVital;
        float altura = 2f * TopoBarras + (barras - 1) * PassoBarras;
        if (!Mathf.Approximately(rt.sizeDelta.y, altura)) rt.sizeDelta = new Vector2(rt.sizeDelta.x, altura);
    }

    private TextMeshProUGUI EstilizarBarra(Slider barra, Transform painel, float y, Color cor, Sprite icone)
    {
        barra.transform.SetParent(painel, false);
        var rt = (RectTransform)barra.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 0.5f);
        rt.sizeDelta = new Vector2(LarguraBarra, AlturaBarra);
        rt.anchoredPosition = new Vector2(XBarras, y);

        foreach (Transform filho in barra.transform)
        {
            var rtFilho = (RectTransform)filho;
            if (filho.name == "Background")
            {
                Esticar(rtFilho, 0f);
                Image fundo = filho.GetComponent<Image>();
                if (fundo != null)
                {
                    fundo.sprite = ArteHud.MolduraBarra;
                    fundo.type = Image.Type.Sliced;
                    fundo.pixelsPerUnitMultiplier = 1f / EscalaBarra;
                    fundo.color = Color.white;
                }
            }
            else if (filho.name == "Fill Area")
            {
                Esticar(rtFilho, 3f * EscalaBarra);
            }
        }
        if (barra.fillRect != null)
        {
            Image fill = barra.fillRect.GetComponent<Image>();
            if (fill != null)
            {
                fill.sprite = ArteHud.PreenchimentoBarra;
                fill.type = Image.Type.Simple;
                fill.color = cor;
            }
            barra.fillRect.offsetMin = new Vector2(barra.fillRect.offsetMin.x, 0f);
            barra.fillRect.offsetMax = new Vector2(barra.fillRect.offsetMax.x, 0f);
        }

        CriarIcone(icone, rt);

        TextMeshProUGUI texto = TemaUI.CriarTexto("Valor", barra.transform, 19, TemaUI.Creme, new Vector2(LarguraBarra, AlturaBarra), Vector2.zero);
        texto.fontStyle = FontStyles.Bold;
        texto.outlineWidth = 0.25f;
        texto.outlineColor = new Color32(24, 10, 8, 255);
        texto.textWrappingMode = TextWrappingModes.NoWrap;
        return texto;
    }

    // Ícone à esquerda da barra (fora dela).
    private static Image CriarIcone(Sprite sprite, RectTransform barra)
    {
        Image img = TemaUI.CriarImagem("Icone", barra, sprite, Color.white, new Vector2(27f, 27f), false);
        var rt = (RectTransform)img.transform;
        rt.anchorMin = rt.anchorMax = new Vector2(0f, 0.5f);
        rt.anchoredPosition = new Vector2(-20f, 0f);
        img.raycastTarget = false;
        return img;
    }

    // ------------------------------------------------------------------
    // Hotbar e mochila
    // ------------------------------------------------------------------

    private static void EstilizarHotbar(Transform raiz)
    {
        Transform fundo = Achar(raiz, "FundoHotBar");
        Transform grade = Achar(raiz, "GridHotbar");
        if (fundo == null || grade == null) return;

        const float celula = 72f, espaco = 8f;
        int quantos = grade.childCount;
        var layout = grade.GetComponent<GridLayoutGroup>();
        if (layout != null)
        {
            layout.cellSize = new Vector2(celula, celula);
            layout.spacing = new Vector2(espaco, espaco);
            layout.constraint = GridLayoutGroup.Constraint.FixedRowCount;
            layout.constraintCount = 1;
            layout.childAlignment = TextAnchor.MiddleCenter;
        }
        float largura = quantos * celula + (quantos - 1) * espaco;
        var rtGrade = (RectTransform)grade;
        rtGrade.sizeDelta = new Vector2(largura, celula);
        rtGrade.anchoredPosition = Vector2.zero;

        var rtFundo = (RectTransform)fundo;
        rtFundo.sizeDelta = new Vector2(largura + 48f, celula + 44f);
        rtFundo.anchoredPosition = new Vector2(0f, 14f + rtFundo.sizeDelta.y * 0.5f);
        UsarPainel(fundo.GetComponent<Image>(), TemaUI.PlacaPequena);

        for (int i = 0; i < quantos; i++)
        {
            Transform slot = grade.GetChild(i);
            EstilizarSlot(slot);

            // Número do atalho no canto de cima, sobre um fundo escuro; a
            // quantidade do item fica no canto oposto (EstilizarSlot).
            Image fundoNumero = TemaUI.CriarImagem("FundoNumero", slot, ArteCultivo.Branco, new Color32(24, 10, 8, 210), new Vector2(20f, 20f), false);
            fundoNumero.raycastTarget = false;
            var rtFundoNumero = (RectTransform)fundoNumero.transform;
            rtFundoNumero.anchorMin = rtFundoNumero.anchorMax = new Vector2(0f, 1f);
            rtFundoNumero.anchoredPosition = new Vector2(16f, -16f);

            TextMeshProUGUI numero = TemaUI.CriarTexto("Numero", slot, 16, TemaUI.Creme, new Vector2(20f, 20f), Vector2.zero);
            var rtNum = (RectTransform)numero.transform;
            rtNum.anchorMin = rtNum.anchorMax = new Vector2(0f, 1f);
            rtNum.anchoredPosition = new Vector2(16f, -16f);
            numero.text = (i + 1).ToString();
            numero.fontStyle = FontStyles.Bold;
        }
    }

    private static void EstilizarMochila(Transform raiz)
    {
        Transform fundo = Achar(raiz, "FundoMochila");
        Transform grade = Achar(raiz, "GridMochila");
        if (fundo == null || grade == null) return;

        const float celula = 92f, espaco = 14f;
        const int colunas = 6;
        int quantos = grade.childCount;
        int linhas = Mathf.CeilToInt(quantos / (float)colunas);
        var layout = grade.GetComponent<GridLayoutGroup>();
        if (layout != null)
        {
            layout.cellSize = new Vector2(celula, celula);
            layout.spacing = new Vector2(espaco, espaco);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = colunas;
            layout.childAlignment = TextAnchor.UpperCenter;
        }
        var rtGrade = (RectTransform)grade;
        rtGrade.sizeDelta = new Vector2(colunas * celula + (colunas - 1) * espaco, linhas * celula + (linhas - 1) * espaco);
        rtGrade.anchoredPosition = new Vector2(0f, -36f);

        var rtFundo = (RectTransform)fundo;
        rtFundo.sizeDelta = new Vector2(860f, 700f);
        UsarPainel(fundo.GetComponent<Image>(), TemaUI.Painel);

        foreach (Transform slot in grade)
        {
            EstilizarSlot(slot);
        }
    }

    private static void EstilizarSlot(Transform slot)
    {
        Image img = slot.GetComponent<Image>();
        if (img != null)
        {
            img.sprite = ArteHud.Slot;
            img.type = Image.Type.Simple;
            img.color = Color.white;
        }

        Transform borda = slot.Find("BordaSelecao");
        if (borda != null)
        {
            Image b = borda.GetComponent<Image>();
            if (b != null)
            {
                b.sprite = ArteHud.SlotSelecionado;
                b.type = Image.Type.Simple;
                b.color = Color.white;
                b.raycastTarget = false;
            }
            Esticar((RectTransform)borda, -4f);
        }

        Transform icone = slot.Find("Icon");
        if (icone != null)
        {
            var rt = (RectTransform)icone;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(52f, 52f);

            // O Icon do prefab tem um UISlot próprio (vazio): se a imagem
            // dele recebesse o clique, o arraste começaria nele e não no slot.
            Image imagemIcone = icone.GetComponent<Image>();
            if (imagemIcone != null) imagemIcone.raycastTarget = false;
        }

        // Quantidade no canto de baixo, à direita, longe do número do atalho.
        // Muda de pai aqui, sem manter a posição antiga, para o UISlot não
        // bagunçar o lugar ao acordar depois (a mochila começa fechada).
        UISlot dados = slot.GetComponent<UISlot>();
        if (dados != null && dados.amountText != null)
        {
            TextMeshProUGUI quantidade = dados.amountText;
            quantidade.transform.SetParent(slot, false);
            var rt = (RectTransform)quantidade.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-8f, 5f);
            rt.sizeDelta = new Vector2(62f, 30f);
            quantidade.enableAutoSizing = false;
            quantidade.fontSize = 20f;
            quantidade.alignment = TextAlignmentOptions.BottomRight;
            quantidade.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    // ------------------------------------------------------------------
    // Pedras Espirituais (dinheiro), numa placa embaixo do relógio
    // ------------------------------------------------------------------

    private void CriarPlacaPedras(Transform raiz)
    {
        Transform relogio = Achar(raiz, "TextoRelogio");
        if (relogio == null) return;

        Image placa = TemaUI.CriarImagem("Placa Pedras", relogio.parent, TemaUI.PlacaPequena, Color.white, new Vector2(196f, 52f), true);
        var rt = (RectTransform)placa.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-12f, -112f);
        placa.raycastTarget = false;

        Image gema = TemaUI.CriarImagem("Gema", placa.transform, ArteHud.Gema, Color.white, new Vector2(27f, 27f), false);
        ((RectTransform)gema.transform).anchoredPosition = new Vector2(-62f, 0f);
        gema.raycastTarget = false;

        textoPedras = TemaUI.CriarTexto("Valor", placa.transform, 26, TemaUI.Jade, new Vector2(120f, 40f), new Vector2(18f, 0f));
        textoPedras.fontStyle = FontStyles.Bold;
        textoPedras.alignment = TextAlignmentOptions.Left;
        textoPedras.text = Dinheiro.Pedras.ToString();
    }

    // ------------------------------------------------------------------
    // Relógio
    // ------------------------------------------------------------------

    private static void EstilizarRelogio(Transform raiz)
    {
        Transform relogio = Achar(raiz, "TextoRelogio");
        Transform data = Achar(raiz, "TextoData");
        if (relogio == null) return;

        Image placa = TemaUI.CriarImagem("Placa Relogio", relogio.parent, TemaUI.PlacaPequena, Color.white, new Vector2(196f, 96f), true);
        var rt = (RectTransform)placa.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-12f, -10f);
        placa.raycastTarget = false;
        placa.transform.SetSiblingIndex(relogio.GetSiblingIndex());

        foreach (Transform t in new[] { relogio, data })
        {
            if (t == null) continue;
            var texto = t.GetComponent<TextMeshProUGUI>();
            if (texto != null)
            {
                texto.color = t == relogio ? TemaUI.Ouro : TemaUI.Creme;
                texto.alignment = TextAlignmentOptions.Center;
            }
            var rtTexto = (RectTransform)t;
            rtTexto.anchorMin = rtTexto.anchorMax = rtTexto.pivot = new Vector2(1f, 1f);
            rtTexto.sizeDelta = new Vector2(196f, 40f);
        }
        ((RectTransform)relogio).anchoredPosition = new Vector2(-12f, -22f);
        if (data != null) ((RectTransform)data).anchoredPosition = new Vector2(-12f, -60f);
    }

    // ------------------------------------------------------------------

    private static void UsarPainel(Image img, Sprite sprite)
    {
        if (img == null) return;
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / TemaUI.EscalaPixel;
        img.preserveAspect = false;
        img.color = Color.white;
    }

    private static void Esticar(RectTransform rt, float margem)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(margem, margem);
        rt.offsetMax = new Vector2(-margem, -margem);
    }

    private static Transform Achar(Transform raiz, string nome)
    {
        if (raiz.name == nome) return raiz;
        foreach (Transform filho in raiz)
        {
            Transform achado = Achar(filho, nome);
            if (achado != null) return achado;
        }
        return null;
    }
}
