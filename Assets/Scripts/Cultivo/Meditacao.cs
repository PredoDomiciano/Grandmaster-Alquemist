using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using TMPro;

// Meditação: com M o personagem para, fica envolto na aura do reino e vai
// juntando Qi de cultivo (Cultivo.AdicionarQi). Enquanto medita também
// recupera o Qi de uso (a barra azul do HUD).
//
// Desenho (17/12): a personagem senta em lótus (pose de cada skin em Resources/Cultivo/<pasta>/Medita_0 e 1), flutua
// sobre uma flor de luz e a formação de oito trigramas gira no chão; o Qi chega na forma de cada reino (folhas, gotas,
// fios, lascas, estrelas). Arte: Docs/Cultivo/gerador/meditacao.js.
// Respiração: o anel do painel se fecha a cada 4 s; apertar Espaço na hora certa soma harmonia (+10% de Qi cada, até
// +50%). É opcional: sem apertar nada, a meditação rende o de sempre.
//
// Para de meditar ao apertar M de novo, ao tentar andar, ao levar dano,
// ao morrer ou ao pausar. Adicionado sozinho ao jogador pelo Cultivo.
[RequireComponent(typeof(Player))]
public class Meditacao : MonoBehaviour
{
    private const int TotalFaiscas = 18;
    private const float FaiscasPorSegundo = 8f;
    private const float RecuperarQiPorSegundo = 6f;
    private const float Ciclo = 4f;               // uma respiração
    private const float FolgaRespiro = 0.25f;
    private const int HarmoniaMaxima = 5;
    private const float BonusHarmonia = 0.10f;

    private Player player;
    private PlayerHealth vida;

    private Transform raizVisual, corpoVisual;
    private SpriteRenderer aura, formacao, florTras, florFrente, coluna, onda;
    private Light2D luz;
    private readonly SpriteRenderer[] faiscas = new SpriteRenderer[TotalFaiscas];
    private readonly float[] anguloFaisca = new float[TotalFaiscas];
    private readonly float[] vidaFaisca = new float[TotalFaiscas];
    private Sprite[] giro, flor, florF, abrir, sentada;
    private Vector3 centroCorpo;
    private Animator animador;

    private float intensidade;     // 0..1, sobe ao começar e desce ao parar
    private float acumuladoQi;     // frações do Qi de uso (que é inteiro)
    private float proximaFaisca;
    private float flash;           // brilho extra logo após um avanço
    private float avanco = -1f;    // coluna de luz e onda do avanço

    // Painel da respiração
    private Canvas painel;
    private AnelPixel anelRespiro, anelAlvo;
    private TextMeshProUGUI textoHarmonia, textoRende;
    private float respiro;         // tempo dentro do ciclo; o anel fecha no fim
    private int harmonia;
    private bool respirou;
    private float brilhoRespiro;
    private Color corRespiro;

    // Testes: respira sozinha na hora certa.
    public static bool RespirarSozinha;
    public int Harmonia => harmonia;
    public float Rendimento => 1f + harmonia * BonusHarmonia;

    public bool Meditando { get; private set; }

    private void Awake()
    {
        player = GetComponent<Player>();
        vida = GetComponent<PlayerHealth>();
        animador = GetComponent<Animator>();
    }

    private void Start()
    {
        CriarVisual();
    }

    private void OnEnable()
    {
        Cultivo.OnMudou += AoMudar;
    }

    private void OnDisable()
    {
        Cultivo.OnMudou -= AoMudar;
        if (Meditando) Parar();
    }

    private void AoMudar(bool avancou)
    {
        if (avancou) { flash = 1f; avanco = 0f; }
    }

    private void Update()
    {
        LerEntrada();

        if (Meditando)
        {
            // Algo tirou o personagem da meditação (dano chama EndAction).
            if (!player.IsBusy || player.IsDead || (vida != null && vida.IsDead) || Pausado())
            {
                Parar();
            }
            else
            {
                Respirar();
                Cultivo.AdicionarQi(Cultivo.TaxaMeditacao(vida) * Rendimento * Time.deltaTime);
                Cultivo.RegistrarMeditacao(Time.deltaTime);
                RecuperarQiDeUso();
            }
        }

        AtualizarVisual();
        AtualizarPainel();
    }

