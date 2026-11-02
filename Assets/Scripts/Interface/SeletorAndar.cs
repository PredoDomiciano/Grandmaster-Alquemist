using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Seletor de andar do portal da masmorra. Só aparece depois que a jogadora
// conquistou o primeiro checkpoint (andar 5) e só oferece andares já
// conquistados: do 1 até o último checkpoint. Tem setas para escolher
// qualquer andar e atalhos para o andar 1 e cada checkpoint (5, 10, 15...).
// Teclado: A/D ou setas mudam o andar, Enter entra, Esc cancela.
public class SeletorAndar : MonoBehaviour
{
    private static SeletorAndar instancia;

    private GameObject painel;
    private CanvasGroup grupo;
    private RectTransform janela;
    private TextMeshProUGUI numero;
    private TextMeshProUGUI etiqueta;
    private Button setaEsquerda, setaDireita;
    private BotaoDialogo botaoEntrar, botaoCancelar;
    private RectTransform areaAtalhos;
    private readonly List<(int andar, Image fundo, TextMeshProUGUI texto)> atalhos = new List<(int, Image, TextMeshProUGUI)>();

    private int maximo = 1;
    private int escolhido = 1;
    private Action<int> aoEscolher;
    private float escalaDeTempoAnterior = 1f;

    public static bool Aberto => instancia != null && instancia.painel.activeSelf;

    public static void Abrir(int maximo, Action<int> aoEscolher)
    {
        if (instancia == null) instancia = Criar();
        instancia.Mostrar(Mathf.Max(1, maximo), aoEscolher);
    }

    private void Mostrar(int max, Action<int> acao)
    {
        if (painel.activeSelf || DialogoMasmorra.Aberto) return;
        maximo = max;
        aoEscolher = acao;
        escolhido = maximo;                 // começa no checkpoint mais fundo
        MontarAtalhos();
        Atualizar();

        escalaDeTempoAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        painel.SetActive(true);
        StartCoroutine(Entrar());
        EventSystem.current.SetSelectedGameObject(null);
        EventSystem.current.SetSelectedGameObject(botaoEntrar.gameObject);
    }

