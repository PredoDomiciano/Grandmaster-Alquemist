using System.Collections.Generic;
using UnityEngine;

// Escorpião Rei de Jade (Fera Espiritual de 3º Grau, guardião da arena do
// andar 20).
//  - Pinçadas: de perto, dois golpes seguidos.
//  - Ferrão de Jade: marca o chão onde o jogador está e crava o ferrão ali
//    0,8 s depois (dá para sair da marca).
//  - Toca Subterrânea: se enterra (não leva dano), corre por baixo da terra
//    até o jogador e sai de baixo dele; uma marca avisa meio segundo antes.
//  - Espinhos de Jade (abaixo de 50% da vida): cinco marcas em volta do
//    jogador; espinhos de jade brotam delas.
public class InimigoEscorpiao : InimigoBase
{
    private enum Estado { Andando, Pincas, Ferrao, Cavando, Enterrado, Emergindo, Espinhos, Recuperando }

    private const float RaioFerrao = 1f;
    private const float RaioEmergir = 1.6f;
    private const float RaioEspinho = 0.9f;

    [Header("Movimento")]
    public float velocidadeAndar = 1.6f;
    public float velocidadeEnterrado = 4.5f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] pincas;
    public Sprite[] ferraoPreparo;
    public Sprite[] ferraoGolpe;
    public Sprite[] cavando;
    public Sprite[] monte;
    public Sprite[] emergindo;
    public Sprite espinho;

    private Estado estado = Estado.Andando;
    private float timer;
    private Vector2 direcao = Vector2.left;
    private Vector2 alvo;
    private bool golpeDado, segundoGolpe, avisoDado;
    private float recargaPincas = 1f;
    private float recargaFerrao = 2.5f;
    private float recargaCavar = 7f;
    private float recargaEspinhos = 3f;
    private readonly List<Vector2> pontosEspinho = new List<Vector2>();

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaPincas -= Time.deltaTime;
        recargaFerrao -= Time.deltaTime;
        recargaCavar -= Time.deltaTime;
        recargaEspinhos -= Time.deltaTime;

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
                VelocidadeDesejada = DistanciaJogador > 1.6f ? direcao * velocidadeAndar : Vector2.zero;
                Tocar(andando, 7f);
                EscolherAtaque();
                break;

            case Estado.Pincas:
                VelocidadeDesejada = Vector2.zero;
                Tocar(pincas, 6f);
                Vector2 ponta = (Vector2)transform.position + direcao * 1.1f + new Vector2(0f, 0.5f);
                if (!golpeDado && timer <= 0.4f)
                {
                    golpeDado = true;
                    AcertarJogador(ponta, 1.2f, dano);
                }
                if (!segundoGolpe && timer <= 0.05f)
                {
                    segundoGolpe = true;
                    AcertarJogador(ponta, 1.2f, dano);   // o 2º só pega se o 1º errou (meio segundo entre acertos)
                }
                if (timer <= 0f) Recuperar(0.5f);
                break;

            case Estado.Ferrao:
                VelocidadeDesejada = Vector2.zero;
                if (timer > 0.15f)
                {
                    Tocar(ferraoPreparo, 4f);
                }
                else
                {
                    Tocar(ferraoGolpe, 1f);
                    if (!golpeDado)
                    {
                        golpeDado = true;
                        EfeitoMasmorra.Anel(alvo, new Color(0.45f, 1f, 0.7f, 0.9f), RaioFerrao, 0.3f);
                        AcertarJogador(alvo, RaioFerrao, Mathf.RoundToInt(dano * 1.5f));
                    }
                }
                if (timer <= -0.35f) Recuperar(0.6f);
                break;

            case Estado.Cavando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(cavando, 5f);
                if (timer <= 0f)
                {
                    estado = Estado.Enterrado;
                    timer = 2.2f;
                    vida.Invulneravel = true;
                }
                break;

            case Estado.Enterrado:
                Tocar(monte, 8f);
                if (JogadorVivo) direcao = DirecaoJogador;
                bool chegou = !JogadorVivo || DistanciaJogador < 0.9f || timer <= 0f;
                VelocidadeDesejada = chegou ? Vector2.zero : direcao * velocidadeEnterrado;
                if (chegou)
                {
                    estado = Estado.Emergindo;
                    timer = 1.1f;
                    avisoDado = false;
                    golpeDado = false;
                }
                break;

            case Estado.Emergindo:
                VelocidadeDesejada = Vector2.zero;
                if (!avisoDado)
                {
                    avisoDado = true;
                    EfeitoMasmorra.Marca(transform.position, new Color(0.45f, 1f, 0.7f), RaioEmergir, 0.5f);
                }
                if (timer > 0.6f)
                {
                    Tocar(monte, 14f);   // a terra treme antes de ele sair
                }
                else
                {
                    Tocar(emergindo, 4f, false);
                    if (!golpeDado)
                    {
                        golpeDado = true;
                        vida.Invulneravel = false;
                        EfeitoMasmorra.Anel(transform.position, new Color(0.75f, 0.6f, 0.4f, 0.9f), RaioEmergir, 0.4f);
                        AcertarJogador(transform.position, RaioEmergir, Mathf.RoundToInt(dano * 1.3f));
                    }
                }
                if (timer <= 0f) Recuperar(0.8f);
                break;

            case Estado.Espinhos:
                VelocidadeDesejada = Vector2.zero;
                Tocar(ferraoPreparo, 6f);
                if (!golpeDado && timer <= 0f)
                {
                    golpeDado = true;
                    foreach (Vector2 p in pontosEspinho)
                    {
                        EfeitoMasmorra.Brotar(p, espinho, 0.9f, visual.sharedMaterial);
                        AcertarJogador(p, RaioEspinho, dano);
                    }
                }
                if (timer <= -0.4f) Recuperar(0.5f);
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 3f);
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        if (MeiaVida && recargaEspinhos <= 0f)
        {
            estado = Estado.Espinhos;
            timer = 1f;
            golpeDado = false;
            recargaEspinhos = 7f;
            pontosEspinho.Clear();
            pontosEspinho.Add(PosicaoJogador);
            float giro = Random.Range(0f, 90f);
            for (int i = 0; i < 4; i++)
            {
                float a = (giro + i * 90f) * Mathf.Deg2Rad;
                pontosEspinho.Add(PosicaoJogador + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 1.9f);
            }
            foreach (Vector2 p in pontosEspinho)
            {
                EfeitoMasmorra.Marca(p, new Color(0.45f, 1f, 0.7f), RaioEspinho, 1f);
            }
        }
        else if (DistanciaJogador < 1.8f && recargaPincas <= 0f)
        {
            estado = Estado.Pincas;
            timer = 0.75f;
            golpeDado = segundoGolpe = false;
            recargaPincas = 1.4f;
        }
        else if (recargaCavar <= 0f && DistanciaJogador > 2.5f)
        {
            estado = Estado.Cavando;
            timer = 0.6f;
            recargaCavar = Random.Range(9f, 12f);
        }
        else if (recargaFerrao <= 0f && DistanciaJogador < 6f)
        {
            estado = Estado.Ferrao;
            timer = 0.8f;
            golpeDado = false;
            alvo = PosicaoJogador;
            recargaFerrao = Random.Range(2.5f, 3.5f);
            EfeitoMasmorra.Marca(alvo, new Color(0.45f, 1f, 0.7f), RaioFerrao, 0.65f);
        }
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoMorrer()
    {
        vida.Invulneravel = false;
        base.AoMorrer();
    }
}
