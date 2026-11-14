using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Minijogo de puxar o peixe: um canal de água vertical com a rede (faixa de
// jade) e o peixe, que sobe e desce sozinho. Segurar o clique esquerdo ou
// Espaço faz a rede subir; soltar faz cair. Com o peixe dentro da rede, a
// barra de captura enche; fora, esvazia. Cheia = pescou; vazia = o peixe foge.
// Peixes difíceis mudam de lugar mais vezes e mais rápido. Pausa o jogo.
public class MinigamePesca : MonoBehaviour
{
    private const float AlturaCanal = 420f;
    private const float TamanhoRede = 0.26f;      // fração do canal
    private const float Empuxo = 2.8f;            // aceleração da rede segurando
    private const float Gravidade = 2.3f;         // queda soltando
    private const float EnchePorSegundo = 0.32f;
    private const float CapturaInicial = 0.3f;

    private static MinigamePesca aberto;

    private ItemPeixe peixe;
    private Action<bool> aoTerminar;

    private RectTransform rede;
    private RectTransform marcaPeixe;
    private Image imagemRede;
    private Image barraCaptura;

    private float posRede = 0.5f - TamanhoRede * 0.5f, velRede;   // começa em volta do peixe
    private float carencia = 0.6f;   // segundos iniciais sem perder captura (tempo de reagir)
    private float posPeixe = 0.5f, alvoPeixe = 0.5f, velPeixe;
    private float trocaAlvo;
    private float captura = CapturaInicial;
    private bool terminou;

    public static bool Aberto => aberto != null;

    public static void Abrir(ItemPeixe peixe, Action<bool> aoTerminar)
    {
        if (aberto != null) return;
        Canvas canvas = TemaUI.CriarCanvas("Minigame da Pesca", 480);
        aberto = canvas.gameObject.AddComponent<MinigamePesca>();
        aberto.peixe = peixe;
        aberto.aoTerminar = aoTerminar;
        aberto.Montar(canvas.transform);
        Time.timeScale = 0f;
    }

    private void Montar(Transform raiz)
    {
        Image fundo = TemaUI.CriarImagem("Escurecer", raiz, null, new Color(0f, 0f, 0f, 0.35f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);

        RectTransform janela = TemaUI.CriarJanela(raiz, new Vector2(560f, 700f));
        TemaUI.CriarTitulo(janela, 480f, 280f).text = "Puxe o peixe!";
        TextMeshProUGUI dica = TemaUI.CriarTexto("Dica", janela, 22, TemaUI.Creme, new Vector2(500f, 60f), new Vector2(0f, 196f));
        dica.text = "Segure o <color=#ECC468>clique</color> ou <color=#ECC468>Espaço</color> para subir a rede e mantenha o peixe dentro dela.";

        // Canal de água.
        Image canal = TemaUI.CriarImagem("Canal", janela, ArteCultivo.Branco, new Color32(22, 46, 70, 255), new Vector2(110f, AlturaCanal), false);
        ((RectTransform)canal.transform).anchoredPosition = new Vector2(-60f, -60f);
        Image brilho = TemaUI.CriarImagem("Reflexo", canal.transform, ArteCultivo.Branco, new Color32(60, 110, 150, 120), new Vector2(14f, AlturaCanal - 20f), false);
        ((RectTransform)brilho.transform).anchoredPosition = new Vector2(-34f, 0f);

        imagemRede = TemaUI.CriarImagem("Rede", canal.transform, ArteCultivo.Branco, new Color32(120, 210, 160, 150), new Vector2(110f, AlturaCanal * TamanhoRede), false);
        rede = (RectTransform)imagemRede.transform;
        Image bordaCima = TemaUI.CriarImagem("Borda", rede, ArteCultivo.Branco, TemaUI.Jade, new Vector2(110f, 4f), false);
        ((RectTransform)bordaCima.transform).anchoredPosition = new Vector2(0f, AlturaCanal * TamanhoRede * 0.5f);
        Image bordaBaixo = TemaUI.CriarImagem("Borda", rede, ArteCultivo.Branco, TemaUI.Jade, new Vector2(110f, 4f), false);
        ((RectTransform)bordaBaixo.transform).anchoredPosition = new Vector2(0f, -AlturaCanal * TamanhoRede * 0.5f);

        Image icone = TemaUI.CriarImagem("Peixe", canal.transform, peixe != null ? peixe.icon : null, Color.white, new Vector2(60f, 60f), false);
        icone.preserveAspect = true;
        marcaPeixe = (RectTransform)icone.transform;

        // Barra de captura ao lado.
        Image trilho = TemaUI.CriarImagem("Captura", janela, ArteCultivo.Branco, new Color32(30, 18, 14, 255), new Vector2(34f, AlturaCanal), false);
        ((RectTransform)trilho.transform).anchoredPosition = new Vector2(60f, -60f);
        barraCaptura = TemaUI.CriarImagem("Cheio", trilho.transform, ArteCultivo.Branco, TemaUI.Ouro, new Vector2(34f, AlturaCanal), false);
        var rtCheio = (RectTransform)barraCaptura.transform;
        rtCheio.pivot = new Vector2(0.5f, 0f);
        rtCheio.anchoredPosition = new Vector2(0f, -AlturaCanal * 0.5f);
        TemaUI.CriarTexto("Rotulo", janela, 20, TemaUI.CremeApagado, new Vector2(140f, 30f), new Vector2(60f, -290f)).text = "Captura";

        BotaoDialogo soltar = TemaUI.CriarBotao("Soltar", janela, new Vector2(240f, 54f), new Vector2(0f, -310f));
        soltar.Rotulo = "Soltar a linha";
        soltar.GetComponent<Button>().onClick.AddListener(() => Terminar(false));
        ((RectTransform)soltar.transform).anchoredPosition = new Vector2(190f, -290f);
        ((RectTransform)soltar.transform).sizeDelta = new Vector2(180f, 54f);
    }

    private void Update()
    {
        if (terminou) return;
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float dif = peixe != null ? peixe.dificuldade : 0.3f;

        // Rede: sobe segurando, cai soltando, para nas pontas.
        bool segurando = (Mouse.current != null && Mouse.current.leftButton.isPressed) ||
                         (Keyboard.current != null && Keyboard.current.spaceKey.isPressed);
        velRede += (segurando ? Empuxo : -Gravidade) * dt;
        posRede += velRede * dt;
        if (posRede < 0f) { posRede = 0f; velRede = Mathf.Max(0f, velRede) * 0.3f; }
        if (posRede > 1f - TamanhoRede) { posRede = 1f - TamanhoRede; velRede = Mathf.Min(0f, velRede) * 0.3f; }

        // Peixe: escolhe um ponto novo de tempos em tempos e vai até ele.
        trocaAlvo -= dt;
        if (trocaAlvo <= 0f)
        {
            float alcance = 0.25f + dif * 0.6f;
            alvoPeixe = Mathf.Clamp(posPeixe + UnityEngine.Random.Range(-alcance, alcance), 0.05f, 0.95f);
            trocaAlvo = UnityEngine.Random.Range(0.5f, 1.6f) * (1.2f - dif * 0.8f);
        }
        posPeixe = Mathf.SmoothDamp(posPeixe, alvoPeixe, ref velPeixe, 0.55f - dif * 0.4f, 2f, dt);

        // Captura.
        bool dentro = posPeixe >= posRede && posPeixe <= posRede + TamanhoRede;
        carencia -= dt;
        if (dentro) captura += EnchePorSegundo * dt;
        else if (carencia <= 0f) captura -= (0.17f + dif * 0.13f) * dt;

        float baseY = -AlturaCanal * 0.5f;
        rede.anchoredPosition = new Vector2(0f, baseY + AlturaCanal * (posRede + TamanhoRede * 0.5f));
        marcaPeixe.anchoredPosition = new Vector2(0f, baseY + AlturaCanal * posPeixe);
        marcaPeixe.localScale = new Vector3(Mathf.Sin(Time.unscaledTime * 6f) >= 0f ? 1f : -1f, 1f, 1f);   // rabeia
        imagemRede.color = dentro ? new Color32(140, 230, 170, 170) : new Color32(120, 210, 160, 110);
        barraCaptura.rectTransform.sizeDelta = new Vector2(34f, AlturaCanal * Mathf.Clamp01(captura));
        barraCaptura.color = captura < 0.25f ? (Color)TemaUI.VermelhoAviso : TemaUI.Ouro;

        if (captura >= 1f) Terminar(true);
        else if (captura <= 0f) Terminar(false);
    }

    private void Terminar(bool pescou)
    {
        if (terminou) return;
        terminou = true;
        Time.timeScale = 1f;
        aberto = null;
        Destroy(gameObject);
        aoTerminar?.Invoke(pescou);
    }

    private void OnDestroy()
    {
        if (aberto == this) { aberto = null; Time.timeScale = 1f; }
    }
}