    private IEnumerator Entrar()
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / 0.18f)
        {
            float k = 1f - (1f - t) * (1f - t);
            grupo.alpha = k;
            janela.localScale = Vector3.one * Mathf.Lerp(0.9f, 1f, k);
            yield return null;
        }
        grupo.alpha = 1f;
        janela.localScale = Vector3.one;
    }

    private void Update()
    {
        if (!painel.activeSelf || Keyboard.current == null) return;
        Keyboard k = Keyboard.current;
        if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) Mudar(-1);
        if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) Mudar(+1);
        if (k.escapeKey.wasPressedThisFrame) Fechar(false);
        if (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame) Fechar(true);
    }

    private void Mudar(int passo)
    {
        escolhido = Mathf.Clamp(escolhido + passo, 1, maximo);
        Atualizar();
    }

    private void Ir(int andar)
    {
        escolhido = Mathf.Clamp(andar, 1, maximo);
        Atualizar();
    }

    private void Atualizar()
    {
        numero.text = $"Andar {escolhido}";
        bool desafio = PersistenciaMasmorra.EhDesafio(escolhido);
        bool vencido = desafio && PersistenciaMasmorra.ObterAndar(escolhido).desafioVencido;
        etiqueta.text = escolhido == 1 ? "Entrada da masmorra"
            : desafio ? (vencido ? "Andar de desafio  (vencido)" : "Andar de desafio")
            : PersistenciaMasmorra.EhCheckpoint(escolhido) ? "Checkpoint" : "Andar conquistado";
        etiqueta.color = desafio && !vencido ? TemaUI.VermelhoAviso : TemaUI.Jade;
        setaEsquerda.interactable = escolhido > 1;
        setaDireita.interactable = escolhido < maximo;

        foreach (var (andar, fundo, texto) in atalhos)
        {
            bool marcado = andar == escolhido;
            fundo.sprite = marcado ? TemaUI.BotaoDestaque : TemaUI.Botao;
            texto.color = marcado ? Color.white : TemaUI.CremeApagado;
        }
    }

    private void Fechar(bool entrar)
    {
        painel.SetActive(false);
        Time.timeScale = escalaDeTempoAnterior;
        EventSystem.current?.SetSelectedGameObject(null);
        Action<int> acao = aoEscolher;
        aoEscolher = null;
        if (entrar) acao?.Invoke(escolhido);
    }

    private void OnDestroy()
    {
        if (instancia == this)
        {
            if (painel != null && painel.activeSelf) Time.timeScale = escalaDeTempoAnterior;
            instancia = null;
        }
    }

    // Atalhos: andar 1 e cada checkpoint, em fileiras de até 8.
    private void MontarAtalhos()
    {
        foreach (Transform filho in areaAtalhos) Destroy(filho.gameObject);
        atalhos.Clear();

        var andares = new List<int> { 1 };
        for (int a = PersistenciaMasmorra.IntervaloCheckpoint; a <= maximo; a += PersistenciaMasmorra.IntervaloCheckpoint) andares.Add(a);

        const int PorFileira = 8;
        const float Largura = 96f, Altura = 60f, Folga = 10f;   // largo o bastante para os pinos não encostarem no número
        int fileiras = Mathf.CeilToInt(andares.Count / (float)PorFileira);
        for (int i = 0; i < andares.Count; i++)
        {
            int fila = i / PorFileira, col = i % PorFileira;
            int naFila = Mathf.Min(PorFileira, andares.Count - fila * PorFileira);
            float x = (col - (naFila - 1) / 2f) * (Largura + Folga);
            float y = ((fileiras - 1) / 2f - fila) * (Altura + Folga);

            int andar = andares[i];
            Image fundo = TemaUI.CriarImagem("Atalho " + andar, areaAtalhos, TemaUI.Botao, Color.white, new Vector2(Largura, Altura), true);
            ((RectTransform)fundo.transform).anchoredPosition = new Vector2(x, y);
            var botao = fundo.gameObject.AddComponent<Button>();
            botao.transition = Selectable.Transition.None;
            botao.navigation = new Navigation { mode = Navigation.Mode.None };
            botao.onClick.AddListener(() => Ir(andar));
            TextMeshProUGUI texto = TemaUI.CriarTexto("Numero", fundo.transform, 28, TemaUI.CremeApagado, new Vector2(Largura, Altura), new Vector2(0f, 3f));
            texto.fontStyle = FontStyles.Bold;
            // Andares de desafio ganham um pontinho vermelho.
            if (PersistenciaMasmorra.EhDesafio(andar))
            {
                Image ponto = TemaUI.CriarImagem("Desafio", fundo.transform, null, TemaUI.VermelhoAviso, new Vector2(10f, 10f), false);
                ((RectTransform)ponto.transform).anchoredPosition = new Vector2(Largura / 2f - 10f, Altura / 2f - 10f);
            }
            texto.text = andar.ToString();
            atalhos.Add((andar, fundo, texto));
        }
    }

    // ------------------------------------------------------------------
    // Montagem
    // ------------------------------------------------------------------

    private static SeletorAndar Criar()
    {
        Canvas canvas = TemaUI.CriarCanvas("Seletor de Andar", 510);
        var s = canvas.gameObject.AddComponent<SeletorAndar>();

        Image fundo = TemaUI.CriarImagem("Painel", canvas.transform, null, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);
        s.painel = fundo.gameObject;
        s.grupo = fundo.gameObject.AddComponent<CanvasGroup>();

        var area = new GameObject("Area", typeof(RectTransform));
        area.transform.SetParent(fundo.transform, false);
        s.janela = (RectTransform)area.transform;
        RectTransform moldura = TemaUI.CriarJanela(area.transform, new Vector2(1000f, 640f));

        TextMeshProUGUI titulo = TemaUI.CriarTitulo(moldura, 900f, 240f);
        titulo.text = "Portal da Masmorra";
        TextMeshProUGUI sub = TemaUI.CriarTexto("Subtitulo", moldura, 28, TemaUI.Creme, new Vector2(860f, 50f), new Vector2(0f, 160f));
        sub.text = "Escolha um andar já conquistado para começar";

        s.setaEsquerda = TemaUI.CriarSeta(moldura, true, new Vector2(-230f, 75f));
        s.setaDireita = TemaUI.CriarSeta(moldura, false, new Vector2(230f, 75f));
        s.setaEsquerda.onClick.AddListener(() => s.Mudar(-1));
        s.setaDireita.onClick.AddListener(() => s.Mudar(+1));

        s.numero = TemaUI.CriarTexto("Andar", moldura, 72, TemaUI.Ouro, new Vector2(380f, 100f), new Vector2(0f, 82f));
        s.numero.fontStyle = FontStyles.Bold;
        s.numero.outlineWidth = 0.18f;
        s.numero.outlineColor = new Color32(40, 14, 10, 255);
        s.etiqueta = TemaUI.CriarTexto("Etiqueta", moldura, 26, TemaUI.Jade, new Vector2(500f, 40f), new Vector2(0f, 22f));

        var atalhosGo = new GameObject("Atalhos", typeof(RectTransform));
        atalhosGo.transform.SetParent(moldura, false);
        s.areaAtalhos = (RectTransform)atalhosGo.transform;
        s.areaAtalhos.anchoredPosition = new Vector2(0f, -70f);

        s.botaoEntrar = TemaUI.CriarBotao("Entrar", moldura, new Vector2(290f, 92f), new Vector2(-165f, -225f));
        s.botaoCancelar = TemaUI.CriarBotao("Cancelar", moldura, new Vector2(290f, 92f), new Vector2(165f, -225f));
        s.botaoEntrar.Rotulo = "Entrar";
        s.botaoCancelar.Rotulo = "Ficar";
        s.botaoEntrar.GetComponent<Button>().onClick.AddListener(() => s.Fechar(true));
        s.botaoCancelar.GetComponent<Button>().onClick.AddListener(() => s.Fechar(false));
        // A/D escolhem o andar; os botões de baixo só trocam com Tab/mouse.
        s.botaoEntrar.GetComponent<Button>().navigation = new Navigation { mode = Navigation.Mode.None };
        s.botaoCancelar.GetComponent<Button>().navigation = new Navigation { mode = Navigation.Mode.None };

        s.painel.SetActive(false);
        return s;
    }
}
