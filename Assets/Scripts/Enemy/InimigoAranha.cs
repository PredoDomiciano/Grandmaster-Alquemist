using UnityEngine;

// Aranha do Pântano (andares 61-69, bando). Rápida e frágil; uma de cada
// vez ataca, as outras rodeiam:
//  - Teia: ergue o corpo e mira (faixa fina no chão), atira uma bola de teia
//    que prende a jogadora um pouco (mexer para os lados solta mais rápido).
//  - Salto Venenoso: agacha, marca o chão onde ela está, salta em arco,
//    morde e envenena.
public class InimigoAranha : InimigoBase
{
    private enum Estado { Rondando, Mirando, Agachando, Saltando, Recuando }

    private const float RaioRoda = 3f;
    private const float AlcanceTeia = 6.5f;
    private static readonly Color CorAviso = new Color(0.85f, 0.85f, 1f);
    private static readonly Color CorSalto = new Color(0.6f, 1f, 0.3f);

    [Header("Movimento")]
    public float velocidade = 3f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] erguida;
    public Sprite[] agachada;
    public Sprite[] saltando;

    // Só uma aranha do bando ataca por vez.
    private static float proximoAtaqueDoBando;

    private Estado estado = Estado.Rondando;
    private float timer, angulo, sentido, recarga, duracaoSalto;
    private Vector2 alvo, inicioSalto, direcao;
    private bool golpeDado;

    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    protected override void Awake()
    {
        base.Awake();
        angulo = Random.Range(0f, 360f);
        sentido = Random.value < 0.5f ? -1f : 1f;
        recarga = Random.Range(1.5f, 3f);
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recarga -= Time.deltaTime;
        if (estado != Estado.Saltando) visual.transform.localPosition = Vector3.zero;

        switch (estado)
        {
            case Estado.Rondando:
                Tocar(andando, 9f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                angulo += sentido * 40f * Time.deltaTime;
                float a = angulo * Mathf.Deg2Rad;
                Vector2 ponto = Pes + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f) * RaioRoda;
                Vector2 ir = ponto - (Vector2)transform.position;
                VelocidadeDesejada = ir.sqrMagnitude > 0.04f ? ir.normalized * velocidade : Vector2.zero;
                Olhar(VelocidadeDesejada);
                if (recarga <= 0f && Time.time >= proximoAtaqueDoBando && DistanciaJogador < RaioRoda + 2f)
                {
                    proximoAtaqueDoBando = Time.time + 1.3f;
                    recarga = Random.Range(3f, 4.5f);
                    golpeDado = false;
                    Olhar(DirecaoJogador);
                    if (Random.value < 0.5f && DistanciaJogador > 1.6f)
                    {
                        estado = Estado.Mirando;
                        timer = 0.55f;
                        direcao = DirecaoJogador;
                        Vector2 chao = transform.position;
                        EfeitoMasmorra.Faixa(chao, chao + direcao * AlcanceTeia, 0.4f, CorAviso, timer);
                    }
                    else
                    {
                        estado = Estado.Agachando;
                        timer = 0.5f;
                        alvo = Pes;
                        EfeitoMasmorra.Marca(alvo, CorSalto, 0.75f, timer + 0.35f);
                    }
                }
                break;

            case Estado.Mirando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(erguida, 1f);
                if (timer <= 0f && !golpeDado)
                {
                    golpeDado = true;
                    Vector2 de = (Vector2)transform.position + new Vector2(0f, 0.45f);
                    ProjetilMasmorra.Reto(de, direcao, 7f, AlcanceTeia, ArteEfeitos.BolaTeia, visual.sharedMaterial,
                        Mathf.Max(1, Mathf.RoundToInt(dano * 0.5f)), 0.45f, () => TeiaMasmorra.Prender(1.2f));
                    Recuar(0.4f);
                }
                break;

            case Estado.Agachando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(agachada, 1f);
                Olhar(alvo - (Vector2)transform.position);
                if (timer <= 0f)
                {
                    estado = Estado.Saltando;
                    inicioSalto = transform.position;
                    duracaoSalto = Mathf.Clamp(Vector2.Distance(inicioSalto, alvo) / 9f, 0.2f, 0.4f);
                    timer = duracaoSalto;
                }
                break;

            case Estado.Saltando:
                Tocar(saltando, 1f);
                float t = 1f - Mathf.Clamp01(timer / duracaoSalto);
                VelocidadeDesejada = (alvo - inicioSalto) / duracaoSalto;
                visual.transform.localPosition = new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 0.8f, 0f);
                if (timer <= 0f)
                {
                    VelocidadeDesejada = Vector2.zero;
                    EfeitoMasmorra.Anel(transform.position, new Color(CorSalto.r, CorSalto.g, CorSalto.b, 0.85f), 0.75f, 0.25f);
                    if (AcertarJogador((Vector2)transform.position + new Vector2(0f, 0.4f), 0.85f, dano))
                        VenenoMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.15f)), 3f);
                    Recuar(0.5f);
                }
                break;

            case Estado.Recuando:
                Tocar(andando, 12f);
                VelocidadeDesejada = JogadorVivo ? -DirecaoJogador * velocidade : Vector2.zero;
                Olhar(-VelocidadeDesejada);
                if (timer <= 0f) estado = Estado.Rondando;
                break;
        }
    }

    private void Recuar(float tempo)
    {
        estado = Estado.Recuando;
        timer = tempo;
    }
}
