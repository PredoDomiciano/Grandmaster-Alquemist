using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Minigame do caldeirão: segurar Espaço aviva a chama e soltar deixa esfriar. A
// temperatura precisa ficar na faixa dourada enquanto os ingredientes entram na
// ordem da receita (teclas 1, 2... ou clique). A cada ingrediente a faixa muda
// de lugar. A pureza é o tempo dentro da faixa menos os erros, e ela decide a
// qualidade da pílula. Se a temperatura chega ao topo, o caldeirão explode.
// Os ingredientes já foram gastos: desistir ou explodir perde tudo.
public class MinigameAlquimia : MonoBehaviour
{
    private const float TempoTotal = 24f;
    private const float TempoFinal = 4f;       // segundos para fechar o refino depois do último ingrediente
    private const float Subida = 0.42f;        // por segundo, com Espaço
    private const float Descida = 0.26f;       // por segundo, sem Espaço
    private const float LarguraFaixa = 0.22f;
    private const float PenalidadeErro = 0.15f;
    private const float PenalidadeFalta = 0.25f;
    private const int DanoExplosao = 10;

    private const float AlturaBarra = 400f;

    private static readonly float[] LimitesQualidade = { 0.4f, 0.65f, 0.85f };   // comum, superior, perfeita
    private static readonly string[] NomesQualidade = { "Inferior", "Comum", "Superior", "Perfeita" };

    private static MinigameAlquimia aberto;

    private ReceitaPilula receita;
    private InventoryManager mochila;

    private RectTransform marcador;
    private RectTransform faixa;
    private Image barraTempo;
    private Image barraPureza;
    private TextMeshProUGUI textoDica;
    private TextMeshProUGUI textoPureza;
    private Image[] passos;
    private readonly List<ItemData> ingredientes = new List<ItemData>();

    private float temperatura = 0.15f;
    private float centroFaixa;
    private float decorrido;
    private float tempoNaFaixa;
    private float fimDoRefino = TempoTotal;
    private int proximo;
    private int erros;
    private bool terminou;
    private bool noTopo;

    public static bool Aberto => aberto != null;

    private bool NaFaixa => Mathf.Abs(temperatura - centroFaixa) <= LarguraFaixa * 0.5f;

    private float Pureza
    {
        get
        {
            float tempo = decorrido > 0f ? tempoNaFaixa / decorrido : 0f;
            int faltando = terminou ? receita.ordem.Length - proximo : 0;
            return Mathf.Clamp01(tempo - erros * PenalidadeErro - faltando * PenalidadeFalta + bonusPureza);
        }
    }

    // Pureza extra das colheitas mutantes gastas na fornada (reino 2).
    private float bonusPureza;

    public static void Abrir(ReceitaPilula receita, InventoryManager mochila, float bonusPureza = 0f)
    {
        if (aberto != null) return;

        Canvas canvas = TemaUI.CriarCanvas("Minigame da Alquimia", 480);
        aberto = canvas.gameObject.AddComponent<MinigameAlquimia>();
        aberto.receita = receita;
        aberto.mochila = mochila;
        aberto.bonusPureza = bonusPureza;
        aberto.Montar(canvas.transform);
        aberto.NovaFaixa();
        Time.timeScale = 0f;
    }

    private void Update()
    {
        if (terminou || Keyboard.current == null) return;

        Keyboard teclado = Keyboard.current;
        float dt = Time.unscaledDeltaTime;
        temperatura += (teclado.spaceKey.isPressed ? Subida : -Descida) * dt;
        temperatura = Mathf.Max(0f, temperatura);

        decorrido += dt;
        if (NaFaixa) tempoNaFaixa += dt;

        for (int i = 0; i < ingredientes.Count && i < 9; i++)
        {
            if (teclado[Key.Digit1 + i].wasPressedThisFrame) Adicionar(ingredientes[i]);
        }

        AtualizarTela();

        // Ingredientes supremos não explodem: a chama trava no topo e cada vez
        // que bate lá conta um erro (a pureza cai, a fornada não se perde).
        if (temperatura >= 1f && receita.semExplosao)
        {
            temperatura = 1f;
            if (!noTopo)
            {
                noTopo = true;
                erros++;
                textoDica.text = "A chama bateu no topo! Os tesouros supremos resistem, mas a pureza cai.";
            }
        }
        else if (temperatura < 0.95f)
        {
            noTopo = false;
        }

        if (temperatura >= 1f && !receita.semExplosao) StartCoroutine(Explodir());
        else if (decorrido >= fimDoRefino) StartCoroutine(Concluir());
    }

