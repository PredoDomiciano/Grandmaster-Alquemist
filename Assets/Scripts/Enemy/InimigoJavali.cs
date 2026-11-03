using UnityEngine;

// Javali Presa-de-Ferro (Fera Espiritual de 1º Grau, andares 1-9).
//  - Passeia até ver o jogador; então persegue.
//  - Investida de Presas de Ferro: raspa o chão (aviso de 1 s, crista acesa),
//    trava a direção e dispara. Acertando: 1,5x o dano. Batendo na parede:
//    fica tonto 1,5 s (a hora de bater nele).
//  - De perto, dá uma chifrada rápida.
//  - Fúria da Crista (abaixo de 30% da vida): mais rápido e investe duas
//    vezes seguidas.
public class InimigoJavali : InimigoBase
{
    private enum Estado { Passeando, Perseguindo, Preparando, Investindo, Tonto, Chifrada, Recuperando }

    [Header("Movimento")]
    public float velocidadePasseio = 1.2f;
    public float velocidadePerseguicao = 2.3f;
    public float velocidadeInvestida = 8.5f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] preparando;
    public Sprite[] investindo;
    public Sprite[] tonto;

    private Estado estado = Estado.Passeando;
    private float timer;
    private Vector2 direcao = Vector2.right;
    private float recargaInvestida = 1.5f;
    private int investidasRestantes;
    private bool bateuParede;

    private bool EmFuria => vida.CurrentHealth <= vida.MaxHealth * 0.3f;

    protected override void Pensar()
    {
        recargaInvestida -= Time.deltaTime;
        timer -= Time.deltaTime;
        float furia = EmFuria ? 1.35f : 1f;

        switch (estado)
        {
            case Estado.Passeando:
                if (timer <= 0f)
                {
                    direcao = Random.insideUnitCircle.normalized;
                    timer = Random.Range(1.5f, 3f);
                }
                VelocidadeDesejada = direcao * velocidadePasseio;
                Olhar(direcao);
                Tocar(andando, 6f);
                if (JogadorVivo && DistanciaJogador < raioDeteccao) estado = Estado.Perseguindo;
                break;

            case Estado.Perseguindo:
                if (!JogadorVivo || DistanciaJogador > raioDeteccao * 1.6f)
                {
                    estado = Estado.Passeando;
                    break;
                }
                direcao = DirecaoJogador;
                VelocidadeDesejada = direcao * velocidadePerseguicao * furia;
                Olhar(direcao);
                Tocar(andando, 9f * furia);

                if (DistanciaJogador < 1.3f)
                {
                    IniciarChifrada();
                }
                else if (recargaInvestida <= 0f && DistanciaJogador < 5.5f)
                {
                    investidasRestantes = EmFuria ? 2 : 1;
                    IniciarPreparo(1f);
                }
                break;

            case Estado.Preparando:
                VelocidadeDesejada = Vector2.zero;
                direcao = DirecaoJogador;   // mira até o último instante
                Olhar(direcao);
                Tocar(preparando, 6f);
                if (timer <= 0f)
                {
                    estado = Estado.Investindo;
                    timer = 0.85f;
                    bateuParede = false;
                }
                break;

            case Estado.Investindo:
                VelocidadeDesejada = direcao * velocidadeInvestida * furia;
                Tocar(investindo, 14f);
                if (AcertarJogador((Vector2)transform.position + direcao * 0.6f, 0.9f, Mathf.RoundToInt(dano * 1.5f)))
                {
                    TerminarInvestida(false);
                    break;
                }
                if (bateuParede)
                {
                    TerminarInvestida(true);
                }
                else if (timer <= 0f)
                {
                    TerminarInvestida(false);
                }
                break;

            case Estado.Tonto:
                VelocidadeDesejada = Vector2.zero;
                Tocar(tonto, 5f);
                if (timer <= 0f) estado = Estado.Perseguindo;
                break;

            case Estado.Chifrada:
                VelocidadeDesejada = Vector2.zero;
                Tocar(preparando, 10f);
                if (timer <= 0.1f && timer > 0f)
                {
                    AcertarJogador((Vector2)transform.position + direcao * 0.7f, 1f, dano);
                }
                if (timer <= 0f)
                {
                    estado = Estado.Recuperando;
                    timer = 0.6f;
                }
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 4f);
                if (timer <= 0f) estado = Estado.Perseguindo;
                break;
        }
    }

    // Na investida, trombar em algo que não é o jogador nem outro bicho
    // (parede, rocha, minério) deixa o javali tonto.
    private void OnCollisionEnter2D(Collision2D colisao) => VerificarBatida(colisao);
    private void OnCollisionStay2D(Collision2D colisao) => VerificarBatida(colisao);

    private void VerificarBatida(Collision2D colisao)
    {
        if (estado != Estado.Investindo || colisao.collider.isTrigger) return;
        if (colisao.collider.CompareTag("Player") || colisao.collider.GetComponentInParent<EnemyHealth>() != null) return;
        bateuParede = true;
    }

    private void IniciarPreparo(float duracao)
    {
        estado = Estado.Preparando;
        timer = duracao;
    }

    private void IniciarChifrada()
    {
        estado = Estado.Chifrada;
        direcao = DirecaoJogador;
        Olhar(direcao);
        timer = 0.45f;
    }

    private void TerminarInvestida(bool bateu)
    {
        investidasRestantes--;
        if (bateu)
        {
            estado = Estado.Tonto;
            timer = 1.5f;
            recargaInvestida = 3f;
            return;
        }
        if (investidasRestantes > 0)
        {
            IniciarPreparo(0.45f);   // segunda investida da fúria, aviso mais curto
            return;
        }
        estado = Estado.Recuperando;
        timer = 0.7f;
        recargaInvestida = Random.Range(2.5f, 4f);
    }
}
