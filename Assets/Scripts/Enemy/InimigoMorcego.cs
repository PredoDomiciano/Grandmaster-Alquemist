using UnityEngine;

// Morcego Lamento-de-Jade (Fera Espiritual de 1º Grau, em bandos).
//  - Voa (o desenho fica no alto e a sombra no chão) rondando o jogador.
//  - Grito Sônico de Qi: onda que dá um pouco de dano, gasta estamina e
//    interrompe a meditação de quem estiver perto.
//  - Mergulho Sanguessuga: dá um rasante; acertando, rouba vida e se cura.
//    Errando, cai no chão tonto por 1 s.
public class InimigoMorcego : InimigoBase
{
    private enum Estado { Rondando, Mirando, Mergulhando, Caido }

    [Header("Movimento")]
    public float velocidadeVoo = 2.8f;
    public float velocidadeMergulho = 8f;
    public float alturaVoo = 0.9f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] voando;
    public Sprite[] mergulhando;

    private Estado estado = Estado.Rondando;
    private float timer;
    private float recargaMergulho = 2f;
    private float recargaGrito = 4f;
    private Vector2 alvo;
    private Vector2 casa;
    private float fase;
    private float altura;

    protected override void Awake()
    {
        base.Awake();
        fase = Random.value * 10f;
        altura = alturaVoo;
    }

    private void Start()
    {
        casa = transform.position;
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaMergulho -= Time.deltaTime;
        recargaGrito -= Time.deltaTime;
        fase += Time.deltaTime;

        bool vendo = JogadorVivo && DistanciaJogador < raioDeteccao;
        float alturaAlvo = alturaVoo + Mathf.Sin(fase * 5f) * 0.08f;

        switch (estado)
        {
            case Estado.Rondando:
                Tocar(voando, 12f);
                // Sem jogador: voa em volta de onde nasceu. Com jogador: ronda
                // a uns 2,5 de distância, girando em volta dele.
                Vector2 centro = vendo ? PosicaoJogador : casa;
                float raio = vendo ? 2.5f : 1.5f;
                Vector2 ponto = centro + new Vector2(Mathf.Cos(fase * 1.3f), Mathf.Sin(fase * 1.3f)) * raio;
                Vector2 rumo = ponto - (Vector2)transform.position;
                VelocidadeDesejada = Vector2.ClampMagnitude(rumo, 1f) * velocidadeVoo;
                Olhar(vendo ? DirecaoJogador : rumo);

                if (vendo && recargaGrito <= 0f && DistanciaJogador < 4f)
                {
                    Gritar();
                }
                else if (vendo && recargaMergulho <= 0f && DistanciaJogador < 3.5f)
                {
                    estado = Estado.Mirando;
                    timer = 0.45f;
                }
                break;

            case Estado.Mirando:
                // Para no ar e treme: o aviso do mergulho.
                VelocidadeDesejada = Vector2.zero;
                Tocar(voando, 20f);
                alvo = PosicaoJogador;
                Olhar(DirecaoJogador);
                if (timer <= 0f)
                {
                    estado = Estado.Mergulhando;
                    timer = 0.5f;
                }
                break;

            case Estado.Mergulhando:
                Tocar(mergulhando, 8f);
                alturaAlvo = 0.25f;
                Vector2 dir = (alvo - (Vector2)transform.position);
                VelocidadeDesejada = dir.sqrMagnitude > 0.04f ? dir.normalized * velocidadeMergulho : Vector2.zero;
                if (AcertarJogador(transform.position, 0.7f, dano))
                {
                    vida.Curar(dano);
                    estado = Estado.Rondando;
                    recargaMergulho = Random.Range(2.5f, 4f);
                }
                else if (timer <= 0f)
                {
                    estado = Estado.Caido;   // errou: cai tonto
                    timer = 1f;
                }
                break;

            case Estado.Caido:
                VelocidadeDesejada = Vector2.zero;
                Tocar(mergulhando, 4f);
                alturaAlvo = 0.05f;
                if (timer <= 0f)
                {
                    estado = Estado.Rondando;
                    recargaMergulho = Random.Range(3f, 4.5f);
                }
                break;
        }

        altura = Mathf.MoveTowards(altura, alturaAlvo, Time.deltaTime * 4f);
        visual.transform.localPosition = new Vector3(0f, altura, 0f);
    }

    private void Gritar()
    {
        recargaGrito = Random.Range(6f, 8f);
        EfeitoMasmorra.Anel(transform.position + new Vector3(0f, altura, 0f), new Color(0.5f, 1f, 0.75f, 0.8f), 3.5f, 0.5f);
        if (JogadorVivo && DistanciaJogador <= 3.5f)
        {
            // Levar dano tira o jogador da meditação (PlayerHealth.TakeDamage).
            vidaJogador.TakeDamage(Mathf.Max(1, dano / 2));
            vidaJogador.UseToolStamina(Mathf.Min(15, vidaJogador.CurrentStamina));
        }
    }
}
