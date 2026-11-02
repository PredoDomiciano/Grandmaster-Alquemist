using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Janela de confirmação do jogo ("Dormir?", "Entrar na masmorra?", "Descer
// mais?", "Sair?"), no tema xianxia do TemaUI: moldura de laca com friso
// dourado, título dourado com divisor de jade e botões em placa. É montada
// por código na primeira vez, pausa o jogo enquanto está aberta e entra com
// uma animação curta (aparece crescendo e clareando).
public class DialogoMasmorra : MonoBehaviour
{
    private static DialogoMasmorra instancia;

    private GameObject painel;
    private CanvasGroup grupo;
    private RectTransform janela;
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
        if (painel.activeSelf || SeletorAndar.Aberto)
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
        ((RectTransform)botaoSim.transform).anchoredPosition = textoNao != null ? new Vector2(-165f, -120f) : new Vector2(0f, -120f);

        aoSim = sim;
        aoNao = nao;

        escalaDeTempoAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        painel.SetActive(true);
        StartCoroutine(Entrar());

        // Começa na opção segura ("Ficar"/"Não"); o mouse troca a seleção.
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(textoNao != null ? botaoNao.gameObject : botaoSim.gameObject);
    }

    private IEnumerator Entrar()
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.18f)
        {
            float k = 1f - (1f - t) * (1f - t);            // desacelera no final
            grupo.alpha = k;
            janela.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, k);
            yield return null;
        }
        grupo.alpha = 1f;
        janela.localScale = Vector3.one;
    }

    private void Update()
    {
        // Esc = escolher a opção segura (o botão "não"), se houver.
        if (painel.activeSelf && botaoNao.gameObject.activeSelf &&
            UnityEngine.InputSystem.Keyboard.current != null &&
            UnityEngine.InputSystem.Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Escolher(false);
        }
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

    private static DialogoMasmorra Criar()
    {
        Canvas canvas = TemaUI.CriarCanvas("Dialogo do Jogo", 500);
        var dialogo = canvas.gameObject.AddComponent<DialogoMasmorra>();

        // Fundo escurecido que também bloqueia cliques no jogo.
        Image fundo = TemaUI.CriarImagem("Painel", canvas.transform, null, new Color(0f, 0f, 0f, 0.55f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);
        dialogo.painel = fundo.gameObject;
        dialogo.grupo = fundo.gameObject.AddComponent<CanvasGroup>();

        var area = new GameObject("Area", typeof(RectTransform));
        area.transform.SetParent(fundo.transform, false);
        dialogo.janela = (RectTransform)area.transform;
        RectTransform moldura = TemaUI.CriarJanela(area.transform, new Vector2(820f, 420f));

        dialogo.titulo = TemaUI.CriarTitulo(moldura, 720f, 135f);
        dialogo.texto = TemaUI.CriarTexto("Texto", moldura, 32, TemaUI.Creme, new Vector2(700f, 130f), new Vector2(0f, 15f));
        dialogo.texto.lineSpacing = 8f;

        dialogo.botaoSim = TemaUI.CriarBotao("Botao Sim", moldura, new Vector2(290f, 92f), new Vector2(-165f, -120f));
        dialogo.botaoNao = TemaUI.CriarBotao("Botao Nao", moldura, new Vector2(290f, 92f), new Vector2(165f, -120f));
        dialogo.botaoSim.GetComponent<Button>().onClick.AddListener(() => dialogo.Escolher(true));
        dialogo.botaoNao.GetComponent<Button>().onClick.AddListener(() => dialogo.Escolher(false));

        // Setas/WASD trocam entre os dois botões.
        dialogo.botaoSim.GetComponent<Button>().navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnRight = dialogo.botaoNao.GetComponent<Button>() };
        dialogo.botaoNao.GetComponent<Button>().navigation = new Navigation { mode = Navigation.Mode.Explicit, selectOnLeft = dialogo.botaoSim.GetComponent<Button>() };

        dialogo.painel.SetActive(false);
        return dialogo;
    }
}
