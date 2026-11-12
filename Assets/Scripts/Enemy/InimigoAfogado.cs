using UnityEngine;

// Afogado do Pântano (andares 71-79, sozinho). Anda devagar pela lama:
//  - Mão da Lama: afunda (fica invisível e não leva dano), as bolhas seguem
//    os pés da jogadora, param, marcam o chão e ele sai por baixo agarrando:
//    dano alto e a jogadora fica tonta um instante.
//  - Unhas da Lama: de perto, marca o chão à frente e arranha. A lama gruda:
//    a jogadora fica lenta por 2 segundos.
public class InimigoAfogado : InimigoBase
{
    private enum Estado { Andando, Unhas, Afundando, Submerso, Mirando, Saindo, Recuperando }

    private const float RaioUnhas = 0.95f;
    private const float RaioMao = 1.1f;
    private static readonly Color CorLama = new Color(0.45f, 0.38f, 0.22f);
    private static readonly Color CorBolha = new Color(0.65f, 0.75f, 0.55f, 0.9f);

    [Header("Movimento")]
    public float velocidade = 1.7f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] afundado;
    public Sprite[] garra;

    private Estado estado = Estado.Andando;
    private float timer, recargaUnhas, recargaMao, proximaBolha;
    private Vector2 alvo;

    protected override void Awake()
    {
        base.Awake();
        recargaUnhas = Random.Range(0.8f, 1.6f);
        recargaMao = Random.Range(3f, 5f);
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaUnhas -= Time.deltaTime;
        recargaMao -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Andando:
                Tocar(andando, 3f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                Olhar(DirecaoJogador);
                VelocidadeDesejada = DistanciaJogador > 1.2f ? DirecaoJogador * velocidade : Vector2.zero;

                if (recargaMao <= 0f && DistanciaJogador > 2f)
                {
                    estado = Estado.Afundando;
                    timer = 0.6f;
                    VelocidadeDesejada = Vector2.zero;
                    EfeitoMasmorra.Anel(transform.position, CorLama, 1.2f, 0.4f);
                }
                else if (recargaUnhas <= 0f && DistanciaJogador < 1.8f)
                {
                    estado = Estado.Unhas;
                    timer = 0.45f;
                    VelocidadeDesejada = Vector2.zero;
                    alvo = (Vector2)transform.position + new Vector2(0f, 0.4f) + DirecaoJogador * 0.9f;
                    EfeitoMasmorra.Marca(alvo, CorLama, RaioUnhas, timer);
                    Tocar(garra, 1f);
                }
                break;

            case Estado.Unhas:
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f)
                {
                    if (AcertarJogador(alvo, RaioUnhas + 0.2f, dano))
                        JogadoraLenta(0.6f, 2f);
                    Recuperar(0.7f);
                    recargaUnhas = Random.Range(1.6f, 2.4f);
                }
                break;

            case Estado.Afundando:
                // Desce na lama apagando aos poucos.
                VelocidadeDesejada = Vector2.zero;
                Tocar(afundado, 1f);
                corBase = new Color(1f, 1f, 1f, Mathf.Clamp01(timer / 0.6f));
                if (timer <= 0f)
                {
                    estado = Estado.Submerso;
                    timer = 1.3f;
                    vida.Invulneravel = true;
                    corBase = new Color(1f, 1f, 1f, 0f);
                    Atravessar(true);
                }
                break;

            case Estado.Submerso:
                // Só as bolhas aparecem, indo atrás dos pés da jogadora.
                if (JogadorVivo)
                {
                    Vector2 ir = Pes - (Vector2)transform.position;
                    VelocidadeDesejada = ir.sqrMagnitude > 0.05f ? ir.normalized * 4.2f : Vector2.zero;
                }
                if (Time.time >= proximaBolha)
                {
                    proximaBolha = Time.time + 0.18f;
                    EfeitoMasmorra.Anel((Vector2)transform.position + Random.insideUnitCircle * 0.3f, CorBolha, 0.35f, 0.35f);
                }
                if (timer <= 0f)
                {
                    // Para embaixo dela e marca o chão.
                    estado = Estado.Mirando;
                    timer = 0.7f;
                    VelocidadeDesejada = Vector2.zero;
                    alvo = transform.position;
                    EfeitoMasmorra.Marca(alvo, CorLama, RaioMao, timer);
                }
                break;

            case Estado.Mirando:
                VelocidadeDesejada = Vector2.zero;
                if (Time.time >= proximaBolha)
                {
                    proximaBolha = Time.time + 0.12f;
                    EfeitoMasmorra.Anel(alvo + Random.insideUnitCircle * 0.5f, CorBolha, 0.3f, 0.3f);
                }
                if (timer <= 0f)
                {
                    // Sai da lama agarrando.
                    estado = Estado.Saindo;
                    timer = 0.5f;
                    vida.Invulneravel = false;
                    corBase = Color.white;
                    Tocar(garra, 1f);
                    Atravessar(false);
                    EfeitoMasmorra.Anel(alvo, CorLama, RaioMao + 0.4f, 0.35f);
                    if (JogadorVivo && Vector2.Distance(Pes, alvo) <= RaioMao)
                    {
                        ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 1.4f));
                        Player p = jogador.GetComponent<Player>();
                        if (p != null) p.Atordoar(0.5f);
                    }
                }
                break;

            case Estado.Saindo:
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f)
                {
                    Recuperar(0.8f);
                    recargaMao = Random.Range(5f, 7f);
                }
                break;

            case Estado.Recuperando:
                Tocar(andando, 2f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    private void JogadoraLenta(float fator, float segundos)
    {
        Player p = jogador != null ? jogador.GetComponent<Player>() : null;
        if (p != null) p.Lentidao(fator, segundos);
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoSerFerido(int quanto)
    {
        base.AoSerFerido(quanto);
        // Encharcado e pesado: quase não recua.
        recuo *= 0.5f;
    }

    protected override void AoMorrer()
    {
        Atravessar(false);
        vida.Invulneravel = false;
        corBase = Color.white;
        base.AoMorrer();
    }
}
