using UnityEngine;

// Vespa Esmeralda (andares 31-39, vem em enxame). Fraca sozinha, perigosa
// em bando:
//  - Roda do Enxame: chegam em zigue-zague e ficam rodando em volta da
//    jogadora enquanto ela estiver perto.
//  - Mergulho Ferroada: uma de cada vez pisca, marca uma faixa curta e
//    mergulha; a ferroada envenena um pouco (VenenoMasmorra).
// Voam: passam por cima da jogadora sem empurrar.
public class InimigoVespa : InimigoBase
{
    private enum Estado { Chegando, Rodando, Avisando, Mergulhando, Voltando }

    private const float RaioRoda = 2.6f;
    private const float VelocidadeMergulho = 9f;
    private const float TempoAviso = 0.5f;
    private static readonly Color CorAviso = new Color(0.6f, 1f, 0.4f);

    // O enxame mergulha um de cada vez: hora em que o próximo pode mergulhar.
    private static float proximoMergulhoDoEnxame;

    [Header("Movimento")]
    public float velocidadeVoo = 3.6f;

    [Header("Veneno da ferroada")]
    public float segundosVeneno = 3f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] voando;
    public Sprite[] mergulhando;

    private Estado estado = Estado.Chegando;
    private float timer;
    private float angulo, giro, fase;
    private float recargaMergulho;
    private Vector2 alvo, direcaoMergulho;
    private bool atravessando;
    private Color corNormal;

    protected override void Awake()
    {
        base.Awake();
        fase = Random.Range(0f, 10f);
        giro = Random.value < 0.5f ? 1.6f : -1.6f;
        recargaMergulho = Random.Range(1.5f, 3.5f);
        corNormal = corBase;
    }

    protected override void Pensar()
    {
        if (!atravessando && jogador != null) AtravessarJogadora();
        timer -= Time.deltaTime;
        recargaMergulho -= Time.deltaTime;
        Vector2 pos = transform.position;

        switch (estado)
        {
            case Estado.Chegando:
                Tocar(voando, 14f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao)
                {
                    VelocidadeDesejada = new Vector2(Mathf.Sin(Time.time * 2f + fase), Mathf.Cos(Time.time * 1.3f + fase)) * 0.6f;
                    break;
                }
                // Zigue-zague: vai até ela balançando de lado.
                Vector2 dir = DirecaoJogador, lado = new Vector2(-dir.y, dir.x);
                VelocidadeDesejada = dir * velocidadeVoo + lado * Mathf.Sin(Time.time * 7f + fase) * velocidadeVoo * 0.9f;
                Olhar(dir);
                if (DistanciaJogador < RaioRoda + 0.6f)
                {
                    estado = Estado.Rodando;
                    Vector2 de = pos - PosicaoJogador;
                    angulo = Mathf.Atan2(de.y, de.x);
                }
                break;

            case Estado.Rodando:
                Tocar(voando, 14f);
                if (!JogadorVivo || DistanciaJogador > RaioRoda + 3f) { estado = Estado.Chegando; break; }
                angulo += giro * Time.deltaTime;
                Vector2 ponto = PosicaoJogador + new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * RaioRoda;
                VelocidadeDesejada = Vector2.ClampMagnitude((ponto - pos) * 5f, velocidadeVoo * 1.3f);
                Olhar(PosicaoJogador - pos);
                if (recargaMergulho <= 0f && Time.time >= proximoMergulhoDoEnxame)
                {
                    estado = Estado.Avisando;
                    timer = TempoAviso;
                    proximoMergulhoDoEnxame = Time.time + 0.9f;
                    recargaMergulho = Random.Range(2.8f, 4f);
                    direcaoMergulho = (PosicaoJogador - pos).normalized;
                    alvo = PosicaoJogador + direcaoMergulho * 1.2f;   // passa um pouco além dela
                    EfeitoMasmorra.Faixa(pos + new Vector2(0f, 0.2f), alvo + new Vector2(0f, 0.2f), 0.7f, CorAviso, TempoAviso);
                }
                break;

            case Estado.Avisando:
                // Para no ar e pisca amarelo antes de mergulhar.
                VelocidadeDesejada = Vector2.zero;
                Tocar(voando, 20f);
                Olhar(direcaoMergulho);
                corBase = Mathf.Repeat(timer, 0.16f) < 0.08f ? new Color(1f, 1f, 0.55f, corNormal.a) : corNormal;
                if (timer <= 0f)
                {
                    corBase = corNormal;
                    estado = Estado.Mergulhando;
                    timer = Vector2.Distance(pos, alvo) / VelocidadeMergulho + 0.05f;
                }
                break;

            case Estado.Mergulhando:
                Tocar(mergulhando, 1f);
                VelocidadeDesejada = direcaoMergulho * VelocidadeMergulho;
                if (AcertarJogador(pos + new Vector2(0f, 0.6f), 0.7f, dano))
                    VenenoMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.25f)), segundosVeneno);
                if (timer <= 0f)
                {
                    estado = Estado.Voltando;
                    timer = 0.6f;
                }
                break;

            case Estado.Voltando:
                Tocar(voando, 14f);
                VelocidadeDesejada = Vector2.Lerp(VelocidadeDesejada, Vector2.zero, 6f * Time.deltaTime);
                if (timer <= 0f)
                {
                    Vector2 de = pos - PosicaoJogador;
                    angulo = Mathf.Atan2(de.y, de.x);
                    estado = Estado.Rodando;
                }
                break;
        }
    }

    // Voa: não empurra a jogadora (nem é empurrada por ela).
    private void AtravessarJogadora()
    {
        atravessando = true;
        Collider2D[] meus = GetComponentsInChildren<Collider2D>();
        Collider2D[] dela = jogador.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D a in meus)
            foreach (Collider2D b in dela)
                if (a != null && b != null) Physics2D.IgnoreCollision(a, b, true);
    }

    protected override void AoMorrer()
    {
        corBase = corNormal;
        base.AoMorrer();
    }
}