    private void LerEntrada()
    {
        Keyboard teclado = Keyboard.current;
        if (teclado == null || Time.timeScale == 0f) return;

        if (teclado.mKey.wasPressedThisFrame)
        {
            if (Meditando) Parar();
            else Comecar();
            return;
        }

        if (Meditando && TentouAndar(teclado)) Parar();
    }

    private static bool TentouAndar(Keyboard t) =>
        t.wKey.wasPressedThisFrame || t.aKey.wasPressedThisFrame ||
        t.sKey.wasPressedThisFrame || t.dKey.wasPressedThisFrame ||
        t.upArrowKey.wasPressedThisFrame || t.downArrowKey.wasPressedThisFrame ||
        t.leftArrowKey.wasPressedThisFrame || t.rightArrowKey.wasPressedThisFrame;

    private static bool Pausado() =>
        GamePauseManager.Instance != null && GamePauseManager.Instance.IsPaused;

    private void Comecar()
    {
        if (!Cultivo.Cultivador)
        {
            AvisoTela.Mostrar("Você ainda não sabe cultivar",
                "Procure um Tomo de Cultivo com os inimigos da masmorra.", TemaUI.CremeApagado, 2.6f);
            return;
        }

        // Na barreira com o guardião vencido, o M abre o rompimento.
        if (Cultivo.ProntoParaRomper)
        {
            JanelaRompimento.Abrir();
            return;
        }

        if (!player.TryBeginAction()) return;
        Meditando = true;
        acumuladoQi = 0f;
        respiro = 0f;
        harmonia = 0;
        respirou = false;
        sentada = new[] { Pose(0), Pose(1) };
        if (sentada[0] != null && animador != null) animador.enabled = false;   // como na pesca: a pose é posta à mão

        if (Cultivo.NoMaximo)
        {
            AvisoTela.Mostrar("Meditação", "Você está no auge. Medite para recuperar o Qi.", Cultivo.CorReino, 2f);
        }
    }

    private void Parar()
    {
        Meditando = false;
        if (animador != null && !animador.enabled) animador.enabled = true;
        if (corpoVisual != null) corpoVisual.localPosition = centroCorpo;
        if (painel != null) painel.gameObject.SetActive(false);
        if (player.IsBusy && !player.IsDead) player.EndAction();
    }

    private static Sprite Pose(int quadro) =>
        Resources.Load<Sprite>("Cultivo/" + SkinJogador.PastaPoses(EstadoMundo.Atual != null ? EstadoMundo.Atual.skin : null) + "/Medita_" + quadro);

    // Espaço quando o anel se fecha: harmonia +1. Fora de hora, ou deixar passar depois de ter começado, perde 1.
    private void Respirar()
    {
        float antes = respiro;
        respiro += Time.deltaTime;
        bool apertou = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if (RespirarSozinha && antes < Ciclo && respiro >= Ciclo) apertou = true;

        if (apertou && !respirou)
        {
            respirou = true;
            bool certo = Mathf.Abs(respiro - Ciclo) <= FolgaRespiro;
            harmonia = Mathf.Clamp(harmonia + (certo ? 1 : -1), 0, HarmoniaMaxima);
            brilhoRespiro = 1f;
            corRespiro = certo ? ArteMenu.OuroTexto : TemaUI.VermelhoAviso;
            if (certo) flash = Mathf.Max(flash, 0.35f);
        }
        if (respiro < Ciclo + FolgaRespiro) return;
        if (!respirou) harmonia = Mathf.Max(0, harmonia - 1);
        respiro -= Ciclo;
        respirou = false;
    }

    private void RecuperarQiDeUso()
    {
        if (vida == null) return;
        acumuladoQi += RecuperarQiPorSegundo * Time.deltaTime;
        int inteiro = Mathf.FloorToInt(acumuladoQi);
        if (inteiro > 0)
        {
            acumuladoQi -= inteiro;
            vida.RestoreQi(inteiro);
        }
    }

    // ------------------------------------------------------------------
    // Desenho no mapa
    // ------------------------------------------------------------------

