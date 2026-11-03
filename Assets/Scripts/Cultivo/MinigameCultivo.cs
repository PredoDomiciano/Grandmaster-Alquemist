using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Minigame do Tomo de Cultivo ("Circulação do Qi"): uma bolinha de Qi gira
// pelo meridiano (o anel) e o jogador aperta Espaço/clique quando ela passa
// pela marca dourada. 5 acertos = aprende a cultivar (o tomo é gasto);
// 3 erros = o Qi se dispersa e o tomo continua na mochila.
// A cada acerto a bolinha gira mais rápido e a marca fica menor.
public class MinigameCultivo : MonoBehaviour
{
    private const int AcertosNecessarios = 5;
    private const int ErrosPermitidos = 3;
    private const float Folga = 5f;   // graus de tolerância nas bordas da marca

    private static MinigameCultivo aberto;

    private InventoryManager inventario;
    private float escalaDeTempoAnterior;

    private RectTransform giro;       // pivô que gira a bolinha
    private Image trilha;
    private Image marca;
    private Image bolinha;
    private readonly Image[] nos = new Image[AcertosNecessarios];
    private TextMeshProUGUI textoErros;
    private TextMeshProUGUI textoDica;
    private RectTransform botaoDesistir;

    private float angulo;             // posição da bolinha, graus no sentido horário a partir do topo
    private float velocidade = 150f;  // graus por segundo
    private float inicioMarca;
    private float tamanhoMarca = 55f;
    private int acertos;
    private int erros;
    private float bloqueioEntrada;    // ignora o clique que abriu o minigame
    private bool terminou;

    public static bool Aberto => aberto != null;

    public static void Abrir(InventoryManager inventario)
    {
        if (aberto != null) return;
        aberto = Criar();
        aberto.inventario = inventario;
        aberto.escalaDeTempoAnterior = Time.timeScale > 0f ? Time.timeScale : 1f;
        Time.timeScale = 0f;
        aberto.bloqueioEntrada = Time.unscaledTime + 0.35f;
        aberto.NovaMarca();
    }

