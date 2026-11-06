using UnityEngine;

// Bicho comum da floresta (lebre, cervo), sem nada de espiritual e neutro.
//  - Pasta e anda à toa, mesmo com o jogador do lado.
//  - Só depois de apanhar vai atrás dele e dá um bote curto, com pouco dano;
//    se o jogador se afastar, esquece a briga.
//  - Muito ferido, desiste e foge.
public class BichoNeutro : InimigoBase
{
    private enum Estado { Pastando, Andando, Perseguindo, Bote, Descansando, Fugindo }

    private const float DuracaoPulo = 0.6f;
    private const float TempoNoAr = 0.38f;

    [Header("Movimento")]
    [Tooltip("Lebre: anda aos pulos, parando entre um e outro.")]
    public bool andaAosPulos;
    public float velocidadePasseio = 2.4f;
    public float velocidadePerseguicao = 3f;
    public float velocidadeFuga = 3.8f;
    public float velocidadeBote = 6f;
    public float distanciaBote = 1.3f;
    [Range(0f, 1f)] public float vidaParaFugir = 0.25f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] pastando;
    public Sprite[] bote;

    private Estado estado = Estado.Pastando;
    private float timer;
    private float tempoPulo;
    private float recargaBote = 0.5f;
    private Vector2 direcao = Vector2.right;
    private bool provocado;

    private bool Ferido => vida.CurrentHealth <= vida.MaxHealth * vidaParaFugir;

    protected override void AoSerFerido(int quanto)
    {
        base.AoSerFerido(quanto);
        provocado = true;
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaBote -= Time.deltaTime;
        if (Ferido) estado = Estado.Fugindo;

        switch (estado)
        {
            case Estado.Pastando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(pastando, 3f);
                if (provocado)
                {
                    estado = Estado.Perseguindo;
                }
                else if (timer <= 0f)
                {
                    direcao = Random.insideUnitCircle.normalized;
                    timer = Random.Range(1.2f, 2.4f);
                    estado = Estado.Andando;
                }
                break;

            case Estado.Andando:
                Mover(direcao, velocidadePasseio);
                if (provocado)
                {
                    estado = Estado.Perseguindo;
                }
                else if (timer <= 0f)
                {
                    timer = Random.Range(1.5f, 3.5f);
                    estado = Estado.Pastando;
                }
                break;

            case Estado.Perseguindo:
                if (!JogadorVivo || DistanciaJogador > raioDeteccao * 1.5f)
                {
                    provocado = false;
                    estado = Estado.Pastando;
                    break;
                }
                // Para a um passo do jogador: sem isto gruda nele e vai empurrando.
                if (DistanciaJogador > distanciaBote)
                {
                    Mover(DirecaoJogador, velocidadePerseguicao);
                }
                else
                {
                    VelocidadeDesejada = Vector2.zero;
                    Olhar(DirecaoJogador);
                    Tocar(pastando, 2f);
                }
                if (DistanciaJogador < distanciaBote + 0.3f && recargaBote <= 0f)
                {
                    estado = Estado.Bote;
                    direcao = DirecaoJogador;
                    Olhar(direcao);
                    timer = 0.28f;
                }
                break;

            case Estado.Bote:
                VelocidadeDesejada = direcao * velocidadeBote;
                Tocar(bote, 8f);
                if (AcertarJogador((Vector2)transform.position + direcao * 0.4f, 0.8f, dano) || timer <= 0f)
                {
                    estado = Estado.Descansando;
                    timer = 0.9f;
                    recargaBote = Random.Range(2.2f, 3.2f);
                }
                break;

            case Estado.Descansando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(pastando, 2f);
                if (timer <= 0f) estado = Estado.Perseguindo;
                break;

            case Estado.Fugindo:
                if (!JogadorVivo || DistanciaJogador > raioDeteccao * 1.6f)
                {
                    VelocidadeDesejada = Vector2.zero;
                    Tocar(pastando, 2f);
                    break;
                }
                Mover(-DirecaoJogador, velocidadeFuga);
                break;
        }
    }

    private void Mover(Vector2 para, float velocidade)
    {
        Olhar(para);
        if (!andaAosPulos)
        {
            VelocidadeDesejada = para * velocidade;
            Tocar(andando, 7f);
            return;
        }

        // Anda só enquanto está no ar: entre um pulo e outro fica parada.
        tempoPulo = Mathf.Repeat(tempoPulo + Time.deltaTime, DuracaoPulo);
        VelocidadeDesejada = tempoPulo < TempoNoAr ? para * velocidade : Vector2.zero;
        Tocar(andando, andando.Length / DuracaoPulo);
    }
}