    private void Adicionar(ItemData ingrediente)
    {
        if (terminou || proximo >= receita.ordem.Length) return;

        if (ingrediente != receita.ordem[proximo])
        {
            erros++;
            StartCoroutine(Piscar(passos[proximo], TemaUI.VermelhoAviso));
            return;
        }

        // Ingrediente certo com a chama errada entra, mas estraga um pouco.
        if (!NaFaixa) erros++;

        passos[proximo].color = TemaUI.Jade;
        proximo++;
        if (proximo >= receita.ordem.Length)
        {
            fimDoRefino = Mathf.Min(TempoTotal, decorrido + TempoFinal);
            textoDica.text = "Último ingrediente! Segure a chama até o fim.";
        }
        else
        {
            passos[proximo].color = TemaUI.Ouro;
            NovaFaixa();
        }
    }

    // A faixa nova nunca fica colada na anterior, para sempre exigir ajuste.
    private void NovaFaixa()
    {
        float novo;
        do { novo = Random.Range(0.3f, 0.75f); }
        while (Mathf.Abs(novo - centroFaixa) < 0.15f);

        centroFaixa = novo;
        faixa.anchoredPosition = new Vector2(0f, (centroFaixa - 0.5f) * AlturaBarra);
    }

    private void AtualizarTela()
    {
        marcador.anchoredPosition = new Vector2(0f, (Mathf.Min(temperatura, 1f) - 0.5f) * AlturaBarra);
        marcador.GetComponent<Image>().color = temperatura > 0.85f ? TemaUI.VermelhoAviso : Color.white;
        barraTempo.fillAmount = 1f - decorrido / TempoTotal;
        barraPureza.fillAmount = Pureza;
        textoPureza.text = $"Pureza: {Mathf.RoundToInt(Pureza * 100f)}%";
    }

    private IEnumerator Piscar(Image alvo, Color cor)
    {
        Color antes = alvo.color;
        alvo.color = cor;
        yield return new WaitForSecondsRealtime(0.2f);
        alvo.color = antes;
    }

    private IEnumerator Concluir()
    {
        terminou = true;
        float pureza = Pureza;
        int qualidade = 0;
        while (qualidade < LimitesQualidade.Length && pureza >= LimitesQualidade[qualidade]) qualidade++;

        ItemPilula pilula = receita.pilulas[qualidade];
        textoDica.text = $"Pílula {NomesQualidade[qualidade]}!";
        textoDica.color = TemaUI.Jade;
        barraPureza.fillAmount = pureza;
        textoPureza.text = $"Pureza: {Mathf.RoundToInt(pureza * 100f)}%";
        yield return new WaitForSecondsRealtime(1.4f);

        Fechar();
        if (mochila.AddItem(pilula, 1))
        {
            AvisoTela.Mostrar(pilula.itemName, $"Refinada com {Mathf.RoundToInt(pureza * 100f)}% de pureza.", TemaUI.Jade, 2.4f);
            PegarNaMao(pilula);
        }
        else
        {
            AvisoTela.Mostrar("Mochila cheia", "A pílula se perdeu: não havia onde guardá-la.", TemaUI.VermelhoAviso, 2.8f);
        }
    }

