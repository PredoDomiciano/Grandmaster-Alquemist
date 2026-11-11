using UnityEngine;

// Espírito de Chama (andares 51-59, bando). Flutua e é frágil:
//  - Toque Ardente: ronda a jogadora, vai para as costas dela e encosta.
//    O toque dá um pouco de dano e põe fogo (queimadura).
//  - Explosão de Chama: um de cada vez incha, marca um círculo no chão e
//    explode num anel de fogo que deixa brasa. Não morre na explosão.
public class InimigoEspiritoChama : InimigoBase
{
    private enum Estado { Rondando, Tocando, Inchando, Recuperando }

    private const float RaioRoda = 2.2f;
    private const float RaioExplosao = 1.6f;
    private const float AlturaVoo = 0.6f;
    private static readonly Color CorAviso = new Color(1f, 0.5f, 0.2f);

    [Header("Movimento")]
    public float velocidade = 3.2f;
    public float velocidadeToque = 7f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] flutuando;
    public Sprite[] inchado;
    public Sprite brasa;

    // Só um espírito do bando explode por vez, e os toques do bando têm uma
    // folga entre eles (senão os 4 encostam juntos).
    private static float proximaExplosaoDoBando, proximoToqueDoBando;

    private Estado estado = Estado.Rondando;
    private float timer, angulo, sentido, recargaToque, recargaExplosao, fase;
    private Vector2 direcaoToque;

    protected override void Awake()
    {
        base.Awake();
        angulo = Random.Range(0f, 360f);
        sentido = Random.value < 0.5f ? -1f : 1f;
        recargaToque = Random.Range(1.5f, 3f);
        recargaExplosao = Random.Range(3f, 6f);
        fase = Random.Range(0f, 6f);
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaToque -= Time.deltaTime;
        recargaExplosao -= Time.deltaTime;

        // Flutua para cima e para baixo (a sombra fica no chão).
        fase += Time.deltaTime * 3f;
        float sobe = estado == Estado.Inchando ? 0.15f : AlturaVoo + Mathf.Sin(fase) * 0.12f;
        visual.transform.localPosition = new Vector3(0f, sobe, 0f);

        switch (estado)
        {
            case Estado.Rondando:
                Tocar(flutuando, 7f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                // Procura as costas dela (o lado contrário para onde ela olha).
                Vector2 costas = -OlharDela();
                float alvoAng = Mathf.Atan2(costas.y, costas.x) * Mathf.Rad2Deg;
                angulo = Mathf.MoveTowardsAngle(angulo, alvoAng, 60f * Time.deltaTime) + sentido * 25f * Time.deltaTime;
                float a = angulo * Mathf.Deg2Rad;
                Vector2 ponto = Pes + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f) * RaioRoda;
                Vector2 ir = ponto - (Vector2)transform.position;
                VelocidadeDesejada = ir.sqrMagnitude > 0.04f ? ir.normalized * velocidade : Vector2.zero;
                Olhar(Pes - (Vector2)transform.position);

                if (recargaExplosao <= 0f && Time.time >= proximaExplosaoDoBando && DistanciaJogador < RaioRoda + 1.5f)
                {
                    estado = Estado.Inchando;
                    timer = 0.85f;
                    proximaExplosaoDoBando = Time.time + 2.2f;
                    recargaExplosao = Random.Range(6f, 9f);
                    EfeitoMasmorra.Marca(transform.position, CorAviso, RaioExplosao, timer);
                }
                else if (recargaToque <= 0f && Time.time >= proximoToqueDoBando
                         && Mathf.Abs(Mathf.DeltaAngle(angulo, alvoAng)) < 50f)
                {
                    proximoToqueDoBando = Time.time + 1f;
                    // Está nas costas: encosta.
                    estado = Estado.Tocando;
                    timer = 0.45f;
                    direcaoToque = (Pes - (Vector2)transform.position).normalized;
                }
                break;

            case Estado.Tocando:
                Tocar(flutuando, 12f);
                VelocidadeDesejada = direcaoToque * velocidadeToque;
                Olhar(direcaoToque);
                // Compara os pés dos dois (o desenho flutua, o objeto fica no chão).
                if (AcertarJogador((Vector2)transform.position + new Vector2(0f, 0.4f), 0.7f, dano))
                {
                    QueimaduraMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.12f)), 3f);
                    timer = 0f;
                }
                if (timer <= 0f) Recuperar(0.6f);
                break;

            case Estado.Inchando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(inchado, 1f);
                // Treme antes de estourar.
                visual.transform.localPosition += new Vector3(Random.Range(-0.04f, 0.04f), 0f, 0f);
                if (timer <= 0f)
                {
                    Explodir();
                    Recuperar(0.9f);
                }
                break;

            case Estado.Recuperando:
                Tocar(flutuando, 5f);
                VelocidadeDesejada = JogadorVivo ? -DirecaoJogador * velocidade * 0.6f : Vector2.zero;
                if (timer <= 0f) estado = Estado.Rondando;
                break;
        }
    }

    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    private Vector2 OlharDela()
    {
        Player p = jogador != null ? jogador.GetComponent<Player>() : null;
        Vector2 o = p != null ? p.LastFacingVector : Vector2.down;
        return o.sqrMagnitude > 0.01f ? o.normalized : Vector2.down;
    }

    private void Explodir()
    {
        Vector2 centro = transform.position;
        EfeitoMasmorra.Anel(centro, new Color(1f, 0.55f, 0.15f, 0.95f), RaioExplosao, 0.35f);
        EfeitoMasmorra.Anel(centro, new Color(1f, 0.9f, 0.5f, 0.8f), RaioExplosao * 0.6f, 0.25f);
        if (JogadorVivo && Vector2.Distance(Pes, centro) <= RaioExplosao)
        {
            ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 1.6f));
            QueimaduraMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.12f)), 3f);
        }
        ZonaMasmorra.Brasa(centro, brasa, visual.sharedMaterial, 3f, Mathf.Max(1, Mathf.RoundToInt(dano * 0.12f)));
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
        recargaToque = Random.Range(2.2f, 3.5f);
    }

    protected override void AoMorrer()
    {
        base.AoMorrer();
        // Some numa lufada de fogo em vez de tombar.
        StopAllCoroutines();
        visual.transform.localRotation = Quaternion.identity;
        EfeitoMasmorra.Anel(visual.transform.position, new Color(1f, 0.6f, 0.2f, 0.9f), 0.8f, 0.3f);
        Destroy(gameObject, 0.05f);
    }
}
