using UnityEngine;
using UnityEngine.InputSystem;

// Meditação: com M o personagem para, fica envolto na aura do reino e vai
// juntando Qi de cultivo (Cultivo.AdicionarQi). Enquanto medita também
// recupera o Qi de uso (a barra azul do HUD).
//
// Para de meditar ao apertar M de novo, ao tentar andar, ao levar dano,
// ao morrer ou ao pausar. Adicionado sozinho ao jogador pelo Cultivo.
[RequireComponent(typeof(Player))]
public class Meditacao : MonoBehaviour
{
    private const int TotalFaiscas = 14;
    private const float FaiscasPorSegundo = 9f;
    private const float RecuperarQiPorSegundo = 6f;

    private Player player;
    private PlayerHealth vida;

    private Transform raizVisual;
    private SpriteRenderer aura;
    private SpriteRenderer anel;
    private readonly SpriteRenderer[] faiscas = new SpriteRenderer[TotalFaiscas];
    private readonly Vector3[] origemFaisca = new Vector3[TotalFaiscas];
    private readonly float[] vidaFaisca = new float[TotalFaiscas];
    private Vector3 centroCorpo;

    private float intensidade;     // 0..1, sobe ao começar e desce ao parar
    private float acumuladoQi;     // frações do Qi de uso (que é inteiro)
    private float proximaFaisca;
    private float flash;           // brilho extra logo após um avanço

    public bool Meditando { get; private set; }

    private void Awake()
    {
        player = GetComponent<Player>();
        vida = GetComponent<PlayerHealth>();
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
        if (avancou) flash = 1f;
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
                Cultivo.AdicionarQi(Cultivo.TaxaMeditacao(vida) * Time.deltaTime);
                Cultivo.RegistrarMeditacao(Time.deltaTime);
                RecuperarQiDeUso();
            }
        }

        AtualizarVisual();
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

        if (Cultivo.NoMaximo)
        {
            AvisoTela.Mostrar("Meditação", "Você está no auge. Medite para recuperar o Qi.", Cultivo.CorReino, 2f);
        }
    }

    private void Parar()
    {
        Meditando = false;
        if (player.IsBusy && !player.IsDead) player.EndAction();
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
    // Aura e faíscas de Qi
    // ------------------------------------------------------------------

    private void CriarVisual()
    {
        // O OrdemPelosPes desenha o personagem numa cópia ("Visual") dentro
        // de um SortingGroup nos pés. A aura entra no mesmo grupo para ser
        // ordenada junto com o corpo (atrás dele) e as faíscas na frente.
        SpriteRenderer corpo = null;
        Transform visual = transform.Find("Ordem pelos pes/Visual");
        if (visual != null) corpo = visual.GetComponent<SpriteRenderer>();
        if (corpo == null) corpo = GetComponentInChildren<SpriteRenderer>();

        raizVisual = new GameObject("Aura de Cultivo").transform;
        raizVisual.SetParent(visual != null ? visual.parent : transform, false);
        // Dentro do grupo dos pés, o centro do corpo fica ~1 unidade acima.
        centroCorpo = visual != null ? visual.localPosition : Vector3.zero;
        Vector3 pes = visual != null ? Vector3.zero : new Vector3(0f, -1.05f, 0f);

        int camada = corpo != null ? corpo.sortingLayerID : 0;
        int ordem = corpo != null ? corpo.sortingOrder : 0;

        anel = NovoSprite("Anel", ArteCultivo.Anel, camada, ordem - 2);
        anel.transform.localPosition = pes;
        aura = NovoSprite("Brilho", ArteCultivo.Aura, camada, ordem - 1);
        aura.transform.localPosition = centroCorpo;

        for (int i = 0; i < TotalFaiscas; i++)
        {
            faiscas[i] = NovoSprite("Faisca " + i, ArteCultivo.Faisca, camada, ordem + 1);
            faiscas[i].enabled = false;
        }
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

    private void AtualizarVisual()
    {
        if (raizVisual == null) return;

        intensidade = Mathf.MoveTowards(intensidade, Meditando ? 1f : 0f, Time.deltaTime * 2.5f);
        flash = Mathf.MoveTowards(flash, 0f, Time.deltaTime * 0.8f);

        Color cor = Cultivo.CorReino;
        float pulso = Mathf.Sin(Time.time * 3f);
        float forca = Mathf.Max(intensidade, flash);

        aura.transform.localScale = Vector3.one * (1.9f + 0.12f * pulso + 1.2f * flash);
        aura.color = new Color(cor.r, cor.g, cor.b, forca * (0.75f + 0.25f * pulso));

        anel.transform.localScale = Vector3.one * (1f + 0.06f * pulso + 1.5f * flash);
        anel.color = new Color(cor.r, cor.g, cor.b, forca * 0.85f);

        AtualizarFaiscas(cor);
    }

    private void AtualizarFaiscas(Color cor)
    {
        // Nascem em volta do corpo e sobem se juntando ao centro: o Qi do
        // ambiente sendo absorvido.
        if (Meditando && Time.time >= proximaFaisca)
        {
            proximaFaisca = Time.time + 1f / FaiscasPorSegundo;
            for (int i = 0; i < TotalFaiscas; i++)
            {
                if (faiscas[i].enabled) continue;
                Vector2 r = Random.insideUnitCircle.normalized * Random.Range(0.8f, 1.3f);
                origemFaisca[i] = centroCorpo + new Vector3(r.x, r.y * 0.6f - 0.7f, 0f);
                vidaFaisca[i] = 0f;
                faiscas[i].enabled = true;
                break;
            }
        }

        for (int i = 0; i < TotalFaiscas; i++)
        {
            if (!faiscas[i].enabled) continue;
            vidaFaisca[i] += Time.deltaTime / 1.1f;
            float t = vidaFaisca[i];
            if (t >= 1f)
            {
                faiscas[i].enabled = false;
                continue;
            }
            Vector3 alvo = centroCorpo + new Vector3(0f, 0.2f, 0f);
            Vector3 p = Vector3.Lerp(origemFaisca[i], alvo, t * t);
            // Arredonda para a grade de pixels (16 por unidade).
            p.x = Mathf.Round(p.x * 16f) / 16f;
            p.y = Mathf.Round(p.y * 16f) / 16f;
            faiscas[i].transform.localPosition = p;
            float a = Mathf.Sin(t * Mathf.PI);
            faiscas[i].color = Color.Lerp(cor, Color.white, 0.35f) * new Color(1f, 1f, 1f, a);
        }
    }
}
