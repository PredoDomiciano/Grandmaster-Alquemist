using System.Collections;
using UnityEngine;

// Rato de Brasa (andares 41-49, bando de 3 a 4). Rápido e fraco:
//  - Mordida Veloz: o bando corre em volta da jogadora; um de cada vez marca
//    o chão, salta, morde e volta correndo para trás.
//  - Estouro de Faíscas: ao morrer pisca, marca o chão em volta, estoura em
//    faíscas e deixa brasa por pouco tempo (não mate o rato colada nele).
public class InimigoRatoBrasa : InimigoBase
{
    private enum Estado { Correndo, Mirando, Saltando, Voltando }

    private const float RaioRoda = 2.4f;
    private const float RaioEstouro = 1.4f;
    private const float TempoEstouro = 0.8f;
    private static readonly Color CorAviso = new Color(1f, 0.5f, 0.25f);

    [Header("Movimento")]
    public float velocidade = 4.4f;
    public float velocidadeSalto = 11f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] correndo;
    public Sprite[] saltando;
    public Sprite[] piscando;
    public Sprite brasa;
    public Sprite faisca;

    // Só um rato do bando salta por vez (o resto continua rodando).
    private static float proximoSaltoDoBando;

    private Estado estado = Estado.Correndo;
    private float timer, angulo, sentido, recargaSalto;
    private Vector2 alvo, direcaoSalto;

    protected override void Awake()
    {
        base.Awake();
        angulo = Random.Range(0f, 360f);
        sentido = Random.value < 0.5f ? -1f : 1f;
        recargaSalto = Random.Range(1f, 2.5f);
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaSalto -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Correndo:
                Tocar(correndo, 10f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                // Roda em volta da jogadora (o bando fica em fila no mesmo círculo).
                angulo += sentido * 70f * Time.deltaTime;
                float a = angulo * Mathf.Deg2Rad;
                Vector2 ponto = PosicaoJogador + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * RaioRoda;
                Vector2 ir = ponto - (Vector2)transform.position;
                VelocidadeDesejada = ir.sqrMagnitude > 0.04f ? ir.normalized * velocidade : Vector2.zero;
                Olhar(VelocidadeDesejada);
                if (recargaSalto <= 0f && DistanciaJogador < RaioRoda + 1.2f && Time.time >= proximoSaltoDoBando)
                {
                    estado = Estado.Mirando;
                    timer = 0.35f;
                    proximoSaltoDoBando = Time.time + 0.8f;
                    alvo = PosicaoJogador - new Vector2(0f, 0.4f);
                    EfeitoMasmorra.Marca(alvo, CorAviso, 0.6f, timer);
                }
                break;

            case Estado.Mirando:
                VelocidadeDesejada = Vector2.zero;
                Olhar(alvo - (Vector2)transform.position);
                Tocar(correndo, 3f);
                if (timer <= 0f)
                {
                    estado = Estado.Saltando;
                    direcaoSalto = (alvo - (Vector2)transform.position).normalized;
                    timer = Mathf.Min(0.35f, Vector2.Distance(transform.position, alvo) / velocidadeSalto + 0.05f);
                }
                break;

            case Estado.Saltando:
                Tocar(saltando, 1f);
                VelocidadeDesejada = direcaoSalto * velocidadeSalto;
                if (AcertarJogador((Vector2)transform.position + new Vector2(0f, 0.3f), 0.75f, dano)) timer = 0f;
                if (timer <= 0f)
                {
                    estado = Estado.Voltando;
                    timer = 0.5f;
                    recargaSalto = Random.Range(2.5f, 4f);
                }
                break;

            case Estado.Voltando:
                Tocar(correndo, 12f);
                VelocidadeDesejada = -direcaoSalto * velocidade * 1.2f;
                Olhar(VelocidadeDesejada);
                if (timer <= 0f) estado = Estado.Correndo;
                break;
        }
    }

    protected override void AoMorrer()
    {
        base.AoMorrer();
        StopAllCoroutines();   // em vez de tombar, estoura
        visual.transform.localRotation = Quaternion.identity;
        StartCoroutine(Estourar());
    }

    private IEnumerator Estourar()
    {
        Vector2 centro = (Vector2)transform.position + new Vector2(0f, 0.1f);
        EfeitoMasmorra.Marca(centro, CorAviso, RaioEstouro, TempoEstouro);
        for (float t = 0f; t < TempoEstouro; t += Time.deltaTime)
        {
            // Pisca cada vez mais rápido.
            bool aceso = Mathf.Repeat(t * (6f + t * 14f), 1f) < 0.5f;
            visual.sprite = aceso ? piscando[0] : correndo[0];
            visual.color = corBase;
            yield return null;
        }

        EfeitoMasmorra.Anel(centro, new Color(1f, 0.6f, 0.2f, 0.95f), RaioEstouro, 0.35f);
        Transform j = ProjetilMasmorra.Jogadora;
        if (j != null && Vector2.Distance((Vector2)j.position + new Vector2(0f, -0.9f), centro) <= RaioEstouro)
            ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 1.5f));
        int forca = Mathf.Max(1, Mathf.RoundToInt(dano * 0.3f));
        for (int i = 0; i < 6; i++)
        {
            float a = (i * 60f + Random.Range(-15f, 15f)) * Mathf.Deg2Rad;
            Vector2 d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            ProjetilMasmorra.Reto(centro + d * 0.3f, d, 7f, 1.8f, faisca, visual.sharedMaterial, forca, 0.3f);
        }
        ZonaMasmorra.Brasa(centro, brasa, visual.sharedMaterial, 2.5f, Mathf.Max(1, Mathf.RoundToInt(dano * 0.15f)));
        Destroy(gameObject);
    }
}
