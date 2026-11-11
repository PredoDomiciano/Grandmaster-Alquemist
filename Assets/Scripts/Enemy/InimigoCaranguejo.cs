using UnityEngine;

// Caranguejo de Obsidiana (andares 51-59, sozinho). Lento e duro:
//  - Pinça Esmagadora: anda de lado até ela, ergue a pinça grande, marca o
//    chão na frente e esmaga (dano forte).
//  - Carapaça: a pinça grande e a casca da frente seguram tudo; golpe vindo
//    da frente não tira vida (solta uma faísca). Só os lados (em cima/embaixo)
//    e as costas levam dano. Ele demora para virar, como a tartaruga.
public class InimigoCaranguejo : InimigoBase
{
    private enum Estado { Andando, Erguendo, Esmagando, Recuperando }

    private const float RaioPinca = 1.05f;
    private const float AlcancePinca = 1.7f;
    private const float TempoVirar = 0.8f;
    private static readonly Color CorAviso = new Color(1f, 0.45f, 0.4f);
    private static readonly Color CorFaisca = new Color(0.85f, 0.8f, 1f, 0.95f);

    [Header("Movimento")]
    public float velocidade = 1.6f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] erguendo;
    public Sprite[] esmagando;

    private Estado estado = Estado.Andando;
    private float timer, recargaPinca = 1.2f, tempoDoOutroLado, fase, proximaFaisca;
    private int frente = 1;   // 1 = olhando para a direita
    private bool golpeDado;
    private Vector2 pontoPinca;

    protected override void Awake()
    {
        base.Awake();
        fase = Random.Range(0f, 6f);
        vida.OnBloqueado += Bloqueou;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (vida != null) vida.OnBloqueado -= Bloqueou;
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaPinca -= Time.deltaTime;
        // Carapaça: a frente não leva dano (vale em todos os estados).
        vida.Invulneravel = JogadorVivo && JogadorNaFrente();

        switch (estado)
        {
            case Estado.Andando:
                Tocar(andando, 5f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                VirarDevagar();
                // Anda de lado: vai até ficar na altura dela, com a pinça virada.
                Vector2 alvo = PosicaoJogador + new Vector2(-frente * AlcancePinca, 0f);
                Vector2 ir = alvo - (Vector2)transform.position;
                fase += Time.deltaTime * 3f;
                Vector2 balanco = new Vector2(0f, Mathf.Sin(fase) * 0.35f);
                VelocidadeDesejada = ir.sqrMagnitude > 0.05f ? (ir.normalized + balanco).normalized * velocidade : Vector2.zero;
                if (recargaPinca <= 0f && JogadorNaFrente() && DistanciaJogador < AlcancePinca + 1.1f)
                {
                    estado = Estado.Erguendo;
                    timer = 0.6f;
                    golpeDado = false;
                    recargaPinca = Random.Range(1.8f, 2.6f);
                    pontoPinca = (Vector2)transform.position + new Vector2(frente * AlcancePinca, 0.05f);
                    EfeitoMasmorra.Marca(pontoPinca, CorAviso, RaioPinca, timer);
                }
                break;

            case Estado.Erguendo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(erguendo, 1f);
                if (timer <= 0f)
                {
                    estado = Estado.Esmagando;
                    timer = 0.45f;
                }
                break;

            case Estado.Esmagando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(esmagando, 1f);
                if (!golpeDado)
                {
                    golpeDado = true;
                    EfeitoMasmorra.Anel(pontoPinca, new Color(0.75f, 0.7f, 0.85f, 0.9f), RaioPinca, 0.3f);
                    // O ponto de acerto fica na altura do peito (a marca é no chão).
                    AcertarJogador(pontoPinca + new Vector2(0f, 0.4f), RaioPinca, Mathf.RoundToInt(dano * 1.3f));
                }
                if (timer <= 0f)
                {
                    estado = Estado.Recuperando;
                    timer = 0.5f;
                }
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 2f);
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    // Só vira depois que a jogadora fica um tempo do outro lado.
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

    // Na frente = do lado da pinça e mais ou menos na mesma altura. Bem em
    // cima ou embaixo é o lado da casca, que leva dano.
    private bool JogadorNaFrente()
    {
        Vector2 d = PosicaoJogador - (Vector2)transform.position;
        return d.x * frente > 0.2f && Mathf.Abs(d.y - 0.1f) < Mathf.Abs(d.x) * 0.9f + 0.3f;
    }

    // Golpe na carapaça: faísca e um "0" acinzentado, para ela entender.
    private void Bloqueou(int quanto)
    {
        if (Time.time < proximaFaisca) return;
        proximaFaisca = Time.time + 0.2f;
        Vector2 casca = (Vector2)transform.position + new Vector2(frente * 0.9f, 0.6f);
        EfeitoMasmorra.Anel(casca, CorFaisca, 0.55f, 0.18f);
        NumeroDano.Mostrar(casca + new Vector2(0f, 0.6f), 0, new Color(0.7f, 0.7f, 0.78f));
    }

    protected override void AoMorrer()
    {
        vida.Invulneravel = false;
        base.AoMorrer();
    }
}
