using UnityEngine;

// Louva-a-deus de Jade (andares 31-39, anda sozinho). Caçador de emboscada:
//  - Bote das Foices: de média distância some (fica quase invisível, só os
//    olhos brilham), chega mais perto, marca o chão onde a jogadora está e
//    salta em cima cortando em X.
//  - Corte Duplo: de perto dobra as foices para trás (o aviso) e corta duas
//    vezes; o segundo corte é mais forte.
// Levar um golpe enquanto está sumido faz ele aparecer e perder o bote.
public class InimigoLouvaDeus : InimigoBase
{
    private enum Estado { Andando, Sumindo, Mirando, Saltando, Recolhendo, Cortando, Recuperando }

    private const float TempoSumir = 1.1f;
    private const float TempoMira = 0.45f;
    private const float TempoSalto = 0.45f;
    private const float RaioBote = 1.2f;
    private const float AlfaSumido = 0.1f;
    private static readonly Color CorAviso = new Color(1f, 0.45f, 0.4f);

    [Header("Movimento")]
    public float velocidadeAndar = 1.9f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] recolhido;
    public Sprite[] cortando;
    public Sprite[] saltando;
    public Sprite olhos;
    public Sprite corteX;
    public Sprite risco;

    private Estado estado = Estado.Andando;
    private float timer;
    private Vector2 direcao = Vector2.right;
    private Vector2 alvo, saida, pouso;
    private bool primeiroCorte, segundoCorte;
    private float recargaBote = 1.5f;
    private float recargaCorte;
    private float alfa = 1f;
    private SpriteRenderer olhosSr;
    private Sprite[] corteIda, corteVolta;

    private Vector2 Corpo => (Vector2)transform.position + new Vector2(0f, 0.9f);

    protected override void Awake()
    {
        base.Awake();
        corteIda = new[] { cortando[0] };
        corteVolta = new[] { cortando[cortando.Length - 1] };
        recargaBote = Random.Range(1f, 2.5f);

        // Olhos acesos por cima do corpo (mesma tela e pivô do desenho).
        var go = new GameObject("Olhos");
        go.transform.SetParent(visual.transform, false);
        olhosSr = go.AddComponent<SpriteRenderer>();
        olhosSr.sprite = olhos;
        olhosSr.sortingOrder = visual.sortingOrder + 1;
        olhosSr.sharedMaterial = visual.sharedMaterial;
        olhosSr.enabled = false;
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaBote -= Time.deltaTime;
        recargaCorte -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Andando:
                MudarAlfa(1f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao)
                {
                    VelocidadeDesejada = Vector2.zero;
                    Tocar(andando, 2f);
                    break;
                }
                direcao = DirecaoJogador;
                Olhar(direcao);
                VelocidadeDesejada = DistanciaJogador > 1.3f ? direcao * velocidadeAndar : Vector2.zero;
                Tocar(andando, 6f);
                EscolherAtaque();
                break;

            case Estado.Sumindo:
                // Some aos poucos e vem chegando devagar.
                MudarAlfa(Mathf.Lerp(AlfaSumido, 1f, Mathf.Clamp01(timer / TempoSumir)));
                if (JogadorVivo) { direcao = DirecaoJogador; Olhar(direcao); }
                VelocidadeDesejada = DistanciaJogador > 2.6f ? direcao * velocidadeAndar * 0.7f : Vector2.zero;
                Tocar(andando, 4f);
                if (timer <= 0f)
                {
                    estado = Estado.Mirando;
                    timer = TempoMira;
                    alvo = PosicaoJogador;
                    EfeitoMasmorra.Marca(alvo, CorAviso, RaioBote, TempoMira + TempoSalto);
                }
                break;

            case Estado.Mirando:
                VelocidadeDesejada = Vector2.zero;
                MudarAlfa(AlfaSumido);
                Olhar(alvo - (Vector2)transform.position);
                Tocar(recolhido, 1f);
                if (timer <= 0f)
                {
                    estado = Estado.Saltando;
                    timer = TempoSalto;
                    saida = transform.position;
                    // Pousa nos pés dela, um pouco antes (não em cima): as foices cruzam onde ela está.
                    pouso = alvo + new Vector2(Mathf.Sign(saida.x - alvo.x) * 0.8f, -0.5f);
                    AtravessarJogadora(true);
                }
                break;

            case Estado.Saltando:
            {
                Tocar(saltando, 1f);
                MudarAlfa(Mathf.Lerp(AlfaSumido, 1f, 1f - Mathf.Clamp01(timer / TempoSalto)));
                float t = 1f - Mathf.Clamp01(timer / TempoSalto);
                VelocidadeDesejada = (pouso - saida) / TempoSalto;
                visual.transform.localPosition = new Vector3(0f, 1.6f * 4f * t * (1f - t), 0f);
                if (timer <= 0f)
                {
                    visual.transform.localPosition = Vector3.zero;
                    VelocidadeDesejada = Vector2.zero;
                    AtravessarJogadora(false);
                    MudarAlfa(1f);
                    EfeitoMasmorra.Brotar(alvo - new Vector2(0f, 0.3f), corteX, 0.35f, visual.sharedMaterial);
                    AcertarJogador(alvo, RaioBote, Mathf.RoundToInt(dano * 1.4f));
                    Recuperar(0.7f);
                }
                break;
            }

            case Estado.Recolhendo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(recolhido, 1f);
                if (timer <= 0f)
                {
                    estado = Estado.Cortando;
                    timer = 0.75f;
                    primeiroCorte = segundoCorte = false;
                }
                break;

            case Estado.Cortando:
                VelocidadeDesejada = Vector2.zero;
                if (!primeiroCorte)
                {
                    primeiroCorte = true;
                    Cortar(dano);
                }
                // O segundo vem depois do meio segundo entre acertos do AcertarJogador.
                if (!segundoCorte && timer <= 0.15f)
                {
                    segundoCorte = true;
                    Cortar(Mathf.RoundToInt(dano * 1.5f));
                }
                // Corte, foices de volta para trás (aviso do 2º) e o corte mais forte.
                Tocar(timer > 0.5f ? corteIda : timer > 0.4f || timer <= 0.15f ? corteVolta : recolhido, 1f);
                if (timer <= -0.2f) Recuperar(0.6f);
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                MudarAlfa(1f);
                Tocar(andando, 2f);
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        if (DistanciaJogador < 1.8f && recargaCorte <= 0f)
        {
            estado = Estado.Recolhendo;
            timer = 0.45f;
            recargaCorte = Random.Range(1.6f, 2.2f);
        }
        else if (DistanciaJogador > 3f && DistanciaJogador < 7f && recargaBote <= 0f)
        {
            estado = Estado.Sumindo;
            timer = TempoSumir;
            recargaBote = Random.Range(5f, 7f);
        }
    }

    private void Cortar(int quanto)
    {
        // Corta na direção dela (até 1,1 do corpo); o aviso foi o recolher das foices.
        Vector2 ponto = Corpo + Vector2.ClampMagnitude(PosicaoJogador - Corpo, 1.1f);
        if (JogadorVivo) Olhar(PosicaoJogador - Corpo);
        EfeitoMasmorra.Brotar(ponto - new Vector2(0f, 0.35f), risco, 0.25f, visual.sharedMaterial);
        AcertarJogador(ponto, 1.15f, quanto);
    }

    // Some/aparece: a cor do corpo fica transparente e os olhos acendem.
    private void MudarAlfa(float a)
    {
        alfa = a;
        corBase = new Color(corBase.r, corBase.g, corBase.b, a);
        if (olhosSr != null)
        {
            olhosSr.enabled = a < 0.7f;
            olhosSr.flipX = visual.flipX;
        }
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
        visual.transform.localPosition = Vector3.zero;
        AtravessarJogadora(false);
    }

    protected override void AoSerFerido(int quanto)
    {
        base.AoSerFerido(quanto);
        // Achado no meio da emboscada: aparece e perde o bote.
        if (alfa < 0.9f && (estado == Estado.Sumindo || estado == Estado.Mirando))
        {
            MudarAlfa(1f);
            Recuperar(0.5f);
        }
    }

    // No salto passa por cima da jogadora (o dano vem do AcertarJogador).
    private Collider2D[] meusColisores, colisoresJogadora;
    private void AtravessarJogadora(bool sim)
    {
        if (jogador == null) return;
        if (meusColisores == null) meusColisores = GetComponentsInChildren<Collider2D>();
        if (colisoresJogadora == null) colisoresJogadora = jogador.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D a in meusColisores)
            foreach (Collider2D b in colisoresJogadora)
                if (a != null && b != null) Physics2D.IgnoreCollision(a, b, sim);
    }

    protected override void AoMorrer()
    {
        visual.transform.localPosition = Vector3.zero;
        if (olhosSr != null) olhosSr.enabled = false;
        MudarAlfa(1f);
        base.AoMorrer();
    }
}
