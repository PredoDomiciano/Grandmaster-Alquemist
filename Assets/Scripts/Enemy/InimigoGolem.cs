using System.Collections;
using UnityEngine;

// Golem de Jade (andares 21-29, aparece sozinho). Lento e pesado, quase não
// recua ao apanhar.
//  - Soco Rachador: ergue o punho e marca uma faixa no chão na direção da
//    jogadora; soca o chão e uma rachadura de jade corre pela faixa.
//  - Arremesso de Rocha: de longe, marca onde a rocha vai cair e a joga
//    em arco (dá tempo de sair da marca).
public class InimigoGolem : InimigoBase
{
    private enum Estado { Andando, Erguendo, Socando, Mirando, Lancando, Recuperando }

    private const float ComprimentoFaixa = 4.6f;
    private const float LarguraFaixa = 1f;
    private const float RaioRocha = 1.05f;
    private const float VooRocha = 0.75f;
    private static readonly Color CorJade = new Color(0.45f, 1f, 0.7f);

    [Header("Movimento")]
    public float velocidadeAndar = 1.1f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] erguendo;
    public Sprite[] socando;
    public Sprite[] erguendoRocha;
    public Sprite[] lancando;
    public Sprite rocha;
    public Sprite rachadura;

    private Estado estado = Estado.Andando;
    private float timer;
    private Vector2 direcao = Vector2.right;
    private Vector2 alvo;
    private bool golpeDado;
    private float recargaSoco = 1f;
    private float recargaRocha = 2f;

    // Os pés ficam no pivô; o soco e a rachadura saem um pouco à frente.
    private Vector2 Base => (Vector2)transform.position + new Vector2(0f, 0.3f);

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaSoco -= Time.deltaTime;
        recargaRocha -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Andando:
                if (!JogadorVivo || DistanciaJogador > raioDeteccao)
                {
                    VelocidadeDesejada = Vector2.zero;
                    Tocar(andando, 2f);
                    break;
                }
                direcao = DirecaoJogador;
                Olhar(direcao);
                VelocidadeDesejada = DistanciaJogador > 1.4f ? direcao * velocidadeAndar : Vector2.zero;
                Tocar(andando, 5f);
                EscolherAtaque();
                break;

            case Estado.Erguendo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(erguendo, 4f);
                if (timer <= 0f)
                {
                    estado = Estado.Socando;
                    timer = 0.7f;
                    EfeitoMasmorra.Anel(Base + direcao * 1.1f, new Color(0.75f, 0.7f, 0.6f, 0.9f), 1.1f, 0.35f);
                    StartCoroutine(Rachar(Base + direcao * 0.9f, direcao));
                }
                break;

            case Estado.Socando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(socando, 6f, false);
                if (timer <= 0f) Recuperar(0.7f);
                break;

            case Estado.Mirando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(erguendoRocha, 4f);
                if (timer <= 0f)
                {
                    estado = Estado.Lancando;
                    timer = 0.5f;
                    Vector2 mao = (Vector2)transform.position + new Vector2(direcao.x >= 0f ? 1f : -1f, 2.2f);
                    int forca = Mathf.RoundToInt(dano * 1.2f);
                    ProjetilMasmorra.Arco(mao, alvo, 2.2f, VooRocha, rocha, visual.sharedMaterial, ponto =>
                    {
                        EfeitoMasmorra.Anel(ponto, new Color(0.75f, 0.7f, 0.6f, 0.9f), RaioRocha, 0.35f);
                        EfeitoMasmorra.Brotar(ponto, rachadura, 0.7f, visual != null ? visual.sharedMaterial : null);
                        if (this != null && !Morrendo) AcertarJogador(ponto, RaioRocha, forca);
                    });
                }
                break;

            case Estado.Lancando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(lancando, 2f, false);
                if (timer <= 0f) Recuperar(0.6f);
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 2f);
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        if (DistanciaJogador < 2.8f && recargaSoco <= 0f)
        {
            // Soco: a faixa avisa por onde a rachadura vai correr.
            estado = Estado.Erguendo;
            timer = 0.85f;
            recargaSoco = Random.Range(2.8f, 3.6f);
            EfeitoMasmorra.Faixa(Base + direcao * 0.9f, Base + direcao * (0.9f + ComprimentoFaixa), LarguraFaixa, CorJade, timer + 0.25f);
        }
        else if (DistanciaJogador > 3.2f && DistanciaJogador < 7.5f && recargaRocha <= 0f)
        {
            // Pedrada: a marca fica até a rocha cair.
            estado = Estado.Mirando;
            timer = 0.55f;
            recargaRocha = Random.Range(3.5f, 4.5f);
            alvo = PosicaoJogador;
            EfeitoMasmorra.Marca(alvo, CorJade, RaioRocha, timer + VooRocha);
        }
    }

    // A rachadura de jade corre pela faixa, um pedaço por vez.
    private IEnumerator Rachar(Vector2 de, Vector2 dir)
    {
        // Espera o miolo do aviso chegar na ponta.
        yield return new WaitForSeconds(0.2f);
        int forca = Mathf.RoundToInt(dano * 1.3f);
        for (float d = 0.3f; d <= ComprimentoFaixa; d += 0.55f)
        {
            if (Morrendo) yield break;
            Vector2 p = de + dir * d;
            EfeitoMasmorra.Brotar(p, rachadura, 0.75f, visual.sharedMaterial);
            AcertarJogador(p, LarguraFaixa * 0.6f, forca);
            yield return new WaitForSeconds(0.045f);
        }
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }
}
