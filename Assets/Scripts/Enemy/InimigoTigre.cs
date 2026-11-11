using UnityEngine;

// Tigre Branco (chefe da arena do andar 30). Rápido; quatro ataques, como o
// pangolim e o escorpião:
//  - Garrada Dupla: de perto, duas patadas seguidas.
//  - Rugido: marca um leque à frente; quem estiver nele quando ele ruge fica
//    tonta 1 s (e leva um pouco de dano).
//  - Salto do Tigre: agacha, marca onde vai cair e salta em cima com as garras.
//  - Investida do Vento Branco (abaixo de 50% da vida): o pelo fica azul,
//    marca 3 faixas que se cruzam onde a jogadora está e atravessa a arena
//    3 vezes, deixando lâminas de vento pelo caminho.
public class InimigoTigre : InimigoBase
{
    private enum Estado { Andando, Garra, Rugido, Agachando, Saltando, FuriaPreparo, Investindo, Recuperando }

    private const float RaioRugido = 4.6f;
    private const float AnguloRugido = 70f;
    private const float RaioSalto = 1.4f;
    private const float TempoSalto = 0.55f;
    private const float LarguraInvestida = 1.4f;
    private const float VelocidadeInvestida = 15f;
    private static readonly Color CorAviso = new Color(1f, 0.45f, 0.4f);
    private static readonly Color CorVento = new Color(0.55f, 0.8f, 1f);

