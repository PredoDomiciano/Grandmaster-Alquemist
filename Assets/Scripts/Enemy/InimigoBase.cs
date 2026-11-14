using System.Collections;
using UnityEngine;

// Base dos inimigos da masmorra (Javali, Morcego, Pangolim). Cuida do que é
// igual em todos e deixa para cada um só o comportamento (Pensar):
//  - animação por quadros (Tocar), desenhada virada para a direita;
//  - movimento pelo Rigidbody (VelocidadeDesejada) + recuo ao levar golpe;
//  - piscar vermelho ao levar dano, tombar e sumir ao morrer;
//  - achar o jogador e causar dano nele (AcertarJogador).
// A vida fica no EnemyHealth (o mesmo que a espada do jogador procura).
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(EnemyHealth))]
public abstract class InimigoBase : MonoBehaviour
{
    [Header("Combate")]
    public int dano = 10;
    public float raioDeteccao = 6f;
    [Tooltip("0 = recua normal ao levar golpe; 1 = não recua.")]
    [Range(0f, 1f)] public float resistenciaRecuo;

    [Header("Drops (o GerenciadorMasmorra sorteia ao morrer)")]
    public ItemData nucleo;
    [Range(0f, 1f)] public float chanceNucleo;
    public ItemData cristal;
    [Range(0f, 1f)] public float chanceCristal;
    [Tooltip("Material próprio do bicho (ex.: Essência de Sangue do slime).")]
    public ItemData extra;
    [Range(0f, 1f)] public float chanceExtra;

    [Header("Visual")]
    [Tooltip("Cor normal do desenho (guardiões genéricos são tingidos).")]
    public Color corBase = Color.white;
    public SpriteRenderer visual;

    protected Rigidbody2D rb;
    protected EnemyHealth vida;
    protected Transform jogador;
    protected PlayerHealth vidaJogador;

    // Velocidade que o comportamento quer neste quadro (unidades/s).
    protected Vector2 VelocidadeDesejada;

    private Sprite[] animacao;
    private float fps = 8f;
    private bool emLoop = true;
    private float tempoAnimacao;
    private float piscar;
    protected Vector2 recuo;
    private float proximoAcerto;

    protected bool Morrendo { get; private set; }
    protected bool AnimacaoTerminou => animacao != null && !emLoop && tempoAnimacao * fps >= animacao.Length;

    // Centro do corpo do jogador (o pivô dele fica no meio do corpo).
    protected Vector2 PosicaoJogador => jogador != null ? (Vector2)jogador.position + new Vector2(0f, -0.5f) : (Vector2)transform.position;
    protected float DistanciaJogador => Vector2.Distance(transform.position, PosicaoJogador);
    protected Vector2 DirecaoJogador => (PosicaoJogador - (Vector2)transform.position).normalized;
    protected bool JogadorVivo => vidaJogador != null && !vidaJogador.IsDead;

    // ------------------------------------------------------------------
    // Efeitos das técnicas das escolas (Escolas/TecnicasJogador)
    // ------------------------------------------------------------------

    private float tontoAte, lentoAte, fatorLento = 1f;
    public bool Chefe => GetComponent<ChefeMasmorra>() != null;

    // Empurrão (chute, onda): o recuo soma, menos em quem resiste.
    public void Empurrar(Vector2 velocidade)
    {
        recuo += velocidade * (1f - resistenciaRecuo);
    }

    // Tonto: para de pensar (não começa ataque novo nem anda). Chefe fica a metade do tempo.
    public void Atordoar(float segundos)
    {
        if (Chefe) segundos *= 0.5f;
        tontoAte = Mathf.Max(tontoAte, Time.time + segundos);
    }

    // Lento (fator 0,5 = metade). Fator 0 = preso no lugar (raízes); chefe preso só fica lento.
    public void Lentidao(float fator, float segundos)
    {
        if (Chefe && fator < 0.4f) fator = 0.4f;
        fatorLento = Time.time < lentoAte ? Mathf.Min(fatorLento, fator) : fator;
        lentoAte = Mathf.Max(lentoAte, Time.time + segundos);
    }