    private void Update()
    {
        if (terminou) return;

        angulo = Mathf.Repeat(angulo + velocidade * Time.unscaledDeltaTime, 360f);
        giro.localEulerAngles = new Vector3(0f, 0f, -angulo);

        bool apertou = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) ||
                       (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame && !SobreBotao());
        if (apertou && Time.unscaledTime >= bloqueioEntrada)
        {
            Tentar();
        }
    }

    // O clique no botão "Desistir" não conta como tentativa.
    private bool SobreBotao()
    {
        return botaoDesistir != null &&
               RectTransformUtility.RectangleContainsScreenPoint(botaoDesistir, Mouse.current.position.ReadValue(), null);
    }

    private void Tentar()
    {
        float dentro = Mathf.Repeat(angulo - inicioMarca + Folga, 360f);
        bool acertou = dentro <= tamanhoMarca + 2f * Folga;

        if (acertou)
        {
            nos[acertos].color = TemaUI.Jade;
            acertos++;
            StartCoroutine(Piscar(TemaUI.Jade));
            if (acertos >= AcertosNecessarios)
            {
                StartCoroutine(Terminar(true));
                return;
            }
            velocidade *= 1.22f;
            tamanhoMarca = Mathf.Max(28f, tamanhoMarca - 6f);
        }
        else
        {
            erros++;
            StartCoroutine(Piscar(TemaUI.VermelhoAviso));
            AtualizarErros();
            if (erros >= ErrosPermitidos)
            {
                StartCoroutine(Terminar(false));
                return;
            }
        }
        NovaMarca();
    }

    // A marca nova fica pelo menos um quarto de volta à frente da bolinha.
    private void NovaMarca()
    {
        inicioMarca = Mathf.Repeat(angulo + Random.Range(100f, 260f), 360f);
        marca.fillAmount = tamanhoMarca / 360f;
        marca.rectTransform.localEulerAngles = new Vector3(0f, 0f, -inicioMarca);
    }

    private IEnumerator Piscar(Color cor)
    {
        trilha.color = cor;
        bolinha.rectTransform.localScale = Vector3.one * 1.5f;
        yield return new WaitForSecondsRealtime(0.18f);
        trilha.color = new Color32(70, 46, 36, 255);
        bolinha.rectTransform.localScale = Vector3.one;
    }

    private void AtualizarErros()
    {
        int restam = ErrosPermitidos - erros;
        textoErros.text = $"Falhas restantes: {restam}";
        textoErros.color = restam <= 1 ? TemaUI.VermelhoAviso : TemaUI.CremeApagado;
    }

    private IEnumerator Terminar(bool sucesso)
    {
        terminou = true;
        textoDica.text = sucesso ? "O Qi circulou por todo o corpo!" : "O Qi se dispersou...";
        textoDica.color = sucesso ? TemaUI.Jade : TemaUI.VermelhoAviso;
        yield return new WaitForSecondsRealtime(1.1f);
        Fechar();

        if (sucesso)
        {
            if (inventario != null && ItemTomo.Simples != null && inventario.SelectedItem == ItemTomo.Simples)
            {
                inventario.ConsumirSelecionado(1);
            }
            Cultivo.AprenderCultivo();
        }
        else
        {
            AvisoTela.Mostrar("O Qi se dispersou", "O tomo continua com você. Respire e tente de novo.", TemaUI.CremeApagado, 2.8f);
        }
    }

    private void Desistir()
    {
        if (terminou) return;
        Fechar();
    }

    private void Fechar()
    {
        Time.timeScale = escalaDeTempoAnterior;
        aberto = null;
        Destroy(gameObject);
    }

    private void OnDestroy()
    {
        if (aberto == this)
        {
            aberto = null;
            Time.timeScale = escalaDeTempoAnterior;
        }
    }

    // ------------------------------------------------------------------
    // Montagem da tela
    // ------------------------------------------------------------------

    private static MinigameCultivo Criar()
    {
        Canvas canvas = TemaUI.CriarCanvas("Minigame do Cultivo", 480);
        var jogo = canvas.gameObject.AddComponent<MinigameCultivo>();

        Image fundo = TemaUI.CriarImagem("Escurecer", canvas.transform, null, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);

        RectTransform janela = TemaUI.CriarJanela(canvas.transform, new Vector2(760f, 720f));
        TextMeshProUGUI titulo = TemaUI.CriarTitulo(janela, 680f, 300f);
        titulo.text = "Circulação do Qi";

        jogo.textoDica = TemaUI.CriarTexto("Dica", janela, 26, TemaUI.Creme, new Vector2(660f, 70f), new Vector2(0f, 205f));
        jogo.textoDica.text = "Aperte <color=#ECC468>Espaço</color> (ou clique) quando o Qi passar pela marca dourada.";

        // Meridiano: trilha escura, marca dourada (arco) e a bolinha de Qi.
        const float lado = 300f;
        jogo.trilha = TemaUI.CriarImagem("Meridiano", janela, ArteCultivo.Circulo, new Color32(70, 46, 36, 255), new Vector2(lado, lado), false);
        ((RectTransform)jogo.trilha.transform).anchoredPosition = new Vector2(0f, 10f);

        jogo.marca = TemaUI.CriarImagem("Marca", jogo.trilha.transform, ArteCultivo.Circulo, TemaUI.Ouro, new Vector2(lado, lado), false);
        jogo.marca.type = Image.Type.Filled;
        jogo.marca.fillMethod = Image.FillMethod.Radial360;
        jogo.marca.fillOrigin = (int)Image.Origin360.Top;
        jogo.marca.fillClockwise = true;

        var pivo = new GameObject("Giro", typeof(RectTransform));
        pivo.transform.SetParent(jogo.trilha.transform, false);
        jogo.giro = (RectTransform)pivo.transform;
        jogo.giro.sizeDelta = Vector2.zero;
        jogo.bolinha = TemaUI.CriarImagem("Qi", jogo.giro, ArteCultivo.Ponto, new Color32(200, 255, 225, 255), new Vector2(45f, 45f), false);
        ((RectTransform)jogo.bolinha.transform).anchoredPosition = new Vector2(0f, lado * ArteCultivo.RaioMeioCirculo);

        TextMeshProUGUI centro = TemaUI.CriarTexto("Dantian", jogo.trilha.transform, 22, TemaUI.CremeApagado, new Vector2(200f, 60f), Vector2.zero);
        centro.text = "dantian";

        // 5 nós dos meridianos: acendem a cada acerto.
        for (int i = 0; i < AcertosNecessarios; i++)
        {
            Image no = TemaUI.CriarImagem("No " + (i + 1), janela, ArteCultivo.Ponto, new Color32(60, 40, 32, 255), new Vector2(40f, 40f), false);
            ((RectTransform)no.transform).anchoredPosition = new Vector2((i - 2) * 64f, -180f);
            jogo.nos[i] = no;
        }

        jogo.textoErros = TemaUI.CriarTexto("Erros", janela, 24, TemaUI.CremeApagado, new Vector2(500f, 34f), new Vector2(0f, -224f));
        jogo.AtualizarErros();

        BotaoDialogo desistir = TemaUI.CriarBotao("Desistir", janela, new Vector2(240f, 64f), new Vector2(0f, -284f));
        desistir.Rotulo = "Desistir";
        desistir.GetComponent<Button>().onClick.AddListener(jogo.Desistir);
        jogo.botaoDesistir = (RectTransform)desistir.transform;

        return jogo;
    }
}
