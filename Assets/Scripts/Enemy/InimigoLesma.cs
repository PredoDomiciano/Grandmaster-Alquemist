using UnityEngine;

// Lesma de Cristal (andares 21-29, anda em bando). Fraca e lenta, mas cerca a
// jogadora de rastro grudento.
//  - Rastro Grudento: por onde rasteja fica uma poça que deixa lenta quem
//    pisa nela (alguns segundos, depois seca).
//  - Lascas de Cristal: para, encolhe e os cristais das costas acendem (o
//    aviso); depois atira 3 lascas em leque.
// Encostar nela também machuca um pouco.
public class InimigoLesma : InimigoBase
{
    private enum Estado { Rastejando, Encolhendo, Recuperando }

    private const float AberturaLeque = 20f;   // graus entre as lascas

    [Header("Movimento")]
    public float velocidadeAndar = 1.3f;
    public float intervaloPoca = 0.45f;
    public float duracaoPoca = 4f;
    [Range(0.1f, 1f)] public float lentidaoPoca = 0.5f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] rastejando;
    public Sprite[] encolhendo;
    public Sprite lasca;
    public Sprite poca;

    private Estado estado = Estado.Rastejando;
    private float timer;
    private float proximaPoca;
    private float recargaLascas;
    private Vector2 direcao = Vector2.right;

    protected override void Awake()
    {
        base.Awake();
        recargaLascas = Random.Range(1.5f, 3f);   // o bando não atira todo junto
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaLascas -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Rastejando:
                if (!JogadorVivo || DistanciaJogador > raioDeteccao)
                {
                    VelocidadeDesejada = Vector2.zero;
                    Tocar(rastejando, 1.5f);
                    break;
                }
                direcao = DirecaoJogador;
                Olhar(direcao);
                VelocidadeDesejada = DistanciaJogador > 0.5f ? direcao * velocidadeAndar : Vector2.zero;
                Tocar(rastejando, 3f);
                DeixarRastro();
                AcertarJogador((Vector2)transform.position + new Vector2(0f, 0.4f), 0.7f, Mathf.Max(1, Mathf.RoundToInt(dano * 0.6f)));

                if (recargaLascas <= 0f && DistanciaJogador > 1.8f && DistanciaJogador < 6.5f)
                {
                    estado = Estado.Encolhendo;
                    timer = 0.75f;
                    recargaLascas = Random.Range(3.5f, 5f);
                }
                break;

            case Estado.Encolhendo:
                VelocidadeDesejada = Vector2.zero;
                if (JogadorVivo) { direcao = DirecaoJogador; Olhar(direcao); }
                Tocar(encolhendo, 3f, false);
                if (timer <= 0f)
                {
                    AtirarLascas();
                    Recuperar(0.5f);
                }
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(rastejando, 1.5f);
                if (timer <= 0f) estado = Estado.Rastejando;
                break;
        }
    }

    private void DeixarRastro()
    {
        if (Time.time < proximaPoca || VelocidadeDesejada.sqrMagnitude < 0.01f) return;
        proximaPoca = Time.time + intervaloPoca;
        ZonaMasmorra.PocaGrudenta((Vector2)transform.position + new Vector2(0f, 0.1f), poca, visual.sharedMaterial, duracaoPoca, lentidaoPoca);
    }

    private void AtirarLascas()
    {
        // Saem dos cristais das costas, mirando no meio do corpo da jogadora.
        Vector2 origem = (Vector2)transform.position + new Vector2(0f, 0.8f);
        Vector2 mira = (PosicaoJogador - origem).normalized;
        float baseAngulo = Mathf.Atan2(mira.y, mira.x) * Mathf.Rad2Deg;
        int forca = Mathf.Max(1, Mathf.RoundToInt(dano * 0.7f));   // o bando inteiro atira, cada lasca pesa menos
        for (int i = -1; i <= 1; i++)
        {
            float a = (baseAngulo + i * AberturaLeque) * Mathf.Deg2Rad;
            ProjetilMasmorra.Reto(origem, new Vector2(Mathf.Cos(a), Mathf.Sin(a)), 6f, 6.5f, lasca, visual.sharedMaterial, forca, 0.45f);
        }
        EfeitoMasmorra.Anel(origem, new Color(0.7f, 1f, 0.95f, 0.8f), 0.6f, 0.25f);
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }
}