    private static Sprite[] Tira(string nome, int n)
    {
        var q = new Sprite[n];
        var tira = Resources.Load<Sprite>("Cultivo/" + nome);
        if (tira == null) return q;
        int larg = tira.texture.width / n;
        for (int i = 0; i < n; i++)
            q[i] = Sprite.Create(tira.texture, new Rect(i * larg, 0, larg, tira.texture.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
        return q;
    }

    private void CriarVisual()
    {
        // O OrdemPelosPes desenha o personagem numa cópia ("Visual") dentro
        // de um SortingGroup nos pés. Os efeitos entram no mesmo grupo para
        // serem ordenados junto com o corpo (atrás e na frente dele).
        SpriteRenderer corpo = null;
        corpoVisual = transform.Find("Ordem pelos pes/Visual");
        if (corpoVisual != null) corpo = corpoVisual.GetComponent<SpriteRenderer>();
        if (corpo == null) corpo = GetComponentInChildren<SpriteRenderer>();

        raizVisual = new GameObject("Aura de Cultivo").transform;
        raizVisual.SetParent(corpoVisual != null ? corpoVisual.parent : transform, false);
        // Dentro do grupo dos pés, o centro do corpo fica ~1 unidade acima.
        centroCorpo = corpoVisual != null ? corpoVisual.localPosition : Vector3.zero;

        int camada = corpo != null ? corpo.sortingLayerID : 0;
        int ordem = corpo != null ? corpo.sortingOrder : 0;

        giro = Tira("Formacao", 8);
        flor = Tira("Flor_Tras", 4);
        florF = Tira("Flor_Frente", 4);
        abrir = Tira("Onda", 6);

        formacao = NovoSprite("Formacao", giro[0], camada, ordem - 5);
        onda = NovoSprite("Onda", abrir[0], camada, ordem - 4);
        aura = NovoSprite("Brilho", Resources.Load<Sprite>("Cultivo/Brilho"), camada, ordem - 3);
        florTras = NovoSprite("Flor tras", flor[0], camada, ordem - 2);
        florFrente = NovoSprite("Flor frente", florF[0], camada, ordem + 1);
        coluna = NovoSprite("Coluna", Resources.Load<Sprite>("Cultivo/Coluna"), camada, ordem - 1);
        for (int i = 0; i < TotalFaiscas; i++)
        {
            faiscas[i] = NovoSprite("Qi " + i, null, camada, ordem + 2);
            faiscas[i].enabled = false;
        }

        luz = new GameObject("Luz").AddComponent<Light2D>();
        luz.transform.SetParent(raizVisual, false);
        luz.transform.localPosition = centroCorpo;
        luz.lightType = Light2D.LightType.Point;
        luz.pointLightInnerRadius = 0.4f;
        luz.pointLightOuterRadius = 3.4f;
        luz.intensity = 0f;
        luz.enabled = false;
    }

    private SpriteRenderer NovoSprite(string nome, Sprite sprite, int camada, int ordem)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(raizVisual, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = camada;
        sr.sortingOrder = ordem;
        sr.color = Color.clear;
        return sr;
    }

    private static float Grade(float v) => Mathf.Round(v * 16f) / 16f;   // 16 pixels por unidade
    private static Color Com(Color c, float a) => new Color(c.r, c.g, c.b, Mathf.Clamp01(a));

    private void AtualizarVisual()
    {
        if (raizVisual == null) return;

        intensidade = Mathf.MoveTowards(intensidade, Meditando ? 1f : 0f, Time.deltaTime * 2f);
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 0.8f);

        Color cor = Cultivo.CorReino, clara = Color.Lerp(cor, Color.white, 0.5f);
        float sopro = 0.5f - 0.5f * Mathf.Cos(respiro / Ciclo * Mathf.PI * 2f);   // 0 vazio, 1 cheio
        float forca = Mathf.Max(intensidade, flash), vibra = harmonia / (float)HarmoniaMaxima;

        // Corpo sentado, subindo um pouco do chão e balançando com a respiração.
        float altura = Grade(intensidade * (0.28f + 0.12f * vibra) + 0.09f * sopro * intensidade);
        if (Meditando)
        {
            if (sentada[0] != null && player.Corpo != null)
            {
                player.Corpo.sprite = sentada[sopro > 0.5f && sentada[1] != null ? 1 : 0];
                player.Corpo.flipX = false;
            }
            if (corpoVisual != null) corpoVisual.localPosition = centroCorpo + new Vector3(0f, altura, 0f);
        }

        formacao.sprite = giro[(int)(Time.time * (6f + 8f * vibra)) % giro.Length];
        formacao.color = Com(Color.Lerp(cor, Color.white, 0.25f + flash * 0.5f), forca * (0.55f + 0.25f * sopro + 0.2f * vibra));

        int petalas = Mathf.Clamp(Mathf.FloorToInt(intensidade * 3.99f), 0, 3);
        var florPos = new Vector3(0f, altura + 0.18f, 0f);
        florTras.sprite = flor[petalas];
        florFrente.sprite = florF[petalas];
        florTras.transform.localPosition = florPos + new Vector3(0f, 0.16f, 0f);
        florFrente.transform.localPosition = florPos;
        florTras.color = Com(clara, intensidade * 0.75f);
        florFrente.color = Com(clara, intensidade * 0.85f);

        aura.transform.localPosition = centroCorpo + new Vector3(0f, altura - 0.2f, 0f);
        aura.color = Com(cor, forca * (0.65f + 0.35f * sopro) + flash * 0.4f);

        luz.enabled = forca > 0.01f;
        luz.color = cor;
        luz.intensity = forca * (0.5f + 0.25f * sopro + 0.25f * vibra) + flash * 0.6f;

        // Avanço de camada: a coluna de luz desce e a onda corre pelo chão.
        if (avanco >= 0f)
        {
            avanco += Time.deltaTime;
            int q = Mathf.FloorToInt(avanco / 0.09f);
            onda.sprite = abrir[Mathf.Min(q, abrir.Length - 1)];
            onda.color = q < abrir.Length ? Com(clara, 1f) : Color.clear;
            coluna.transform.localPosition = new Vector3(0f, 3.3f, 0f);
            coluna.color = Com(clara, Mathf.Clamp01(avanco / 0.12f) * Mathf.Clamp01((1.3f - avanco) / 0.7f));
            if (avanco > 1.3f) { avanco = -1f; onda.color = coluna.color = Color.clear; }
        }

        AtualizarFaiscas(cor, altura);
    }

    // O Qi do ambiente vindo para o corpo, no jeito de cada reino.
    private void AtualizarFaiscas(Color cor, float altura)
    {
        int reino = Mathf.Clamp(Cultivo.Reino, 1, 5);
        if (Meditando && Time.time >= proximaFaisca)
        {
            proximaFaisca = Time.time + 1f / (FaiscasPorSegundo * (1f + harmonia * 0.16f));
            for (int i = 0; i < TotalFaiscas; i++)
            {
                if (faiscas[i].enabled) continue;
                anguloFaisca[i] = Random.value * Mathf.PI * 2f;
                vidaFaisca[i] = 0f;
                faiscas[i].sprite = Resources.Load<Sprite>("Cultivo/Parte_" + reino);
                faiscas[i].enabled = true;
                break;
            }
        }

        Vector3 meio = centroCorpo + new Vector3(0f, altura - 0.35f, 0f);
        for (int i = 0; i < TotalFaiscas; i++)
        {
            if (!faiscas[i].enabled) continue;
            vidaFaisca[i] += Time.deltaTime / 1.9f;
            float t = vidaFaisca[i];
            if (t >= 1f) { faiscas[i].enabled = false; continue; }

            float a = anguloFaisca[i], resta = 1f - t * t;
            Vector3 p;
            switch (reino)
            {
                case 2:   // gotas de sangue brotam da formação e sobem
                    p = new Vector3(Mathf.Cos(a) * (0.5f + 1.2f * resta), Mathf.Sin(a) * 0.55f * resta + t * 1.5f, 0f);
                    break;
                case 3:   // fios dourados dão voltas no corpo
                    a += t * 7f;
                    p = new Vector3(Mathf.Cos(a) * (0.35f + 1.1f * resta), 0.25f + t * 1.1f + Mathf.Sin(a) * 0.35f * resta, 0f);
                    break;
                case 4:   // lascas de osso orbitam e se encaixam de repente
                    a += t * 2.2f;
                    float orbita = t < 0.7f ? 1.5f : 1.5f * (1f - (t - 0.7f) / 0.3f);
                    p = new Vector3(Mathf.Cos(a) * orbita, 0.75f + Mathf.Sin(a) * 0.5f * orbita, 0f);
                    break;
                case 5:   // estrelas descem do céu
                    p = new Vector3(Mathf.Cos(a) * 1.7f * resta, 0.75f + (1.2f + Mathf.Abs(Mathf.Sin(a)) * 1.4f) * resta, 0f);
                    break;
                default:  // folhas de Qi em espiral
                    a += t * 4.5f;
                    p = new Vector3(Mathf.Cos(a) * 1.6f * resta, 0.6f + Mathf.Sin(a) * 0.7f * resta, 0f);
                    break;
            }
            p += new Vector3(0f, meio.y - 0.7f, 0f);
            faiscas[i].transform.localPosition = new Vector3(Grade(p.x), Grade(p.y), 0f);
            faiscas[i].flipX = Mathf.Cos(a) < 0f;
            faiscas[i].color = Com(Color.Lerp(cor, Color.white, 0.25f + 0.5f * t), Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 1.6f) * (Meditando ? 1f : intensidade));
        }
    }

