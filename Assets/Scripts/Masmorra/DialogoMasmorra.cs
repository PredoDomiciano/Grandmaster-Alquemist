using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

// Janela de confirmação da masmorra ("Sair ou ficar?", "Descer mais?").
// É montada por código na primeira vez que for usada, pausa o jogo enquanto
// está aberta e destaca o botão que está sob o mouse (ou selecionado pelo
// teclado): só um botão aparece destacado por vez.
public class DialogoMasmorra : MonoBehaviour
{
    private static DialogoMasmorra instancia;

    private GameObject painel;
    private TextMeshProUGUI titulo;
    private TextMeshProUGUI texto;
    private BotaoDialogo botaoSim;
    private BotaoDialogo botaoNao;
    private Action aoSim;
    private Action aoNao;
    private float escalaDeTempoAnterior = 1f;

    public static bool Aberto => instancia != null && instancia.painel.activeSelf;

    // textoNao = null mostra só um botão (aviso simples).
    public static void Mostrar(string titulo, string texto, string textoSim, string textoNao, Action aoSim, Action aoNao = null)
    {
        if (instancia == null)
        {
            instancia = Criar();
        }

        instancia.Abrir(titulo, texto, textoSim, textoNao, aoSim, aoNao);
    }

    private void Abrir(string tituloTexto, string corpo, string textoSim, string textoNao, Action sim, Action nao)
    {
        if (painel.activeSelf)
        {
            return;
        }

        titulo.text = tituloTexto;
        texto.text = corpo;
        botaoSim.Rotulo = textoSim;
        botaoNao.gameObject.SetActive(textoNao != null);
        if (textoNao != null)
        {
            botaoNao.Rotulo = textoNao;
        }

        // Com um botão só, ele fica centralizado.
        ((RectTransform)botaoSim.transform).anchoredPosition = textoNao != null ? new Vector2(-170f, -95f) : new Vector2(0f, -95f);

        aoSim = sim;
        aoNao = nao;

        escalaDeTempoAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        painel.SetActive(true);

        // Começa na opção segura ("Ficar"/"Não"); o mouse troca a seleção.
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(textoNao != null ? botaoNao.gameObject : botaoSim.gameObject);
    }

    private void Escolher(bool sim)
    {
        painel.SetActive(false);
        Time.timeScale = escalaDeTempoAnterior;
        EventSystem.current?.SetSelectedGameObject(null);

        Action acao = sim ? aoSim : aoNao;
        aoSim = null;
        aoNao = null;
        acao?.Invoke();
    }

    private void OnDestroy()
    {
        if (instancia == this)
        {
            if (painel != null && painel.activeSelf)
            {
                Time.timeScale = escalaDeTempoAnterior;
            }
            instancia = null;
        }
    }

    // ------------------------------------------------------------------
    // Montagem da interface
    // ------------------------------------------------------------------

    private static readonly Color CorCaixa = new Color(0.07f, 0.09f, 0.11f, 0.96f);
    private static readonly Color CorBorda = new Color(0.45f, 0.85f, 0.65f, 1f);
    private static readonly Color CorTitulo = new Color(0.95f, 0.85f, 0.5f, 1f);

    private static DialogoMasmorra Criar()
    {
        GarantirEventSystem();

        var raiz = new GameObject("Dialogo da Masmorra");
        var dialogo = raiz.AddComponent<DialogoMasmorra>();

        var canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var escala = raiz.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.matchWidthOrHeight = 0.5f;
        raiz.AddComponent<GraphicRaycaster>();

        // Fundo escurecido que também bloqueia cliques no jogo.
        dialogo.painel = CriarImagem("Painel", raiz.transform, new Color(0f, 0f, 0f, 0.6f));
        Esticar((RectTransform)dialogo.painel.transform);

        GameObject borda = CriarImagem("Borda", dialogo.painel.transform, CorBorda);
        ((RectTransform)borda.transform).sizeDelta = new Vector2(788f, 388f);

        GameObject caixa = CriarImagem("Caixa", dialogo.painel.transform, CorCaixa);
        ((RectTransform)caixa.transform).sizeDelta = new Vector2(780f, 380f);

        dialogo.titulo = CriarTexto("Titulo", caixa.transform, 56, CorTitulo, FontStyles.Bold);
        RectTransform rtTitulo = (RectTransform)dialogo.titulo.transform;
        rtTitulo.sizeDelta = new Vector2(720f, 80f);
        rtTitulo.anchoredPosition = new Vector2(0f, 110f);

        dialogo.texto = CriarTexto("Texto", caixa.transform, 30, new Color(0.85f, 0.88f, 0.9f), FontStyles.Normal);
        RectTransform rtTexto = (RectTransform)dialogo.texto.transform;
        rtTexto.sizeDelta = new Vector2(700f, 100f);
        rtTexto.anchoredPosition = new Vector2(0f, 25f);

        dialogo.botaoSim = CriarBotao("Botao Sim", caixa.transform, new Vector2(-170f, -95f));
        dialogo.botaoNao = CriarBotao("Botao Nao", caixa.transform, new Vector2(170f, -95f));
        dialogo.botaoSim.GetComponent<Button>().onClick.AddListener(() => dialogo.Escolher(true));
        dialogo.botaoNao.GetComponent<Button>().onClick.AddListener(() => dialogo.Escolher(false));

        // Setas/WASD trocam entre os dois botões.
        var navSim = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = dialogo.botaoNao.GetComponent<Button>() };
        var navNao = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = dialogo.botaoSim.GetComponent<Button>() };
        dialogo.botaoSim.GetComponent<Button>().navigation = navSim;
        dialogo.botaoNao.GetComponent<Button>().navigation = navNao;

        dialogo.painel.SetActive(false);
        return dialogo;
    }

    private static void GarantirEventSystem()
    {
        if (EventSystem.current != null)
        {
            return;
        }

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    private static GameObject CriarImagem(string nome, Transform pai, Color cor)
    {
        var go = new GameObject(nome, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(pai, false);
        go.GetComponent<Image>().color = cor;
        return go;
    }

    private static TextMeshProUGUI CriarTexto(string nome, Transform pai, float tamanho, Color cor, FontStyles estilo)
    {
        var go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        var tmp = go.AddComponent<TextMeshProUGUI>();
        tmp.fontSize = tamanho;
        tmp.color = cor;
        tmp.fontStyle = estilo;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        tmp.raycastTarget = false;
        return tmp;
    }

    private static BotaoDialogo CriarBotao(string nome, Transform pai, Vector2 posicao)
    {
        GameObject go = CriarImagem(nome, pai, Color.white);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(280f, 90f);
        rt.anchoredPosition = posicao;

        var botao = go.AddComponent<Button>();
        botao.transition = Selectable.Transition.None; // o destaque é feito pelo BotaoDialogo

        TextMeshProUGUI rotulo = CriarTexto("Rotulo", go.transform, 40, Color.white, FontStyles.Bold);
        Esticar((RectTransform)rotulo.transform);
        // Rótulos longos ("> Ainda não <") encolhem em vez de quebrar a linha.
        rotulo.textWrappingMode = TextWrappingModes.NoWrap;
        rotulo.enableAutoSizing = true;
        rotulo.fontSizeMin = 22;
        rotulo.fontSizeMax = 40;
        rotulo.margin = new Vector4(12f, 0f, 12f, 0f);

        var componente = go.AddComponent<BotaoDialogo>();
        componente.Configurar(go.GetComponent<Image>(), rotulo);
        return componente;
    }

    private static void Esticar(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
