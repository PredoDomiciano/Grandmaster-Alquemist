using UnityEngine;

// Pangolim Couraça-de-Bronze (Fera Espiritual de 2º Grau, guardião da arena
// do andar 10).
//  - Rolamento Meteoro: enrola, rola em linha reta quicando nas paredes e,
//    depois do 3º quique, fica tonto 2 s (a hora de bater).
//  - Escamas Refletoras: fecha a couraça por 3 s e devolve 30% do dano de
//    cada golpe para o jogador.
//  - Tremor de Couraça (abaixo de 50% da vida): bate no chão e solta uma onda
//    em anel; quem estiver no anel quando ele passa leva dano.
//  - Garrada quando o jogador chega perto.
public class InimigoPangolim : InimigoBase
{
    private enum Estado { Andando, Enrolando, Rolando, Tonto, Guardando, Tremor, Garrada, Recuperando }

    [Header("Movimento")]
    public float velocidadeAndar = 1.3f;
    public float velocidadeRolar = 7.5f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] enrolando;
    public Sprite[] bola;
    public Sprite[] guarda;
    public Sprite[] tonto;

    private const float RaioTremor = 5.5f;
    private const float DuracaoTremor = 0.9f;

    private Estado estado = Estado.Andando;
    private float timer;
    private Vector2 direcao = Vector2.left;
    private int quiques;
    private float recargaRolar = 2.5f;
    private float recargaGuarda = 7f;
    private float recargaTremor = 4f;
    private bool ondaAcertou;
    private bool ondaLancada;

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaRolar -= Time.deltaTime;
        recargaGuarda -= Time.deltaTime;
        recargaTremor -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Andando:
                if (!JogadorVivo)
                {
                    VelocidadeDesejada = Vector2.zero;
                    Tocar(andando, 3f);
                    break;
                }
                direcao = DirecaoJogador;
                Olhar(direcao);
                bool longe = DistanciaJogador > raioDeteccao * 2f;
                VelocidadeDesejada = longe ? Vector2.zero : direcao * velocidadeAndar;
                Tocar(andando, 6f);
                if (longe) break;

                if (DistanciaJogador < 1.9f) Mudar(Estado.Garrada, 0.5f);
                else if (MeiaVida && recargaTremor <= 0f) Mudar(Estado.Tremor, 0.5f + DuracaoTremor);
                else if (recargaRolar <= 0f) Mudar(Estado.Enrolando, 0.6f);
                else if (recargaGuarda <= 0f && DistanciaJogador < 4f) Mudar(Estado.Guardando, 3f);
                break;

            case Estado.Enrolando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(enrolando, 5f, false);
                direcao = DirecaoJogador;
                if (timer <= 0f)
                {
                    quiques = 0;
                    Mudar(Estado.Rolando, 4f);
                }
                break;

            case Estado.Rolando:
                VelocidadeDesejada = direcao * velocidadeRolar;
                Tocar(bola, 16f);
                visual.flipX = direcao.x < 0f;
                // Centro da bola + raio dela + folga do corpo do jogador.
                AcertarJogador(transform.position + new Vector3(0f, 1f, 0f), 2f, Mathf.RoundToInt(dano * 1.2f));
                if (timer <= 0f) Atordoar();
                break;

            case Estado.Tonto:
                VelocidadeDesejada = Vector2.zero;
                Tocar(tonto, 4f);
                if (timer <= 0f)
                {
                    recargaRolar = Random.Range(5f, 7f);
                    Mudar(Estado.Andando, 0f);
                }
                break;

            case Estado.Guardando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(guarda, 6f);
                if (timer <= 0f)
                {
                    recargaGuarda = Random.Range(8f, 11f);
                    Mudar(Estado.Recuperando, 0.4f);
                }
                break;

            case Estado.Tremor:
                VelocidadeDesejada = Vector2.zero;
                Tocar(guarda, 10f);
                // 0,5 s de aviso (couraça acesa) e então a onda corre por 0,9 s.
                float tempoOnda = (0.5f + DuracaoTremor - timer) - 0.5f;
                if (tempoOnda >= 0f && !ondaLancada)
                {
                    ondaLancada = true;
                    EfeitoMasmorra.Anel(transform.position, new Color(1f, 0.6f, 0.25f, 0.9f), RaioTremor, DuracaoTremor);
                }
                if (tempoOnda >= 0f && !ondaAcertou)
                {
                    float raioAgora = RaioTremor * (1f - (1f - tempoOnda / DuracaoTremor) * (1f - tempoOnda / DuracaoTremor));
                    if (JogadorVivo && Mathf.Abs(DistanciaJogador - raioAgora) < 0.6f)
                    {
                        ondaAcertou = AcertarJogador(PosicaoJogador, 1f, Mathf.RoundToInt(dano * 1.3f));
                    }
                }
                if (timer <= 0f)
                {
                    recargaTremor = Random.Range(7f, 9f);
                    Mudar(Estado.Recuperando, 0.5f);
                }
                break;

            case Estado.Garrada:
                VelocidadeDesejada = Vector2.zero;
                Olhar(DirecaoJogador);
                Tocar(andando, 14f);
                if (timer <= 0.15f && timer > 0f)
                {
                    AcertarJogador((Vector2)transform.position + new Vector2(0f, 1f) + DirecaoJogador * 1.2f, 1.6f, dano);
                }
                if (timer <= 0f) Mudar(Estado.Recuperando, 0.6f);
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 3f);
                if (timer <= 0f) Mudar(Estado.Andando, 0f);
                break;
        }
    }

    private void Mudar(Estado novo, float duracao)
    {
        estado = novo;
        timer = duracao;
        ondaAcertou = false;
        ondaLancada = false;
    }

    private void Atordoar()
    {
        Mudar(Estado.Tonto, 2f);
    }

    // Rolando, quica nas paredes (espelha a direção pela normal do contato).
    private void OnCollisionEnter2D(Collision2D colisao)
    {
        if (estado != Estado.Rolando || colisao.collider.isTrigger || colisao.collider.CompareTag("Player")) return;
        quiques++;
        if (quiques >= 3)
        {
            Atordoar();
            return;
        }
        direcao = Vector2.Reflect(direcao, colisao.GetContact(0).normal).normalized;
    }

    // Couraça fechada: devolve 30% de cada golpe.
    protected override void AoSerFerido(int quanto)
    {
        base.AoSerFerido(quanto);
        if (estado == Estado.Guardando && JogadorVivo)
        {
            vidaJogador.TakeDamage(Mathf.Max(1, Mathf.RoundToInt(quanto * 0.3f)));
        }
    }
}