    private IEnumerator Explodir()
    {
        terminou = true;
        textoDica.text = "A chama saiu do controle!";
        textoDica.color = TemaUI.VermelhoAviso;
        yield return new WaitForSecondsRealtime(1.1f);

        Fechar();

        // A explosão machuca, mas nunca mata.
        PlayerHealth corpo = FindAnyObjectByType<PlayerHealth>();
        if (corpo != null) corpo.TakeDamage(Mathf.Min(DanoExplosao, corpo.CurrentHealth - 1));
        AvisoTela.Mostrar("O caldeirão explodiu!", "Os ingredientes se perderam.", TemaUI.VermelhoAviso, 2.8f);
    }

    // Se o refino gastou o que estava na mão (o espaço ficou vazio), a pílula
    // nova vai para a mão quando cai na barra; senão a jogadora clicava e nada
    // acontecia até apertar o número do espaço (pendência do rompimento).
    private void PegarNaMao(ItemPilula pilula)
    {
        if (mochila.SelectedItem != null) return;
        for (int i = 0; i < InventoryManager.HotbarSize && i < mochila.slots.Count; i++)
        {
            if (mochila.slots[i] != null && mochila.slots[i].item == pilula && mochila.slots[i].amount > 0)
            {
                mochila.SelectSlot(i);
                return;
            }
        }
    }

    private void Desistir()
    {
        if (!terminou) Fechar();
    }

    private void Fechar()
    {
        aberto = null;
        Time.timeScale = 1f;
        Destroy(gameObject);
    }

    // ------------------------------------------------------------------
    // Montagem da tela
    // ------------------------------------------------------------------

    private void Montar(Transform raiz)
    {
        Image fundo = TemaUI.CriarImagem("Escurecer", raiz, null, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, false);
        TemaUI.Esticar((RectTransform)fundo.transform);

        RectTransform janela = TemaUI.CriarJanela(raiz, new Vector2(1040f, 860f));
        TemaUI.CriarTitulo(janela, 900f, 358f).text = receita.nome;

        textoDica = TemaUI.CriarTexto("Dica", janela, 25, TemaUI.Creme, new Vector2(920f, 40f), new Vector2(0f, 268f));
        textoDica.text = "Segure <color=#ECC468>Espaço</color> para avivar a chama e mantenha o marcador na faixa dourada.";

        MontarTemperatura(janela);
        MontarCentro(janela);
        MontarOrdem(janela);
        MontarIngredientes(janela);

        BotaoDialogo desistir = TemaUI.CriarBotao("Desistir", janela, new Vector2(330f, 58f), new Vector2(0f, -376f));
        desistir.Rotulo = "Desistir (perde tudo)";
        desistir.GetComponent<Button>().onClick.AddListener(Desistir);
    }

    private void MontarTemperatura(Transform janela)
    {
        Image barra = TemaUI.CriarImagem("Temperatura", janela, ArteCultivo.Branco, new Color32(30, 18, 14, 255), new Vector2(84f, AlturaBarra), false);
        ((RectTransform)barra.transform).anchoredPosition = new Vector2(-380f, 30f);

        Image zona = TemaUI.CriarImagem("Faixa", barra.transform, ArteCultivo.Branco, TemaUI.Ouro, new Vector2(84f, AlturaBarra * LarguraFaixa), false);
        faixa = (RectTransform)zona.transform;

        Image perigo = TemaUI.CriarImagem("Perigo", barra.transform, ArteCultivo.Branco, new Color32(150, 32, 28, 255), new Vector2(84f, AlturaBarra * 0.15f), false);
        ((RectTransform)perigo.transform).anchoredPosition = new Vector2(0f, AlturaBarra * 0.425f);

        Image linha = TemaUI.CriarImagem("Marcador", barra.transform, ArteCultivo.Branco, Color.white, new Vector2(108f, 10f), false);
        marcador = (RectTransform)linha.transform;

        TemaUI.CriarTexto("Rotulo", janela, 22, TemaUI.CremeApagado, new Vector2(170f, 30f), new Vector2(-380f, -192f)).text = "Temperatura";
    }

