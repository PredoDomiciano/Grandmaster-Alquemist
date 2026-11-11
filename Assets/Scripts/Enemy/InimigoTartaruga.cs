using UnityEngine;

// Tartaruga Negra da Montanha (guardiã da arena do andar 40). Lenta e dura;
// demora a virar, então dá para ficar atrás dela. Quatro ataques, como o
// pangolim e o escorpião:
//  - Bote da Serpente: a cobra da cauda morde quem chega perto, atrás ou na
//    frente (marca o chão antes); a mordida envenena.
//  - Casco Fechado: recolhe a cabeça e o casco brilha; golpes vindos da
//    frente não fazem nada, só as costas do casco levam dano.
//  - Pisão da Montanha: ergue a frente, marca um círculo em volta, pisa e
//    solta uma onda; pedras de jade brotam na borda.
//  - Casco Pião (abaixo de 50% da vida): fecha o casco, gira pela arena
//    espalhando lascas de jade e depois fica tonta um tempo (hora de bater).
public class InimigoTartaruga : InimigoBase
{
    private enum Estado { Andando, Bote, Casco, Erguendo, Fechando, Piao, Tonta, Recuperando }

    private const float RaioPisao = 3.5f;
    private const float RaioMordida = 1.4f;
    private const float TempoVirar = 1f;
    private const float VelocidadePiao = 6.5f;
    private static readonly Color CorAviso = new Color(1f, 0.45f, 0.4f);
    private static readonly Color CorJade = new Color(0.45f, 1f, 0.8f);