    // Usado pela masmorra: andares mais fundos e chefes batem mais forte.
    public void MultiplicarDano(float fator)
    {
        dano = Mathf.Max(1, Mathf.RoundToInt(dano * fator));
    }

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        vida = GetComponent<EnemyHealth>();
        if (visual == null) visual = GetComponentInChildren<SpriteRenderer>();
        vida.OnFerido += AoSerFerido;
        vida.OnMorreu += AoMorrer;
    }

    protected virtual void OnDestroy()
    {
        if (vida != null)
        {
            vida.OnFerido -= AoSerFerido;
            vida.OnMorreu -= AoMorrer;
        }
    }

    protected virtual void Update()
    {
        if (Morrendo) return;

        if (jogador == null)
        {
            GameObject go = GameObject.FindGameObjectWithTag("Player");
            if (go != null)
            {
                jogador = go.transform;
                vidaJogador = go.GetComponent<PlayerHealth>();
            }
        }

        // Tonto (Palma da Montanha) ou preso (raízes): não pensa nem anda.
        if (Time.time < tontoAte || (Time.time < lentoAte && fatorLento <= 0f)) VelocidadeDesejada = Vector2.zero;
        else Pensar();
        Animar();

        piscar -= Time.deltaTime;
        visual.color = piscar > 0f ? new Color(1f, 0.45f, 0.45f) : corBase;
        AtualizarBarraVida();
    }

    // ------------------------------------------------------------------
    // Barrinha de vida (só nos comuns; o chefe tem a barra grande no topo)
    // ------------------------------------------------------------------

    private const float LarguraBarra = 1.1f;
    private Transform barraVida;
    private Transform preenchimentoBarra;
    private float mostrarBarraAte;

    private void AtualizarBarraVida()
    {
        if (barraVida == null) return;
        bool visivel = Time.time < mostrarBarraAte;
        barraVida.gameObject.SetActive(visivel);
        if (!visivel) return;
        float fracao = vida.MaxHealth > 0 ? Mathf.Clamp01((float)vida.CurrentHealth / vida.MaxHealth) : 0f;
        preenchimentoBarra.localScale = new Vector3(LarguraBarra * fracao / 0.25f, 0.4f, 1f);
        preenchimentoBarra.localPosition = new Vector3(-LarguraBarra * (1f - fracao) * 0.5f, 0f, 0f);
    }

    private void MostrarBarraVida()
    {
        if (GetComponent<ChefeMasmorra>() != null) return;
        if (barraVida == null)
        {
            // Acima do desenho (filha do Visual, então acompanha o voo do morcego).
            float topo = visual.sprite != null ? visual.sprite.bounds.max.y : 1.5f;
            barraVida = new GameObject("Barra de Vida").transform;
            barraVida.SetParent(visual.transform, false);
            barraVida.localPosition = new Vector3(0f, topo + 0.2f, 0f);
            Peca("Fundo", barraVida, new Color(0.1f, 0.05f, 0.04f, 0.9f), new Vector3((LarguraBarra + 0.1f) / 0.25f, 0.65f, 1f), 34);
            preenchimentoBarra = Peca("Vida", barraVida, new Color(0.86f, 0.25f, 0.2f), Vector3.one, 35);
        }
        mostrarBarraAte = Time.time + 3f;
    }

    // Retângulo feito com o quadrado branco de 4 px (0,25 unidade).
    private static Transform Peca(string nome, Transform pai, Color cor, Vector3 escala, int ordem)
    {
        var go = new GameObject(nome);
        go.transform.SetParent(pai, false);
        go.transform.localScale = escala;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ArteCultivo.Branco;
        sr.color = cor;
        sr.sortingOrder = ordem;
        return go.transform;
    }

    private void FixedUpdate()
    {
        if (Morrendo) return;
        float lento = Time.time < lentoAte ? fatorLento : 1f;
        rb.MovePosition(rb.position + (VelocidadeDesejada * lento + recuo) * Time.fixedDeltaTime);
        recuo = Vector2.Lerp(recuo, Vector2.zero, 10f * Time.fixedDeltaTime);
    }

    // Comportamento de cada inimigo, chamado todo quadro.
    protected abstract void Pensar();

    // ------------------------------------------------------------------
    // Animação
    // ------------------------------------------------------------------

    protected void Tocar(Sprite[] quadros, float quadrosPorSegundo, bool loop = true)
    {
        if (quadros == null || quadros.Length == 0) return;
        fps = quadrosPorSegundo;
        if (quadros == animacao && loop == emLoop) return;
        animacao = quadros;
        emLoop = loop;
        tempoAnimacao = 0f;
        visual.sprite = quadros[0];
    }

    private void Animar()
    {
        if (animacao == null) return;
        tempoAnimacao += Time.deltaTime;
        int quadro = Mathf.FloorToInt(tempoAnimacao * fps);
        quadro = emLoop ? quadro % animacao.Length : Mathf.Min(quadro, animacao.Length - 1);
        visual.sprite = animacao[quadro];
    }

    // Os desenhos olham para a direita; vira para a esquerda espelhando.
    protected void Olhar(Vector2 direcao)
    {
        if (Mathf.Abs(direcao.x) > 0.05f) visual.flipX = direcao.x < 0f;
    }

    // ------------------------------------------------------------------
    // Combate
    // ------------------------------------------------------------------

    // Dá dano no jogador se ele estiver a até "raio" do ponto. Cada inimigo
    // só acerta uma vez a cada meio segundo (não drena a vida num contato).
    protected bool AcertarJogador(Vector2 ponto, float raio, int quanto)
    {
        if (!JogadorVivo || Time.time < proximoAcerto) return false;
        if (Vector2.Distance(ponto, PosicaoJogador) > raio) return false;
        proximoAcerto = Time.time + 0.5f;
        vidaJogador.TakeDamage(quanto);
        return true;
    }

    // Liga/desliga a colisão com a jogadora (para passar por ela num bote,
    // num galope ou andando por baixo da lama).
    private Collider2D[] meusColisoresBase, colisoresDaJogadora;
    protected void Atravessar(bool sim)
    {
        if (jogador == null) return;
        if (meusColisoresBase == null) meusColisoresBase = GetComponentsInChildren<Collider2D>();
        if (colisoresDaJogadora == null) colisoresDaJogadora = jogador.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D a in meusColisoresBase)
            foreach (Collider2D b in colisoresDaJogadora)
                if (a != null && b != null) Physics2D.IgnoreCollision(a, b, sim);
    }

    protected virtual void AoSerFerido(int quanto)
    {
        piscar = 0.12f;
        visual.color = new Color(1f, 0.45f, 0.45f);
        float topo = visual.sprite != null ? visual.sprite.bounds.max.y : 1f;
        NumeroDano.Mostrar(visual.transform.position + new Vector3(0f, topo, 0f), quanto, new Color(1f, 0.92f, 0.6f));
        MostrarBarraVida();
        recuo += -DirecaoJogador * 4f * (1f - resistenciaRecuo);
        Cultivo.ZerarFadiga();   // lutar tira o cansaço da meditação
    }

    protected virtual void AoMorrer()
    {
        Morrendo = true;
        VelocidadeDesejada = Vector2.zero;
        if (barraVida != null) barraVida.gameObject.SetActive(false);
        StartCoroutine(Tombar());
    }

    // Tomba de lado, apaga e some.
    private IEnumerator Tombar()
    {
        visual.color = new Color(1f, 0.45f, 0.45f);
        float giro = visual.flipX ? 90f : -90f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.6f)
        {
            visual.transform.localRotation = Quaternion.Euler(0f, 0f, giro * Mathf.Min(1f, t * 2.5f));
            Color c = Color.Lerp(new Color(1f, 0.45f, 0.45f), corBase, t);
            visual.color = new Color(c.r, c.g, c.b, 1f - t);
            yield return null;
        }
        Destroy(gameObject);
    }
}