    private void MontarCentro(Transform janela)
    {
        ItemData caldeirao = RegistroItens.Item(CaldeiraoCasa.NomeItem);
        Image desenho = TemaUI.CriarImagem("Caldeirao", janela, caldeirao != null ? caldeirao.icon : null, Color.white, new Vector2(240f, 240f), false);
        desenho.preserveAspect = true;
        ((RectTransform)desenho.transform).anchoredPosition = new Vector2(-70f, 90f);

        barraTempo = Barra(janela, "Tempo", TemaUI.Creme, -80f);
        TemaUI.CriarTexto("Rotulo Tempo", janela, 22, TemaUI.CremeApagado, new Vector2(340f, 30f), new Vector2(-70f, -52f)).text = "Tempo";

        barraPureza = Barra(janela, "Pureza", TemaUI.Jade, -158f);
        textoPureza = TemaUI.CriarTexto("Rotulo Pureza", janela, 22, TemaUI.CremeApagado, new Vector2(340f, 30f), new Vector2(-70f, -130f));
    }

    private static Image Barra(Transform janela, string nome, Color cor, float y)
    {
        Image fundo = TemaUI.CriarImagem(nome + " Fundo", janela, ArteCultivo.Branco, new Color32(30, 18, 14, 255), new Vector2(380f, 24f), false);
        ((RectTransform)fundo.transform).anchoredPosition = new Vector2(-70f, y);

        Image barra = TemaUI.CriarImagem(nome, fundo.transform, ArteCultivo.Branco, cor, new Vector2(372f, 16f), false);
        barra.type = Image.Type.Filled;
        barra.fillMethod = Image.FillMethod.Horizontal;
        return barra;
    }

    // Coluna com a ordem da receita: o passo atual fica dourado.
    private void MontarOrdem(Transform janela)
    {
        TemaUI.CriarTexto("Rotulo Ordem", janela, 24, TemaUI.Ouro, new Vector2(320f, 34f), new Vector2(300f, 210f)).text = "Ordem da receita";

        passos = new Image[receita.ordem.Length];
        for (int i = 0; i < passos.Length; i++)
        {
            ItemData item = receita.ordem[i];
            Image passo = TemaUI.CriarImagem("Passo " + (i + 1), janela, ArteCultivo.Branco, new Color32(70, 46, 36, 255), new Vector2(340f, 92f), false);
            ((RectTransform)passo.transform).anchoredPosition = new Vector2(300f, 136f - i * 104f);
            passos[i] = passo;

            Image icone = TemaUI.CriarImagem("Icone", passo.transform, item.icon, Color.white, new Vector2(64f, 64f), false);
            icone.preserveAspect = true;
            ((RectTransform)icone.transform).anchoredPosition = new Vector2(-126f, 0f);

            TextMeshProUGUI nome = TemaUI.CriarTexto("Nome", passo.transform, 22, new Color32(30, 16, 10, 255), new Vector2(240f, 60f), new Vector2(40f, 0f));
            nome.alignment = TextAlignmentOptions.Left;
            nome.fontStyle = FontStyles.Bold;
            nome.text = $"{i + 1}. {item.itemName}";
        }
        passos[0].color = TemaUI.Ouro;
    }

    // Um botão por ingrediente diferente, com a tecla de atalho.
    private void MontarIngredientes(Transform janela)
    {
        foreach (ItemData item in receita.ordem)
        {
            if (!ingredientes.Contains(item)) ingredientes.Add(item);
        }

        float largura = 900f / ingredientes.Count;
        for (int i = 0; i < ingredientes.Count; i++)
        {
            ItemData item = ingredientes[i];
            float x = (i - (ingredientes.Count - 1) * 0.5f) * largura;
            BotaoDialogo botao = TemaUI.CriarBotao("Ingrediente " + item.itemName, janela, new Vector2(largura - 20f, 76f), new Vector2(x, -290f));
            botao.Rotulo = $"{i + 1}  {item.itemName}";
            botao.GetComponent<Button>().onClick.AddListener(() => Adicionar(item));
        }
    }
}