    // ------------------------------------------------------------------
    // Painel da respiração (embaixo, acima da barra de itens)
    // ------------------------------------------------------------------

    private void AtualizarPainel()
    {
        if (!Meditando)
        {
            if (painel != null && painel.gameObject.activeSelf) painel.gameObject.SetActive(false);
            return;
        }
        if (painel == null) CriarPainel();
        if (!painel.gameObject.activeSelf) painel.gameObject.SetActive(true);

        brilhoRespiro = Mathf.MoveTowards(brilhoRespiro, 0f, Time.deltaTime * 2.5f);
        Color cor = Color.Lerp(Cultivo.CorReino, Color.white, 0.3f);
        float falta = Mathf.Clamp01(1f - respiro / Ciclo);
        anelRespiro.Definir(5f + 8f * falta, 2f);
        anelRespiro.color = Com(cor, respirou && respiro < Ciclo ? 0.25f : 1f);
        anelAlvo.Definir(5f, 2f + 2f * Mathf.Round(brilhoRespiro));
        anelAlvo.color = Color.Lerp(ArteMenu.OuroTexto, corRespiro, brilhoRespiro);

        textoHarmonia.text = harmonia > 0 ? $"Harmonia +{Mathf.RoundToInt(harmonia * BonusHarmonia * 100f)}%" : "Respire com o anel";
        textoHarmonia.color = harmonia > 0 ? ArteMenu.OuroTexto : ArteMenu.CremeTexto;
        textoRende.text = Cultivo.NoMaximo ? "Recuperando o Qi" : $"{Cultivo.TaxaMeditacao(vida) * Rendimento:0.0} Qi por segundo";
    }

