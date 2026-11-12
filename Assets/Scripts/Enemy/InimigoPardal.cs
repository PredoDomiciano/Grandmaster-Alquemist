using UnityEngine;

// Pardal do Trovão (andares 81-89, bando). Voa em volta da jogadora:
//  - Mergulho do Raio: marca o chão nos pés dela, mergulha e um raio cai na
//    marca (dano e um instante de tontura). Um pardal do bando por vez.
//  - Corrente de Faíscas: dois pardais se ligam por um fio elétrico e varrem
//    o chão juntos, passando por ela. Encostar no fio dá choque; dá para
//    fugir pelos lados ou passar pelas pontas.
public class InimigoPardal : InimigoBase
{
    private enum Estado { Voando, Mergulhando, Subindo, Posicionando, Varrendo }

    private const float RaioRoda = 3f;
    private const float AlturaVoo = 0.8f;
    private const float AlturaCorrente = 0.45f;

    [Header("Movimento")]
    public float velocidade = 3.6f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] voando;
    public Sprite[] mergulhando;

    // Um mergulho por vez no bando e uma corrente por vez.
    private static float proximoMergulhoDoBando, proximaCorrenteDoBando;

    private Estado estado = Estado.Voando;
    private float timer, angulo, sentido, recargaMergulho, recargaCorrente, altura = AlturaVoo, fase;
    private Vector2 alvo, varredura;
    private InimigoPardal parceiro;
    private bool lider;   // quem chamou o parceiro liga o fio
    private RaioMasmorra corrente;

    private bool Livre => estado == Estado.Voando && !Morrendo;

    protected override void Awake()
    {
        base.Awake();
        angulo = Random.Range(0f, 360f);
        sentido = Random.value < 0.5f ? -1f : 1f;
        recargaMergulho = Random.Range(1.5f, 4f);
        recargaCorrente = Random.Range(3f, 6f);
        fase = Random.Range(0f, 6f);
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaMergulho -= Time.deltaTime;
        recargaCorrente -= Time.deltaTime;

        fase += Time.deltaTime * 5f;
        visual.transform.localPosition = new Vector3(0f, altura + Mathf.Sin(fase) * 0.08f, 0f);

        switch (estado)
        {
            case Estado.Voando:
                Tocar(voando, 10f);
                altura = Mathf.MoveTowards(altura, AlturaVoo, 3f * Time.deltaTime);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                angulo += sentido * 55f * Time.deltaTime;
                float a = angulo * Mathf.Deg2Rad;
                Vector2 ponto = Pes + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f) * RaioRoda;
                Vector2 ir = ponto - (Vector2)transform.position;
                VelocidadeDesejada = ir.sqrMagnitude > 0.04f ? ir.normalized * velocidade : Vector2.zero;
                Olhar(ir);

                if (recargaCorrente <= 0f && Time.time >= proximaCorrenteDoBando && TentarCorrente()) break;
                if (recargaMergulho <= 0f && Time.time >= proximoMergulhoDoBando)
                {
                    estado = Estado.Mergulhando;
                    timer = 0.8f;
                    proximoMergulhoDoBando = Time.time + 1.3f;
                    recargaMergulho = Random.Range(4f, 6f);
                    alvo = Pes;
                    RaioMasmorra.Cair(alvo, timer, dano, 0.8f, 0.3f);
                }
                break;

            case Estado.Mergulhando:
                // Desce em direção à marca enquanto o raio não cai.
                Tocar(mergulhando, 1f);
                altura = Mathf.MoveTowards(altura, 0.15f, 1.5f * Time.deltaTime);
                Vector2 vai = alvo + new Vector2(0.9f * (visual.flipX ? 1f : -1f), 0f) - (Vector2)transform.position;
                VelocidadeDesejada = vai.sqrMagnitude > 0.04f ? vai.normalized * velocidade * 1.4f : Vector2.zero;
                Olhar(alvo - (Vector2)transform.position);
                if (timer <= 0f) { estado = Estado.Subindo; timer = 0.6f; }
                break;

            case Estado.Subindo:
                Tocar(voando, 14f);
                altura = Mathf.MoveTowards(altura, AlturaVoo, 2f * Time.deltaTime);
                VelocidadeDesejada = JogadorVivo ? -DirecaoJogador * velocidade * 0.7f : Vector2.zero;
                if (timer <= 0f) estado = Estado.Voando;
                break;

            case Estado.Posicionando:
                // Vai para a ponta da linha de onde começa a varredura.
                Tocar(voando, 12f);
                altura = Mathf.MoveTowards(altura, AlturaCorrente, 2f * Time.deltaTime);
                Vector2 falta = alvo - (Vector2)transform.position;
                VelocidadeDesejada = falta.sqrMagnitude > 0.02f ? falta.normalized * velocidade * 1.3f : Vector2.zero;
                if (timer <= 0f)
                {
                    estado = Estado.Varrendo;
                    timer = 3.2f;
                    // Quem lidera liga o fio.
                    if (parceiro != null && corrente == null && lider)
                        corrente = RaioMasmorra.Corrente(transform, parceiro.transform, timer, Mathf.RoundToInt(dano * 0.7f),
                            new Vector2(0f, AlturaCorrente + 0.2f), new Vector2(0f, AlturaCorrente + 0.2f));
                }
                break;

            case Estado.Varrendo:
                Tocar(voando, 12f);
                VelocidadeDesejada = varredura * 1.7f;
                Olhar(varredura);
                if (timer <= 0f || parceiro == null || parceiro.Morrendo) TerminarCorrente();
                break;
        }
    }

    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    // Procura outro pardal livre por perto e combina a varredura com ele: os
    // dois ficam um de cada lado da linha e andam juntos passando por ela.
    private bool TentarCorrente()
    {
        InimigoPardal outro = null;
        float melhor = 7f;
        foreach (InimigoPardal p in FindObjectsByType<InimigoPardal>())
        {
            if (p == this || !p.Livre) continue;
            float d = Vector2.Distance(p.transform.position, transform.position);
            if (d < melhor) { melhor = d; outro = p; }
        }
        recargaCorrente = Random.Range(7f, 9f);
        if (outro == null) return false;

        proximaCorrenteDoBando = Time.time + 6f;
        Vector2 dir = Random.insideUnitCircle.normalized;
        if (dir == Vector2.zero) dir = Vector2.right;
        Vector2 lado = Vector2.Perpendicular(dir) * 2.4f;
        Vector2 inicio = Pes - dir * 2.7f;
        Combinar(outro, inicio + lado, dir, true);
        outro.Combinar(this, inicio - lado, dir, false);
        return true;
    }

    private void Combinar(InimigoPardal outro, Vector2 ponto, Vector2 dir, bool liderando)
    {
        parceiro = outro;
        lider = liderando;
        alvo = ponto;
        varredura = dir;
        estado = Estado.Posicionando;
        timer = 1f;
        recargaCorrente = Random.Range(7f, 9f);
    }

    private void TerminarCorrente()
    {
        if (corrente != null) corrente.Parar();
        corrente = null;
        InimigoPardal p = parceiro;
        parceiro = null;
        estado = Estado.Subindo;
        timer = 0.6f;
        if (p != null && p.parceiro == this) p.TerminarCorrente();
    }

    protected override void AoMorrer()
    {
        TerminarCorrente();
        base.AoMorrer();
        // Some num estalo em vez de tombar.
        StopAllCoroutines();
        EfeitoMasmorra.Anel(visual.transform.position, new Color(1f, 0.95f, 0.5f, 0.9f), 0.7f, 0.25f);
        Destroy(gameObject, 0.05f);
    }
}
