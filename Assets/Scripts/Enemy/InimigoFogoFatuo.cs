using UnityEngine;

// Fogo-fátuo (andares 71-79, bando). Chama fria que flutua e é frágil:
//  - Piscar: some num clarão e reaparece colado na jogadora (um círculo
//    marca onde vai surgir) e encosta queimando de frio.
//  - Dreno de Qi: para longe, liga um fio de luz nela e suga o Qi de uso
//    (a barra azul). Quanto mais sugou, mais forte fica: brilha, cresce e
//    bate mais. Só um fogo-fátuo do bando suga por vez.
public class InimigoFogoFatuo : InimigoBase
{
    private enum Estado { Rondando, Sumindo, Surgindo, Drenando, Recuperando }

    private const float RaioRoda = 2.6f;
    private const float AlturaVoo = 0.7f;
    private static readonly Color CorAviso = new Color(0.55f, 1f, 0.85f);

    [Header("Movimento")]
    public float velocidade = 3f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] flutuando;
    public Sprite[] brilhando;

    // Só um do bando drena e só um pisca por vez.
    private static float proximoDrenoDoBando, proximoPiscarDoBando;

    private Estado estado = Estado.Rondando;
    private float timer, angulo, sentido, recargaPiscar, recargaDreno, fase;
    private int danoBase, sugado;
    private Vector2 destino;
    private DrenoQiMasmorra dreno;

    protected override void Awake()
    {
        base.Awake();
        angulo = Random.Range(0f, 360f);
        sentido = Random.value < 0.5f ? -1f : 1f;
        recargaPiscar = Random.Range(1.5f, 3.5f);
        recargaDreno = Random.Range(2f, 5f);
        fase = Random.Range(0f, 6f);
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaPiscar -= Time.deltaTime;
        recargaDreno -= Time.deltaTime;

        fase += Time.deltaTime * 2.6f;
        visual.transform.localPosition = new Vector3(0f, AlturaVoo + Mathf.Sin(fase) * 0.12f, 0f);
        Sprite[] normal = sugado > 0 ? brilhando : flutuando;

        switch (estado)
        {
            case Estado.Rondando:
                Tocar(normal, 6f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                angulo += sentido * 40f * Time.deltaTime;
                float a = angulo * Mathf.Deg2Rad;
                Vector2 ponto = Pes + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f) * RaioRoda;
                Vector2 ir = ponto - (Vector2)transform.position;
                VelocidadeDesejada = ir.sqrMagnitude > 0.04f ? ir.normalized * velocidade : Vector2.zero;
                Olhar(Pes - (Vector2)transform.position);

                if (recargaDreno <= 0f && Time.time >= proximoDrenoDoBando && DistanciaJogador < 5f)
                {
                    estado = Estado.Drenando;
                    timer = 3f;
                    proximoDrenoDoBando = Time.time + 4.5f;
                    recargaDreno = Random.Range(7f, 10f);
                    VelocidadeDesejada = Vector2.zero;
                    dreno = DrenoQiMasmorra.Sugar(transform, new Vector2(0f, AlturaVoo + 0.4f), 10, 3f, 6f, Sugou);
                    if (dreno == null) Recuperar(0.4f);
                }
                else if (recargaPiscar <= 0f && Time.time >= proximoPiscarDoBando)
                {
                    estado = Estado.Sumindo;
                    timer = 0.3f;
                    proximoPiscarDoBando = Time.time + 1.2f;
                    recargaPiscar = Random.Range(3f, 4.5f);
                    VelocidadeDesejada = Vector2.zero;
                    EfeitoMasmorra.Anel(visual.transform.position, new Color(0.8f, 1f, 0.95f, 0.9f), 0.7f, 0.25f);
                }
                break;

            case Estado.Sumindo:
                VelocidadeDesejada = Vector2.zero;
                corBase = new Color(1f, 1f, 1f, Mathf.Clamp01(timer / 0.3f));
                if (timer <= 0f)
                {
                    // Escolhe um lado dela para surgir e marca o chão.
                    Vector2 lado = Random.insideUnitCircle.normalized;
                    if (lado == Vector2.zero) lado = Vector2.right;
                    destino = Pes + lado * 0.35f;
                    EfeitoMasmorra.Marca(destino, CorAviso, 0.85f, 0.5f);
                    estado = Estado.Surgindo;
                    timer = 0.5f;
                    vida.Invulneravel = true;
                    corBase = new Color(1f, 1f, 1f, 0f);
                }
                break;

            case Estado.Surgindo:
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f)
                {
                    rb.position = destino;
                    transform.position = destino;
                    vida.Invulneravel = false;
                    corBase = Color.white;
                    EfeitoMasmorra.Anel(destino, new Color(0.8f, 1f, 0.95f, 0.9f), 0.9f, 0.25f);
                    if (JogadorVivo && Vector2.Distance(Pes, destino) <= 0.85f)
                        ProjetilMasmorra.Ferir(dano);
                    Recuperar(0.8f);
                }
                break;

            case Estado.Drenando:
                Tocar(brilhando, 1f);
                VelocidadeDesejada = Vector2.zero;
                if (JogadorVivo) Olhar(DirecaoJogador);
                if (timer <= 0f || dreno == null || !dreno.Ativo)
                {
                    if (dreno != null) dreno.Parar();
                    dreno = null;
                    Recuperar(0.6f);
                }
                break;

            case Estado.Recuperando:
                Tocar(normal, 4f);
                VelocidadeDesejada = JogadorVivo ? -DirecaoJogador * velocidade * 0.5f : Vector2.zero;
                if (timer <= 0f) estado = Estado.Rondando;
                break;
        }
    }

    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    // Cada pouquinho de Qi sugado deixa o fogo-fátuo mais forte (até +60%).
    private void Sugou(int n)
    {
        if (danoBase == 0) danoBase = dano;   // o dano já veio multiplicado pelo andar
        sugado += n;
        float forca = Mathf.Min(0.6f, sugado * 0.015f);
        dano = Mathf.RoundToInt(danoBase * (1f + forca));
        transform.localScale = Vector3.one * (1f + forca * 0.4f);
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoMorrer()
    {
        if (dreno != null) dreno.Parar();
        vida.Invulneravel = false;
        base.AoMorrer();
        // Apaga num sopro em vez de tombar.
        StopAllCoroutines();
        corBase = Color.white;
        EfeitoMasmorra.Anel(visual.transform.position, new Color(0.6f, 1f, 0.9f, 0.9f), 0.8f, 0.3f);
        Destroy(gameObject, 0.05f);
    }
}