    private void CriarPainel()
    {
        RectTransform tela = ArteMenu.CriarTela("Respiracao", 60, out painel);
        Image placa = ArteMinijogo.Imagem("Placa", tela, ArteMinijogo.S("Alq_Passo_Espera"), 172f, 196f);
        RectTransform rt = placa.rectTransform;
        anelRespiro = AnelPixel.Criar("Anel", rt, 13f, 13f, Color.white);
        anelAlvo = AnelPixel.Criar("Alvo", rt, 13f, 13f, ArteMenu.OuroTexto);
        textoHarmonia = ArteMinijogo.Texto("Harmonia", rt, "", 28f, 2f, 66f, 12f, 23f, ArteMenu.CremeTexto, TextAlignmentOptions.MidlineLeft);
        textoRende = ArteMinijogo.Texto("Rende", rt, "", 28f, 12.5f, 66f, 11f, 20f, ArteMenu.Dica, TextAlignmentOptions.MidlineLeft);
        ArteMinijogo.Imagem("Tecla", rt, ArteMinijogo.S("Tecla_Larga"), 96f, 7f);
        ArteMinijogo.Texto("Espaco", rt, "Espaço", 96f, 6.5f, 36f, 12f, 24f, ArteMenu.TextoTecla, TextAlignmentOptions.Center, false);
    }

    private void OnDestroy()
    {
        if (painel != null) Destroy(painel.gameObject);
    }
}
