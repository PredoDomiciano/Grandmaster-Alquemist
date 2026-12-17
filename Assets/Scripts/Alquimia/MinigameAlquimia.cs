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
// Tela: sala de refino com o caldeirão no fogo (a chama cresce com a temperatura
// e com o Espaço), o termômetro de bronze à esquerda, a vareta de incenso que
// queima marcando o tempo e a receita à direita. Arte em Resources/Minijogos
// (Docs/Minijogos/gerador); coordenadas em pixels da arte, numa tela de 480x270.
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

    private const float AlturaBarra = 132f;    // escala do termômetro, em pixels da arte
    private const float XBoca = 105.5f, YBoca = 96f;   // boca do caldeirão dentro da sala (y a partir de baixo)

    private static readonly float[] LimitesQualidade = { 0.4f, 0.65f, 0.85f };   // comum, superior, perfeita
    private static readonly string[] NomesQualidade = { "Inferior", "Comum", "Superior", "Perfeita" };

    private static MinigameAlquimia aberto;

    private ReceitaPilula receita;
    private InventoryManager mochila;

    private RectTransform tela, sala, palco;   // palco = caldeirão e fogo (treme junto)
    private Image marcador, faixa;
    private Image barraPureza;
    private Image fogo, luz, brasa, corpo, borda, liquido, vareta, pontaIncenso;
    private Sprite[][] chamas;
    private Sprite[] fervura;
    private ParticulasUI vapor, faiscas;
    private TextMeshProUGUI textoDica;
    private TextMeshProUGUI textoPureza;
    private readonly TextMeshProUGUI[] nomesQualidade = new TextMeshProUGUI[4];
    private Image[] passos;
    private Image[] iconesPassos;
    private readonly List<RectTransform> bandejas = new List<RectTransform>();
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

    // Só desenho (não muda a regra).
    private float tempo, proximoVapor, proximaFaisca, tremor, clarao, yFaixa;
    private bool avivando;

    // Só para o teste ao vivo (Editor/TesteMinijogosAoVivo): no lugar do Espaço.
    public static bool? SegurarTeste;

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

        RectTransform tela = ArteMenu.CriarTela("Minigame da Alquimia", 480, out Canvas canvas);
        aberto = canvas.gameObject.AddComponent<MinigameAlquimia>();
        aberto.tela = tela;
        aberto.receita = receita;
        aberto.mochila = mochila;
        aberto.bonusPureza = bonusPureza;
        aberto.Montar(canvas.transform);
        aberto.NovaFaixa();
        aberto.yFaixa = aberto.centroFaixa;
        aberto.AtualizarTela(0f);
        Time.timeScale = 0f;
    }

    private void Update()
    {
        if (terminou || Keyboard.current == null) return;

        ArteMinijogo.SoltarFoco();
        Keyboard teclado = Keyboard.current;
        float dt = Time.unscaledDeltaTime;
        avivando = SegurarTeste ?? teclado.spaceKey.isPressed;
        temperatura += (avivando ? Subida : -Descida) * dt;
        temperatura = Mathf.Max(0f, temperatura);

        decorrido += dt;
        if (NaFaixa) tempoNaFaixa += dt;

        for (int i = 0; i < ingredientes.Count && i < 9; i++)
        {
            if (teclado[Key.Digit1 + i].wasPressedThisFrame) Adicionar(ingredientes[i]);
        }

        AtualizarTela(dt);

        // Ingredientes supremos não explodem: a chama trava no topo e cada vez
        // que bate lá conta um erro (a pureza cai, a fornada não se perde).
        if (temperatura >= 1f && receita.semExplosao)
        {
            temperatura = 1f;
            if (!noTopo)
            {
                noTopo = true;
                erros++;
                Fumacear(5);
                tremor = 0.4f;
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
            StartCoroutine(PiscarErro(passos[proximo]));
            Fumacear(6);
            tremor = 0.35f;
            return;
        }

        // Ingrediente certo com a chama errada entra, mas estraga um pouco.
        if (!NaFaixa)
        {
            erros++;
            Fumacear(4);
        }
        StartCoroutine(Jogar(ingrediente));

        passos[proximo].sprite = ArteMinijogo.S("Alq_Passo_Feito");
        ArteMinijogo.Alfa(iconesPassos[proximo], 0.55f);
        proximo++;
        if (proximo >= receita.ordem.Length)
        {
            fimDoRefino = Mathf.Min(TempoTotal, decorrido + TempoFinal);
            textoDica.text = "Último ingrediente! Segure a chama até o fim.";
        }
        else
        {
            passos[proximo].sprite = ArteMinijogo.S("Alq_Passo_Atual");
            NovaFaixa();
        }
    }

    // A faixa nova nunca fica colada na anterior, para sempre exigir ajuste.
    private void NovaFaixa()
    {
        float novo;
        do { novo = Random.Range(0.3f, 0.75f); }
        while (Mathf.Abs(novo - centroFaixa) < 0.15f);

        centroFaixa = novo;   // o suporte dourado desliza até lá no AtualizarTela
    }

    private void AtualizarTela(float dt)
    {
        tempo += dt;
        float t = Mathf.Min(temperatura, 1f);
        bool quente = temperatura > 0.85f;

        // Termômetro.
        marcador.rectTransform.anchoredPosition = new Vector2(17f, 19f + t * AlturaBarra) * ArteMinijogo.E;
        marcador.sprite = ArteMinijogo.S(quente ? "Alq_Marcador_Quente" : "Alq_Marcador");
        yFaixa = Mathf.MoveTowards(yFaixa, centroFaixa, dt * 3f);
        faixa.rectTransform.anchoredPosition = new Vector2(17f, 19f + yFaixa * AlturaBarra) * ArteMinijogo.E;
        faixa.color = NaFaixa ? Color.white : new Color(0.8f, 0.74f, 0.66f, 1f);

        // Incenso: a vareta encurta e a brasa desce com ela.
        float resta = Mathf.Clamp01(1f - decorrido / TempoTotal);
        vareta.fillAmount = resta;
        pontaIncenso.rectTransform.anchoredPosition = new Vector2(186.5f, YVareta + 46f * resta) * ArteMinijogo.E;
        ArteMinijogo.Alfa(pontaIncenso, 0.8f + 0.2f * Mathf.Sin(tempo * 9f));

        // Pureza e a qualidade que ela daria agora.
        float pureza = Pureza;
        barraPureza.fillAmount = Mathf.Clamp01((3f + 206f * pureza) / 212f);
        textoPureza.text = $"Pureza: {Mathf.RoundToInt(pureza * 100f)}%";
        int q = QualidadeDe(pureza);
        for (int i = 0; i < nomesQualidade.Length; i++) nomesQualidade[i].color = i == q ? ArteMenu.OuroTexto : ArteMenu.Apagado;

        Caldeirao(dt, t, quente, pureza);
    }

    // Fogo, líquido fervendo, brilho na sala, vapor e tremor.
    private void Caldeirao(float dt, float t, bool quente, float pureza)
    {
        int forca = t < 0.35f ? 0 : t < 0.72f ? 1 : 2;
        if (avivando) forca = Mathf.Max(1, forca);
        fogo.sprite = chamas[forca][(int)(tempo * (avivando ? 13f : 9f)) % 4];
        ArteMinijogo.Alfa(luz, Mathf.Clamp01(0.3f + t * 0.7f + Mathf.Sin(tempo * 11f) * 0.05f + Mathf.Sin(tempo * 17f) * 0.04f));
        ArteMinijogo.Alfa(brasa, Mathf.Clamp01(t * t * 1.1f));

        liquido.sprite = fervura[(int)(tempo * Mathf.Lerp(3f, 10f, t)) % 4];
        Color cor = Color.Lerp(new Color32(150, 124, 92, 255), new Color32(112, 232, 176, 255), pureza);
        if (quente) cor = Color.Lerp(cor, new Color32(255, 112, 60, 255), (t - 0.85f) / 0.15f);
        clarao = Mathf.MoveTowards(clarao, 0f, dt * 2.5f);
        liquido.color = Color.Lerp(cor, Color.white, clarao);

        proximoVapor -= dt;
        if (proximoVapor <= 0f)
        {
            proximoVapor = Mathf.Lerp(0.55f, 0.12f, t);
            string peca = Random.value < 0.4f ? "Alq_Vapor_2" : Random.value < 0.6f ? "Alq_Vapor_3" : "Alq_Vapor_5";
            vapor.Soltar(ArteMinijogo.S(peca), new Vector2(XBoca + Random.Range(-24f, 24f), YBoca + 4f), new Vector2(Random.Range(-3f, 3f), Random.Range(14f, 24f)), 1.6f, 0f, 0.55f, Color.Lerp(cor, Color.white, 0.6f), 2f, 0.5f);
            if (decorrido < TempoTotal) vapor.Soltar(ArteMinijogo.S("Alq_Vapor_2"), new Vector2(186.5f, YVareta + 48f * (1f - decorrido / TempoTotal)), new Vector2(1f, 10f), 1.3f, 0f, 0.35f, null, 1.5f);
        }
        proximaFaisca -= dt;
        if (proximaFaisca <= 0f && (avivando || quente))
        {
            proximaFaisca = quente ? 0.05f : 0.12f;
            faiscas.Soltar(ArteMinijogo.S("Faisca"), new Vector2(XBoca + Random.Range(-34f, 34f), 26f), new Vector2(Random.Range(-16f, 16f), Random.Range(30f, 62f)), 0.7f, 20f);
        }
        vapor.Atualizar(dt);
        faiscas.Atualizar(dt);

        tremor = Mathf.MoveTowards(tremor, 0f, dt);
        float forcaTremor = Mathf.Max(tremor > 0f ? 1.5f : 0f, quente ? Mathf.Lerp(0.4f, 1.6f, (t - 0.85f) / 0.15f) : 0f);
        palco.anchoredPosition = new Vector2(Mathf.Round(Random.Range(-forcaTremor, forcaTremor)), 0f) * ArteMinijogo.E;
    }

    private void Fumacear(int n)
    {
        for (int i = 0; i < n; i++)
            vapor.Soltar(ArteMinijogo.S(i % 2 == 0 ? "Alq_Fumaca_4" : "Alq_Fumaca_7"), new Vector2(XBoca + Random.Range(-20f, 20f), YBoca + 2f), new Vector2(Random.Range(-12f, 12f), Random.Range(22f, 40f)), 1.1f, 0f, 0.95f, null, 1f, 0.6f);
    }

    // O ingrediente voa em arco da bandeja até a boca do caldeirão e respinga.
    private IEnumerator Jogar(ItemData ingrediente)
    {
        int i = ingredientes.IndexOf(ingrediente);
        Vector2 de = i >= 0 && i < bandejas.Count ? (Vector2)tela.InverseTransformPoint(bandejas[i].TransformPoint(bandejas[i].rect.center)) : Vector2.zero;
        Vector2 ate = new Vector2(82f + XBoca - 240f, 135f - 190f + YBoca) * ArteMinijogo.E;
        Image voando = ArteMinijogo.Solta("Ingrediente", tela, ingrediente.icon, 0f, 0f);
        RectTransform rt = voando.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(16f, 16f) * ArteMinijogo.E;
        voando.preserveAspect = true;
        for (float t = 0f; t < 0.42f; t += Time.unscaledDeltaTime)
        {
            float u = t / 0.42f;
            rt.anchoredPosition = Vector2.Lerp(de, ate, u) + Vector2.up * (Mathf.Sin(u * Mathf.PI) * 46f * ArteMinijogo.E);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Round(u * 4f) * 90f);
            yield return null;
        }
        Destroy(voando.gameObject);
        clarao = 1f;
        Color cor = liquido.color;
        for (int k = 0; k < 14; k++)
            faiscas.Soltar(ArteMinijogo.S("Pesca_Gota"), new Vector2(XBoca + Random.Range(-14f, 14f), YBoca + 2f), new Vector2(Random.Range(-34f, 34f), Random.Range(30f, 66f)), 0.6f, 180f, 1f, Color.Lerp(cor, Color.white, 0.3f));
    }

    private static IEnumerator PiscarErro(Image alvo)
    {
        Sprite antes = alvo.sprite;
        if (antes == ArteMinijogo.S("Alq_Passo_Erro")) yield break;   // já está piscando
        alvo.sprite = ArteMinijogo.S("Alq_Passo_Erro");
        yield return new WaitForSecondsRealtime(0.22f);
        if (alvo != null && alvo.sprite == ArteMinijogo.S("Alq_Passo_Erro")) alvo.sprite = antes;
    }

    private static int QualidadeDe(float pureza)
    {
        int q = 0;
        while (q < LimitesQualidade.Length && pureza >= LimitesQualidade[q]) q++;
        return q;
    }

    private IEnumerator Concluir()
    {
        terminou = true;
        float pureza = Pureza;
        int qualidade = QualidadeDe(pureza);

        ItemPilula pilula = receita.pilulas[qualidade];
        textoDica.text = $"Pílula {NomesQualidade[qualidade]}!";
        textoDica.color = TemaUI.Jade;
        avivando = false;
        AtualizarTela(0f);

        // A pílula sobe do caldeirão com raios de luz (dourados na superior e na perfeita) e estrelas.
        var grupo = ArteMenu.Grupo("Pilula", sala);
        Sprite[] raios = ArteMinijogo.Quadros(qualidade >= 2 ? "Raios_Ouro" : "Raios_Jade", 2);
        Image halo = ArteMinijogo.Solta("Raios", grupo, raios[0], XBoca, YBoca);
        Image joia = ArteMinijogo.Solta("Pilula", grupo, pilula.icon, XBoca, YBoca);
        joia.preserveAspect = true;
        joia.rectTransform.sizeDelta = new Vector2(16f, 16f) * ArteMinijogo.E;
        var estrelas = new ParticulasUI(ArteMenu.Grupo("Estrelas", grupo));
        float proxima = 0f;
        for (float t = 0f; t < 1.9f;)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            t += dt;
            temperatura = Mathf.MoveTowards(temperatura, 0.2f, dt * 0.5f);
            Caldeirao(dt, temperatura, false, pureza);
            tempo += dt;
            float u = Mathf.Clamp01(t / 0.7f);
            u = 1f - (1f - u) * (1f - u);
            var pos = new Vector2(XBoca, Mathf.Lerp(YBoca - 4f, YBoca + 12f, u) + Mathf.Sin(t * 5f));
            joia.rectTransform.anchoredPosition = halo.rectTransform.anchoredPosition = pos * ArteMinijogo.E;
            joia.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 2f, u);
            halo.sprite = raios[(int)(t * 8f) % 2];
            halo.transform.localScale = Vector3.one * (u * (qualidade == 0 ? 0.6f : 1f));
            proxima -= dt;
            if (proxima <= 0f && u > 0.5f && qualidade > 0)
            {
                proxima = qualidade == 3 ? 0.05f : 0.12f;
                Vector2 v = Random.insideUnitCircle.normalized;
                estrelas.Soltar(ArteMinijogo.S(Random.value < 0.5f ? "Estrela" : "Faisca"), pos + v * 14f, v * 30f, 0.6f);
            }
            estrelas.Atualizar(dt);
            yield return null;
        }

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
        yield return AnimarExplosao();

        Fechar();

        // A explosão machuca, mas nunca mata.
        PlayerHealth corpo = FindAnyObjectByType<PlayerHealth>();
        if (corpo != null) corpo.TakeDamage(Mathf.Min(DanoExplosao, corpo.CurrentHealth - 1));
        AvisoTela.Mostrar("O caldeirão explodiu!", "Os ingredientes se perderam.", TemaUI.VermelhoAviso, 2.8f);
    }

    // Clarão, bola de fogo por cima do caldeirão (que fica chamuscado), a tela treme e sobra fumaça.
    private IEnumerator AnimarExplosao()
    {
        Sprite[] quadros = ArteMinijogo.Quadros("Alq_Explosao", 6);
        Image bola = ArteMinijogo.Solta("Explosao", sala, quadros[0], XBoca, YBoca - 8f);
        Image flash = ArteMenu.Bloco("Clarao", sala, Color.white, 0f, 0f, 212f, 142f);
        Vector2 centro = tela.anchoredPosition;
        bool fumegou = false;
        for (float t = 0f; t < 1.4f;)
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            t += dt;
            tempo += dt;
            int q = (int)(t / 0.085f);
            bola.enabled = q < 6;
            if (q < 6) bola.sprite = quadros[q];
            ArteMinijogo.Alfa(flash, Mathf.Clamp01(1f - t / 0.18f));
            float f = Mathf.Clamp01(1f - t / 0.6f) * 5f;
            tela.anchoredPosition = centro + new Vector2(Mathf.Round(Random.Range(-f, f)), Mathf.Round(Random.Range(-f, f))) * ArteMinijogo.E;
            if (t > 0.15f)
            {
                corpo.color = borda.color = new Color(0.42f, 0.36f, 0.36f, 1f);
                liquido.color = new Color32(54, 42, 40, 255);
                fogo.sprite = chamas[0][(int)(tempo * 8f) % 4];
                ArteMinijogo.Alfa(brasa, 0f);
            }
            if (!fumegou && t > 0.2f)
            {
                fumegou = true;
                Fumacear(16);
                for (int i = 0; i < 24; i++)
                    faiscas.Soltar(ArteMinijogo.S("Faisca"), new Vector2(XBoca, YBoca), Random.insideUnitCircle * 110f, 0.8f, 60f);
            }
            vapor.Atualizar(dt);
            faiscas.Atualizar(dt);
            yield return null;
        }
        tela.anchoredPosition = centro;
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

    private const float YVareta = 38f;   // pé da vareta de incenso dentro da sala (y a partir de baixo)

    private void Montar(Transform raiz)
    {
        ArteMenu.Veu(raiz, new Color(0f, 0f, 0f, 0.6f));
        ArteMinijogo.Imagem("Painel", tela, ArteMinijogo.S("Alq_Painel"), 16f, 14f);
        ArteMinijogo.Imagem("Placa", tela, ArteMinijogo.S("Alq_Placa"), 130f, 4f);
        ArteMinijogo.Texto("Titulo", tela, receita.nome, 140f, 6f, 200f, 19f, 42f, ArteMenu.OuroTexto, TextAlignmentOptions.Center, true, ArteMenu.ContornoTitulo);

        textoDica = ArteMinijogo.Texto("Dica", tela, "Segure <color=#ECC468>Espaço</color> para avivar a chama e mantenha o marcador na faixa dourada.",
            34f, 29f, 412f, 13f, 27f, ArteMenu.CremeTexto);

        MontarTemperatura();
        MontarSala();
        MontarPureza();
        MontarOrdem();
        MontarIngredientes();

        Button desistir = ArteMenu.Botao("Desistir", tela, "Desistir (perde tudo)", 364f, 233f, 80, Desistir);
        desistir.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private void MontarTemperatura()
    {
        // A escala útil do termômetro fica entre 9 e 141 px do topo da peça (160 de altura).
        Image coluna = ArteMinijogo.Imagem("Temperatura", tela, ArteMinijogo.S("Alq_Termometro"), 34f, 44f);
        faixa = ArteMinijogo.Solta("Faixa", coluna.transform, ArteMinijogo.S("Alq_Faixa"), 17f, 0f);
        marcador = ArteMinijogo.Solta("Marcador", coluna.transform, ArteMinijogo.S("Alq_Marcador"), 17f, 0f);
        ArteMinijogo.Texto("Rotulo", tela, "Temperatura", 25f, 206f, 54f, 12f, 23f, ArteMenu.Dica);
    }

    private void MontarSala()
    {
        sala = ArteMinijogo.Janela("Sala", tela, 82f, 48f, 212f, 142f);
        ArteMinijogo.Imagem("Fundo", sala, ArteMinijogo.S("Alq_Sala"), 0f, 0f);
        luz = ArteMinijogo.Imagem("Luz do fogo", sala, ArteMinijogo.S("Alq_Luz"), 0f, 0f);

        // Incenso na mesinha.
        ArteMinijogo.Imagem("Mesa", sala, ArteMinijogo.S("Alq_Mesa"), 168f, 110f);
        vareta = ArteMinijogo.Imagem("Vareta", sala, ArteMinijogo.S("Alq_Vareta"), 185f, 142f - YVareta - 46f);
        vareta.type = Image.Type.Filled;
        vareta.fillMethod = Image.FillMethod.Vertical;
        vareta.fillOrigin = (int)Image.OriginVertical.Bottom;
        pontaIncenso = ArteMinijogo.Solta("Brasa", sala, ArteMinijogo.S("Alq_Brasa_Incenso"), 186.5f, 80f);
        ArteMinijogo.Imagem("Porta-incenso", sala, ArteMinijogo.S("Alq_Incenso"), 172f, 92f);
        ArteMinijogo.Texto("Rotulo Tempo", sala, "Tempo", 166f, 129f, 42f, 11f, 22f, ArteMenu.CremeTexto);

        palco = ArteMenu.Grupo("Caldeirao", sala);
        palco.anchorMin = palco.anchorMax = palco.pivot = Vector2.zero;   // do tamanho da sala, preso no canto de baixo
        palco.sizeDelta = new Vector2(212f, 142f) * ArteMinijogo.E;
        chamas = new[] { ArteMinijogo.Quadros("Alq_Fogo_0", 4), ArteMinijogo.Quadros("Alq_Fogo_1", 4), ArteMinijogo.Quadros("Alq_Fogo_2", 4) };
        fervura = ArteMinijogo.Quadros("Alq_Liquido", 4);
        ArteMinijogo.Imagem("Fornalha", sala, ArteMinijogo.S("Alq_Fornalha"), 40f, 108f).transform.SetSiblingIndex(palco.GetSiblingIndex());
        fogo = ArteMinijogo.Imagem("Fogo", palco, chamas[0][0], 64f, 82f);
        corpo = ArteMinijogo.Imagem("Corpo", palco, ArteMinijogo.S("Alq_Caldeirao"), 50f, 22f);
        brasa = ArteMinijogo.Imagem("Metal quente", palco, ArteMinijogo.S("Alq_Brasa"), 50f, 22f);
        liquido = ArteMinijogo.Imagem("Liquido", palco, fervura[0], 69f, 36f);
        borda = ArteMinijogo.Imagem("Borda", palco, ArteMinijogo.S("Alq_Borda"), 50f, 22f);

        vapor = new ParticulasUI(ArteMenu.Grupo("Vapor", sala));
        faiscas = new ParticulasUI(ArteMenu.Grupo("Faiscas", sala));
        ArteMinijogo.Imagem("Moldura", tela, ArteMinijogo.S("Alq_Moldura"), 78f, 44f);
    }

    // Barra de pureza com os nomes das qualidades embaixo de cada trecho.
    private void MontarPureza()
    {
        textoPureza = ArteMinijogo.Texto("Rotulo Pureza", tela, "", 82f, 193f, 212f, 12f, 25f, ArteMenu.CremeTexto);
        ArteMinijogo.Imagem("Pureza Fundo", tela, ArteMinijogo.S("Alq_Pureza"), 82f, 205f);
        barraPureza = ArteMinijogo.Imagem("Pureza", tela, ArteMinijogo.S("Alq_Pureza_Cheia"), 82f, 205f);
        barraPureza.type = Image.Type.Filled;
        barraPureza.fillMethod = Image.FillMethod.Horizontal;
        for (int i = 0; i <= LimitesQualidade.Length; i++)
        {
            float de = i == 0 ? 0f : LimitesQualidade[i - 1], ate = i == LimitesQualidade.Length ? 1f : LimitesQualidade[i];
            float x = 85f + 206f * de, larg = 206f * (ate - de);
            if (i > 0) ArteMenu.Bloco("Marca", tela, TemaUI.Ouro, Mathf.Round(x), 207f, 1f, 8f);
            nomesQualidade[i] = ArteMinijogo.Texto("Qualidade " + i, tela, NomesQualidade[i], x - 2f, 217f, larg + 4f, 10f, 20f, ArteMenu.Apagado);
        }
    }

    // Coluna com a ordem da receita: o passo atual fica dourado e o feito, verde com o visto.
    private void MontarOrdem()
    {
        ArteMinijogo.Texto("Rotulo Ordem", tela, "Ordem da receita", 308f, 45f, 136f, 14f, 30f, ArteMenu.OuroTexto);

        passos = new Image[receita.ordem.Length];
        iconesPassos = new Image[receita.ordem.Length];
        float vao = passos.Length > 1 ? Mathf.Min(29f, Mathf.Floor(140f / (passos.Length - 1))) : 29f;   // receitas compridas (6 passos) ficam mais juntas
        for (int i = 0; i < passos.Length; i++)
        {
            ItemData item = receita.ordem[i];
            Image passo = ArteMinijogo.Imagem("Passo " + (i + 1), tela, ArteMinijogo.S(i == 0 ? "Alq_Passo_Atual" : "Alq_Passo_Espera"), 308f, 62f + i * vao);
            passos[i] = passo;

            iconesPassos[i] = ArteMinijogo.Solta("Icone", passo.transform, item.icon, 13f, 13f);
            iconesPassos[i].preserveAspect = true;
            iconesPassos[i].rectTransform.sizeDelta = new Vector2(16f, 16f) * ArteMinijogo.E;
            ArteMinijogo.Texto("Nome", passo.transform, $"{i + 1}. {Idioma.T(item.itemName)}", 27f, 6f, 90f, 14f, 25f, ArteMenu.CremeTexto, TextAlignmentOptions.MidlineLeft);
        }

        // Teclas, se sobrar espaço embaixo da receita.
        if (passos.Length > 4) return;
        float y = 62f + passos.Length * vao + 5f;
        ArteMinijogo.Imagem("Tecla", tela, ArteMinijogo.S("Tecla_Larga"), 310f, y);
        ArteMinijogo.Texto("Espaco", tela, "Espaço", 310f, y - 0.5f, 36f, 12f, 24f, ArteMenu.TextoTecla, TextAlignmentOptions.Center, false);
        ArteMinijogo.Texto("Legenda Espaco", tela, "aviva a chama", 350f, y, 94f, 13f, 24f, ArteMenu.CremeTexto, TextAlignmentOptions.MidlineLeft);
        ArteMenu.Imagem("Tecla 1", tela, "Tecla14", 310f, y + 17f);
        ArteMinijogo.Texto("Letra 1", tela, "1", 310f, y + 16.5f, 14f, 12f, 24f, ArteMenu.TextoTecla, TextAlignmentOptions.Center, false);
        ArteMenu.Imagem("Tecla 2", tela, "Tecla14", 327f, y + 17f);
        ArteMinijogo.Texto("Letra 2", tela, "2", 327f, y + 16.5f, 14f, 12f, 24f, ArteMenu.TextoTecla, TextAlignmentOptions.Center, false);
        ArteMinijogo.Texto("Legenda 1", tela, "joga o ingrediente", 350f, y + 17f, 94f, 13f, 24f, ArteMenu.CremeTexto, TextAlignmentOptions.MidlineLeft);
    }

    // Uma bandeja por ingrediente diferente, com a tecla de atalho, o desenho e o nome.
    private void MontarIngredientes()
    {
        foreach (ItemData item in receita.ordem)
        {
            if (!ingredientes.Contains(item)) ingredientes.Add(item);
        }

        const float area = 320f, vao = 4f;
        float largura = Mathf.Min(150f, Mathf.Floor((area - vao * (ingredientes.Count - 1)) / ingredientes.Count));
        for (int i = 0; i < ingredientes.Count; i++)
        {
            ItemData item = ingredientes[i];
            Image img = ArteMinijogo.Imagem("Ingrediente " + item.itemName, tela, Fatiada("Alq_Bandeja"), 34f + i * (largura + vao), 229f);
            img.rectTransform.sizeDelta = new Vector2(largura, 24f) * ArteMinijogo.E;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1f / ArteMinijogo.E;
            img.raycastTarget = true;
            bandejas.Add(img.rectTransform);

            var botao = img.gameObject.AddComponent<Button>();
            botao.targetGraphic = img;
            botao.transition = Selectable.Transition.SpriteSwap;
            Sprite foco = Fatiada("Alq_Bandeja_Foco");
            botao.spriteState = new SpriteState { highlightedSprite = foco, pressedSprite = foco };
            botao.navigation = new Navigation { mode = Navigation.Mode.None };
            botao.onClick.AddListener(() => Adicionar(item));

            ArteMenu.Imagem("Tecla", img.transform, "Tecla14", 6f, 6f);
            ArteMinijogo.Texto("Numero", img.transform, (i + 1).ToString(), 6f, 5.5f, 14f, 12f, 24f, ArteMenu.TextoTecla, TextAlignmentOptions.Center, false);
            Image icone = ArteMinijogo.Solta("Icone", img.transform, item.icon, 31f, 12f);
            icone.preserveAspect = true;
            icone.rectTransform.sizeDelta = new Vector2(16f, 16f) * ArteMinijogo.E;
            ArteMinijogo.Texto("Nome", img.transform, item.itemName, 42f, 4f, largura - 48f, 15f, 25f, ArteMenu.CremeTexto, TextAlignmentOptions.MidlineLeft);
        }
    }

    // A bandeja estica: só o miolo cresce, as bordas de 5 px ficam inteiras.
    private static readonly Dictionary<string, Sprite> fatiadas = new Dictionary<string, Sprite>();

    private static Sprite Fatiada(string nome)
    {
        if (fatiadas.TryGetValue(nome, out Sprite s) && s != null) return s;
        Sprite peca = ArteMinijogo.S(nome);
        if (peca == null) return null;
        s = Sprite.Create(peca.texture, new Rect(0, 0, peca.texture.width, peca.texture.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(5, 5, 5, 7));
        fatiadas[nome] = s;
        return s;
    }
}