    [Header("Movimento")]
    public float velocidadeAndar = 2.4f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] agachado;
    public Sprite[] saltando;
    public Sprite[] garra;
    public Sprite[] rugindo;
    public Sprite laminaVento;

    private Estado estado = Estado.Andando;
    private float timer;
    private Vector2 direcao = Vector2.left;
    private Vector2 alvo, saida;
    private bool golpeDado, segundoGolpe;
    private float recargaGarra = 1f;
    private float recargaRugido = 4f;
    private float recargaSalto = 2.5f;
    private float recargaFuria = 0.5f;
    private bool emFuria;

    // Investida: quantas já fez nesta fúria.
    private int trecho;
    private float proximaLamina;

    // Quadros soltos da garrada (pata erguida e patada).
    private Sprite[] garraErguida, garraBaixa;

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;
    private Vector2 Corpo => (Vector2)transform.position + new Vector2(0f, 0.6f);

    protected override void Awake()
    {
        base.Awake();
        garraErguida = new[] { garra[0] };
        garraBaixa = new[] { garra[garra.Length - 1] };
    }

    protected override void Pensar()
    {
        // Abaixo de metade da vida o pelo fica azul de vez (guardiões tingidos mantêm o tom).
        if (MeiaVida && !emFuria)
        {
            emFuria = true;
            corBase = new Color(corBase.r * 0.62f, corBase.g * 0.82f, corBase.b, corBase.a);
            EfeitoMasmorra.Anel(Corpo, new Color(CorVento.r, CorVento.g, CorVento.b, 0.9f), 3f, 0.6f);
        }

        timer -= Time.deltaTime;
        recargaGarra -= Time.deltaTime;
        recargaRugido -= Time.deltaTime;
        recargaSalto -= Time.deltaTime;
        recargaFuria -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Andando:
                if (!JogadorVivo)
                {
                    VelocidadeDesejada = Vector2.zero;
                    Tocar(andando, 3f);
                    break;
                }
                direcao = DirecaoJogador;
                Olhar(direcao);
                VelocidadeDesejada = DistanciaJogador > 1.7f ? direcao * velocidadeAndar : Vector2.zero;
                Tocar(andando, 9f);
                EscolherAtaque();
                break;

            case Estado.Garra:
                VelocidadeDesejada = Vector2.zero;
                Vector2 pata = Corpo + direcao * 1.5f;
                if (timer > 0.45f) Tocar(garraErguida, 1f);
                else Tocar(garraBaixa, 1f);
                if (!golpeDado && timer <= 0.45f)
                {
                    golpeDado = true;
                    AcertarJogador(pata, 1.3f, dano);
                }
                if (!segundoGolpe && timer <= 0.1f)
                {
                    segundoGolpe = true;
                    AcertarJogador(pata, 1.3f, dano);   // o 2º só pega se o 1º errou (meio segundo entre acertos)
                }
                if (timer <= 0f) Recuperar(0.45f);
                break;

            case Estado.Rugido:
                VelocidadeDesejada = Vector2.zero;
                if (timer > 0f)
                {
                    Tocar(agachado, 1f);
                }
                else
                {
                    Tocar(rugindo, 5f);
                    if (!golpeDado)
                    {
                        golpeDado = true;
                        EfeitoMasmorra.Anel(Corpo, new Color(1f, 1f, 1f, 0.85f), RaioRugido, 0.45f);
                        if (JogadorVivo && EfeitoMasmorra.NoCone(PosicaoJogador, Corpo, direcao, RaioRugido, AnguloRugido))
                        {
                            AcertarJogador(PosicaoJogador, 99f, Mathf.RoundToInt(dano * 0.5f));
                            Player p = jogador != null ? jogador.GetComponent<Player>() : null;
                            if (p != null) p.Atordoar(1f);
                            EfeitoMasmorra.Anel((Vector2)jogador.position + new Vector2(0f, 0.6f), new Color(1f, 0.9f, 0.35f, 0.9f), 0.6f, 1f);
                        }
                    }
                }
                if (timer <= -0.6f) Recuperar(0.5f);
                break;

            case Estado.Agachando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(agachado, 1f);
                if (timer <= 0f)
                {
                    estado = Estado.Saltando;
                    timer = TempoSalto;
                    saida = transform.position;
                    AtravessarJogadora(true);
                }
                break;

            case Estado.Saltando:
            {
                Tocar(saltando, 1f);
                float t = 1f - Mathf.Clamp01(timer / TempoSalto);
                VelocidadeDesejada = (alvo - saida) / TempoSalto;
                visual.transform.localPosition = new Vector3(0f, 2.2f * 4f * t * (1f - t), 0f);
                if (timer <= 0f)
                {
                    visual.transform.localPosition = Vector3.zero;
                    VelocidadeDesejada = Vector2.zero;
                    AtravessarJogadora(false);
                    EfeitoMasmorra.Anel(alvo, new Color(0.9f, 0.9f, 1f, 0.9f), RaioSalto, 0.35f);
                    AcertarJogador(alvo, RaioSalto, Mathf.RoundToInt(dano * 1.4f));
                    estado = Estado.Garra;   // cai com as garras
                    timer = 0.4f;
                    golpeDado = segundoGolpe = true;
                    Tocar(garraBaixa, 1f);
                }
                break;
            }

            case Estado.FuriaPreparo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(agachado, 1f);
                if (timer <= 0f)
                {
                    estado = Estado.Investindo;
                    timer = Vector2.Distance(saida, alvo) / VelocidadeInvestida + 0.15f;   // se bater na parede, desiste
                }
                break;

            case Estado.Investindo:
                Investir();
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 3f);
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        if (MeiaVida && recargaFuria <= 0f)
        {
            ComecarInvestida();
        }
        else if (DistanciaJogador < 2.1f && recargaGarra <= 0f)
        {
            estado = Estado.Garra;
            timer = 0.8f;
            golpeDado = segundoGolpe = false;
            recargaGarra = 1.3f;
        }
        else if (DistanciaJogador < RaioRugido - 0.6f && recargaRugido <= 0f)
        {
            estado = Estado.Rugido;
            timer = 0.9f;
            golpeDado = false;
            recargaRugido = Random.Range(6f, 8f);
            EfeitoMasmorra.Cone(Corpo, direcao, RaioRugido, AnguloRugido, CorAviso, timer);
        }
        else if (DistanciaJogador > 3f && DistanciaJogador < 8f && recargaSalto <= 0f)
        {
            estado = Estado.Agachando;
            timer = 0.65f;
            recargaSalto = Random.Range(4.5f, 6.5f);
            alvo = PosicaoJogador;
            EfeitoMasmorra.Marca(alvo, CorAviso, RaioSalto, timer + TempoSalto);
        }
    }

    // Fúria: 3 investidas seguidas. Cada faixa é marcada mirando onde a
    // jogadora está naquela hora e passa um pouco além dela.
    private void ComecarInvestida()
    {
        recargaFuria = Random.Range(10f, 13f);
        trecho = 0;
        AtravessarJogadora(true);
        MarcarTrecho(0.9f);
    }

    private void MarcarTrecho(float espera)
    {
        estado = Estado.FuriaPreparo;
        timer = espera;
        saida = transform.position;
        Vector2 mira = PosicaoJogador - new Vector2(0f, 0.4f);   // os pés dela, no chão
        Vector2 dir = (mira - saida).sqrMagnitude > 0.01f ? (mira - saida).normalized : (Vector2.right * (visual.flipX ? -1f : 1f));
        alvo = mira + dir * 3.5f;
        EfeitoMasmorra.Faixa(saida + LinhaDoChao, alvo + LinhaDoChao, LarguraInvestida, CorVento, espera);
        Olhar(dir);
    }

    // Altura da faixa em relação aos pés do tigre (o meio do corpo no chão).
    private static readonly Vector2 LinhaDoChao = new Vector2(0f, 0.3f);

    private void Investir()
    {
        Vector2 falta = alvo - (Vector2)transform.position;
        Olhar(alvo - saida);
        Tocar(saltando, 1f);
        if (falta.magnitude < 0.35f || timer <= 0f)
        {
            // Chegou (ou bateu na parede): marca a próxima ou para, cansado.
            VelocidadeDesejada = Vector2.zero;
            trecho++;
            if (trecho >= 3) Recuperar(1.2f);   // hora de bater nele
            else MarcarTrecho(0.55f);
            return;
        }
        VelocidadeDesejada = falta.normalized * VelocidadeInvestida;
        AcertarJogador((Vector2)transform.position + new Vector2(0f, 0.6f), 1.1f, Mathf.RoundToInt(dano * 1.3f));
        if (Time.time >= proximaLamina)
        {
            // O rastro é para não ficar parada nele; cada lâmina pesa pouco.
            proximaLamina = Time.time + 0.1f;
            ZonaMasmorra.LaminaVento((Vector2)transform.position + LinhaDoChao, laminaVento, visual.sharedMaterial, 1.4f,
                Mathf.RoundToInt(dano * 0.35f), falta);
        }
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
        visual.transform.localPosition = Vector3.zero;
        AtravessarJogadora(false);
    }

    // No salto e na investida ele passa por cima/através da jogadora (o dano
    // vem do AcertarJogador); sem isso o corpo dela trava o tigre no lugar.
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
        base.AoMorrer();
    }
}
