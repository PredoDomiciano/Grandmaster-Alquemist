using UnityEngine;

// Grou Celeste (andares 91-99, sozinho). Fica a meia distância e não gosta
// de briga de perto:
//  - Penas-Lâmina: plana, um leque marcado no chão avisa e ele solta 5 penas
//    afiadas em leque.
//  - Rajada de Asas: se a jogadora chega perto, abre as asas (leque curto
//    marcado) e a empurra para longe.
//  - Ao apanhar, levanta voo e foge um pouco antes de voltar a atacar.
public class InimigoGrou : InimigoBase
{
    private enum Estado { Andando, MirandoPenas, MirandoRajada, Fugindo, Recuperando }

    private const float RaioRajada = 3.5f, AnguloRajada = 70f;
    private const float AlcancePenas = 8f, AnguloPenas = 50f;
    private static readonly Color CorAviso = new Color(0.75f, 0.8f, 1f);
    private static readonly Color CorVento = new Color(0.9f, 0.95f, 1f, 0.9f);

    [Header("Movimento")]
    public float velocidade = 2.6f;
    public float velocidadeFuga = 5.5f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] parado;
    public Sprite[] planando;
    public Sprite[] rajada;
    public Sprite penaLamina;

    private Estado estado = Estado.Andando;
    private float timer, recargaPenas, recargaRajada, recargaFuga, altura;
    private Vector2 direcaoAtaque, rumoFuga;

    protected override void Awake()
    {
        base.Awake();
        recargaPenas = Random.Range(1.5f, 3f);
        recargaRajada = 1f;
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaPenas -= Time.deltaTime;
        recargaRajada -= Time.deltaTime;
        recargaFuga -= Time.deltaTime;

        // Sobe um pouco quando plana (o desenho de voo já tem a sombra embaixo).
        bool voando = estado == Estado.Fugindo || estado == Estado.MirandoPenas;
        altura = Mathf.MoveTowards(altura, voando ? 0.35f : 0f, 1.5f * Time.deltaTime);
        visual.transform.localPosition = new Vector3(0f, altura, 0f);

        switch (estado)
        {
            case Estado.Andando:
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { Tocar(parado, 1f); VelocidadeDesejada = Vector2.zero; break; }
                float dist = DistanciaJogador;
                Vector2 dir = DirecaoJogador;
                Vector2 lado = Vector2.Perpendicular(dir) * 0.4f;
                Vector2 ir = dist > 4.5f ? dir : dist < 3f ? -dir + lado : lado;
                VelocidadeDesejada = ir.normalized * velocidade;
                Tocar(dist < 3f || dist > 4.5f ? planando : parado, 5f);
                Olhar(dir);

                if (dist < 2.4f && recargaRajada <= 0f)
                {
                    estado = Estado.MirandoRajada;
                    timer = 0.6f;
                    recargaRajada = Random.Range(2.5f, 3.5f);
                    direcaoAtaque = dir;
                    VelocidadeDesejada = Vector2.zero;
                    EfeitoMasmorra.Cone(transform.position, dir, RaioRajada, AnguloRajada, CorAviso, timer);
                    Tocar(rajada, 1f);
                }
                else if (recargaPenas <= 0f && dist < AlcancePenas)
                {
                    estado = Estado.MirandoPenas;
                    timer = 0.6f;
                    recargaPenas = Random.Range(3f, 4.5f);
                    direcaoAtaque = dir;
                    VelocidadeDesejada = Vector2.zero;
                    EfeitoMasmorra.Cone(transform.position, dir, AlcancePenas, AnguloPenas, CorAviso, timer);
                }
                break;

            case Estado.MirandoPenas:
                Tocar(planando, 8f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f)
                {
                    // 5 penas em leque, saindo da altura das asas.
                    Vector2 de = (Vector2)transform.position + new Vector2(0f, 0.9f);
                    for (int i = 0; i < 5; i++)
                    {
                        float ang = -AnguloPenas * 0.5f + AnguloPenas * i / 4f;
                        Vector2 d = Quaternion.Euler(0f, 0f, ang) * direcaoAtaque;
                        ProjetilMasmorra.Reto(de, d, 8.5f, AlcancePenas, penaLamina, visual.sharedMaterial,
                            Mathf.RoundToInt(dano * 0.7f), 0.4f);
                    }
                    Recuperar(0.6f);
                }
                break;

            case Estado.MirandoRajada:
                Tocar(rajada, 1f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f)
                {
                    Vector2 origem = transform.position;
                    for (int i = 0; i < 3; i++)
                        EfeitoMasmorra.Anel(origem + direcaoAtaque * (1f + i), CorVento, 0.6f + i * 0.3f, 0.3f);
                    Vector2 pes = PosicaoJogador - new Vector2(0f, 0.4f);
                    if (JogadorVivo && EfeitoMasmorra.NoCone(pes, origem, direcaoAtaque, RaioRajada, AnguloRajada))
                    {
                        ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 0.6f));
                        Player p = jogador.GetComponent<Player>();
                        if (p != null) p.Arrastar(direcaoAtaque * 12f, 0.4f);
                    }
                    Recuperar(0.5f);
                }
                break;

            case Estado.Fugindo:
                Tocar(planando, 10f);
                VelocidadeDesejada = rumoFuga * velocidadeFuga;
                Olhar(rumoFuga);
                if (timer <= 0f)
                {
                    estado = Estado.Andando;
                    recargaPenas = Mathf.Min(recargaPenas, 0.4f);   // volta atirando
                }
                break;

            case Estado.Recuperando:
                Tocar(parado, 1f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoSerFerido(int quanto)
    {
        base.AoSerFerido(quanto);
        // Levanta voo e se afasta (no máximo uma vez a cada 2 s).
        if (recargaFuga > 0f || estado == Estado.MirandoRajada) return;
        recargaFuga = 2f;
        Vector2 fuga = -DirecaoJogador + Random.insideUnitCircle * 0.5f;
        rumoFuga = fuga.sqrMagnitude > 0.01f ? fuga.normalized : Vector2.up;
        estado = Estado.Fugindo;
        timer = 1f;
    }
}