    [Header("Movimento")]
    public float velocidadeAndar = 0.9f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] fechada;
    public Sprite[] erguida;
    public Sprite[] boteTras;
    public Sprite[] boteFrente;
    public Sprite[] piao;
    public Sprite pedraJade;
    public Sprite lascaJade;

    private Estado estado = Estado.Andando;
    private float timer;
    private int frente = 1;          // 1 = olhando para a direita
    private float tempoDoOutroLado;  // há quanto tempo a jogadora está atrás
    private bool golpeDado, mordeAtras, emFuria;
    private Vector2 pontoMordida, direcaoPiao, ultimaPosicao;
    private float recargaBote = 1.5f, recargaCasco = 6f, recargaPisao = 3.5f, recargaFuria;
    private float proximaLasca, proximaChecagem, giroLascas;

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;
    private Vector2 Corpo => (Vector2)transform.position + new Vector2(0f, 1.1f);

    protected override void Pensar()
    {
        if (MeiaVida && !emFuria)
        {
            emFuria = true;
            recargaFuria = 0.5f;
            EfeitoMasmorra.Anel(Corpo, new Color(CorJade.r, CorJade.g, CorJade.b, 0.9f), 3.5f, 0.6f);
        }

        timer -= Time.deltaTime;
        recargaBote -= Time.deltaTime;
        recargaCasco -= Time.deltaTime;
        recargaPisao -= Time.deltaTime;
        recargaFuria -= Time.deltaTime;
        vida.Invulneravel = false;

        switch (estado)
        {
            case Estado.Andando:
                Tocar(andando, 4f);
                if (!JogadorVivo) { VelocidadeDesejada = Vector2.zero; break; }
                VirarDevagar();
                VelocidadeDesejada = DistanciaJogador > 2.4f ? DirecaoJogador * velocidadeAndar : Vector2.zero;
                EscolherAtaque();
                break;

            case Estado.Bote:
                VelocidadeDesejada = Vector2.zero;
                if (timer > 0f)
                {
                    Tocar(andando, 1f);
                }
                else
                {
                    Tocar(mordeAtras ? boteTras : boteFrente, 1f);
                    if (!golpeDado)
                    {
                        golpeDado = true;
                        if (AcertarJogador(pontoMordida, RaioMordida, dano))
                            VenenoMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.15f)), 4f);
                    }
                }
                if (timer <= -0.45f) Recuperar(0.5f);
                break;

            case Estado.Casco:
                // Só as costas do casco levam dano.
                VelocidadeDesejada = Vector2.zero;
                Tocar(fechada, 1f);
                vida.Invulneravel = JogadorNaFrente();
                if (timer <= 0f) Recuperar(0.4f);
                break;

            case Estado.Erguendo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(timer > 0f ? erguida : andando, 1f);
                if (timer <= 0f && !golpeDado)
                {
                    golpeDado = true;
                    Pisar();
                }
                if (timer <= -0.4f) Recuperar(0.8f);
                break;

            case Estado.Fechando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(fechada, 1f);
                vida.Invulneravel = true;
                if (timer <= 0f)
                {
                    estado = Estado.Piao;
                    timer = 4.5f;
                    direcaoPiao = JogadorVivo ? DirecaoJogador : Vector2.right;
                    ultimaPosicao = transform.position;
                    proximaChecagem = Time.time + 0.2f;
                    AtravessarJogadora(true);
                }
                break;

            case Estado.Piao:
                Girar();
                if (timer <= 0f)
                {
                    VelocidadeDesejada = Vector2.zero;
                    AtravessarJogadora(false);
                    visual.flipX = frente < 0;
                    estado = Estado.Tonta;
                    timer = 1.8f;
                    EfeitoMasmorra.Anel(Corpo + new Vector2(0f, 0.8f), new Color(1f, 0.9f, 0.35f, 0.9f), 0.8f, 1.6f);
                }
                break;

            case Estado.Tonta:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 1f);
                if (timer <= 0f) Recuperar(0.2f);
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 2f);
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        if (emFuria && recargaFuria <= 0f)
        {
            estado = Estado.Fechando;
            timer = 0.7f;
            recargaFuria = Random.Range(11f, 14f);
            EfeitoMasmorra.Anel(Corpo, new Color(CorJade.r, CorJade.g, CorJade.b, 0.9f), 2.5f, timer);
        }
        else if (DistanciaJogador < 3.4f && recargaBote <= 0f
                 && Mathf.Abs(PosicaoJogador.x - transform.position.x) >= 1f)
        {
            // Só morde quem está de um lado; bem embaixo ou em cima, o pisão cobre.
            // A cobra morde para o lado onde ela está.
            estado = Estado.Bote;
            timer = 0.55f;
            golpeDado = false;
            recargaBote = Random.Range(2.2f, 3.2f);
            mordeAtras = !JogadorNaFrente();
            float lado = mordeAtras ? -frente : frente;
            pontoMordida = (Vector2)transform.position + new Vector2(lado * 2.6f, 1f);
            EfeitoMasmorra.Marca(pontoMordida - new Vector2(0f, 0.4f), CorAviso, RaioMordida, timer);
        }
        else if (DistanciaJogador < RaioPisao + 0.5f && recargaPisao <= 0f)
        {
            estado = Estado.Erguendo;
            timer = 0.9f;
            golpeDado = false;
            recargaPisao = Random.Range(5.5f, 7f);
            EfeitoMasmorra.Marca((Vector2)transform.position + new Vector2(0f, 0.3f), CorAviso, RaioPisao, timer);
        }
        else if (DistanciaJogador < 6f && recargaCasco <= 0f)
        {
            estado = Estado.Casco;
            timer = 4f;
            recargaCasco = Random.Range(9f, 12f);
            EfeitoMasmorra.Anel(Corpo, new Color(CorJade.r, CorJade.g, CorJade.b, 0.8f), 2.2f, 0.4f);
        }
    }

    // Só vira depois que a jogadora fica um tempo do outro lado: é a chance
    // de bater nas costas.
    private void VirarDevagar()
    {
        float dx = PosicaoJogador.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.4f && Mathf.Sign(dx) != frente) tempoDoOutroLado += Time.deltaTime;
        else tempoDoOutroLado = 0f;
        if (tempoDoOutroLado >= TempoVirar)
        {
            frente = -frente;
            tempoDoOutroLado = 0f;
        }
        visual.flipX = frente < 0;
    }

    private bool JogadorNaFrente() => (PosicaoJogador.x - transform.position.x) * frente > 0f;

    private void Pisar()
    {
        Vector2 centro = (Vector2)transform.position + new Vector2(0f, 0.3f);
        EfeitoMasmorra.Anel(centro, new Color(0.9f, 1f, 0.95f, 0.9f), RaioPisao, 0.45f);
        if (JogadorVivo && Vector2.Distance(PosicaoJogador, centro) <= RaioPisao)
            AcertarJogador(PosicaoJogador, 99f, Mathf.RoundToInt(dano * 1.3f));
        // Pedras de jade brotando na borda da onda.
        for (int i = 0; i < 10; i++)
        {
            float a = (i + Random.value * 0.4f) * Mathf.PI * 2f / 10f;
            float r = RaioPisao * Random.Range(0.75f, 0.95f);
            EfeitoMasmorra.Brotar(centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, pedraJade, 1.2f, visual.sharedMaterial);
        }
    }

    // Casco Pião: corre pela arena, quica nas paredes, puxa de leve na
    // direção da jogadora e espalha lascas em roda.
    private void Girar()
    {
        vida.Invulneravel = true;
        Tocar(piao, 12f);
        visual.flipX = Mathf.Repeat(Time.time, 0.2f) < 0.1f;

        if (Time.time >= proximaChecagem)
        {
            // Andou bem menos do que devia: bateu em algo, sai para outro lado.
            float andou = Vector2.Distance(transform.position, ultimaPosicao);
            if (andou < VelocidadePiao * 0.2f * 0.35f)
            {
                Vector2 paraEla = JogadorVivo ? DirecaoJogador : -direcaoPiao;
                direcaoPiao = Quaternion.Euler(0f, 0f, Random.Range(-60f, 60f)) * paraEla;
            }
            else if (JogadorVivo)
            {
                direcaoPiao = Vector2.Lerp(direcaoPiao, DirecaoJogador, 0.25f).normalized;
            }
            ultimaPosicao = transform.position;
            proximaChecagem = Time.time + 0.2f;
        }
        VelocidadeDesejada = direcaoPiao * VelocidadePiao;
        AcertarJogador(Corpo - new Vector2(0f, 0.4f), 1.6f, dano);

        if (Time.time >= proximaLasca)
        {
            proximaLasca = Time.time + 0.55f;
            giroLascas += 22f;
            int forca = Mathf.Max(1, Mathf.RoundToInt(dano * 0.45f));
            for (int i = 0; i < 6; i++)
            {
                float a = (giroLascas + i * 60f) * Mathf.Deg2Rad;
                Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                ProjetilMasmorra.Reto(Corpo + d * 0.8f, d, 5.5f, 6.5f, lascaJade, visual.sharedMaterial, forca, 0.45f);
            }
        }
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
        vida.Invulneravel = false;
        AtravessarJogadora(false);
    }

    // No pião ela passa pela jogadora (o dano vem do AcertarJogador); sem
    // isso a jogadora trava o casco no lugar.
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
        vida.Invulneravel = false;
        AtravessarJogadora(false);
        base.AoMorrer();
    }
}
