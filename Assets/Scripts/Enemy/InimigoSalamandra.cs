using UnityEngine;

// Salamandra de Lava (andares 41-49, sozinha). Fica a uma distância média e
// ataca de longe:
//  - Bola de Fogo: a garganta acende, marca o chão onde a jogadora está e
//    cospe uma bola em arco; onde cai fica brasa por alguns segundos.
//  - Rastro de Brasa: marca uma faixa no chão e dispara por ela, deixando um
//    rastro de brasa que queima quem passar.
public class InimigoSalamandra : InimigoBase
{
    private enum Estado { Andando, Mirando, AvisoCorrida, Correndo, Recuperando }

    private const float DistanciaBoa = 4.5f;
    private const float RaioBola = 0.95f;
    private const float AlcanceCorrida = 6.5f;
    private static readonly Color CorAviso = new Color(1f, 0.5f, 0.25f);
    private static readonly Color CorFogo = new Color(1f, 0.6f, 0.2f, 0.9f);

    [Header("Movimento")]
    public float velocidadeAndar = 1.6f;
    public float velocidadeCorrida = 8f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] bocaAcesa;
    public Sprite[] correndo;
    public Sprite bolaFogo;
    public Sprite brasa;

    private Estado estado = Estado.Andando;
    private float timer, recargaBola = 1.5f, recargaCorrida = 4f, proximaBrasa, proximaChecagem;
    private Vector2 alvo, direcaoCorrida, ultimaPosicao;

    private int Lado => visual.flipX ? -1 : 1;
    private Vector2 Boca => (Vector2)transform.position + new Vector2(Lado * 1.1f, 0.55f);
    private int Queima => Mathf.Max(1, Mathf.RoundToInt(dano * 0.12f));

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaBola -= Time.deltaTime;
        recargaCorrida -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Andando:
                Tocar(andando, 5f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) { VelocidadeDesejada = Vector2.zero; break; }
                Olhar(DirecaoJogador);
                // Mantém distância: chega perto se está longe, recua se está colada.
                float dist = DistanciaJogador;
                VelocidadeDesejada = dist > DistanciaBoa + 0.5f ? DirecaoJogador * velocidadeAndar
                    : dist < DistanciaBoa - 1.5f ? -DirecaoJogador * velocidadeAndar * 0.8f : Vector2.zero;
                EscolherAtaque();
                break;

            case Estado.Mirando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(bocaAcesa, 1f);
                if (timer <= 0f) Cuspir();
                break;

            case Estado.AvisoCorrida:
                VelocidadeDesejada = Vector2.zero;
                Tocar(correndo, 3f);
                if (timer <= 0f)
                {
                    estado = Estado.Correndo;
                    timer = AlcanceCorrida / velocidadeCorrida;
                    ultimaPosicao = transform.position;
                    proximaChecagem = Time.time + 0.15f;
                    proximaBrasa = 0f;
                }
                break;

            case Estado.Correndo:
                Tocar(correndo, 12f);
                VelocidadeDesejada = direcaoCorrida * velocidadeCorrida;
                AcertarJogador((Vector2)transform.position + new Vector2(0f, 0.4f), 0.9f, dano);
                if (Time.time >= proximaBrasa)
                {
                    proximaBrasa = Time.time + 0.12f;
                    ZonaMasmorra.Brasa((Vector2)transform.position + new Vector2(0f, 0.1f), brasa, visual.sharedMaterial, 4f, Queima);
                }
                if (Time.time >= proximaChecagem)
                {
                    // Bateu na parede: para antes.
                    if (Vector2.Distance(transform.position, ultimaPosicao) < velocidadeCorrida * 0.15f * 0.3f) timer = 0f;
                    ultimaPosicao = transform.position;
                    proximaChecagem = Time.time + 0.15f;
                }
                if (timer <= 0f) Recuperar(0.7f);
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
        if (recargaCorrida <= 0f && DistanciaJogador < 6f)
        {
            estado = Estado.AvisoCorrida;
            timer = 0.65f;
            recargaCorrida = Random.Range(5f, 7f);
            direcaoCorrida = DirecaoJogador;
            Olhar(direcaoCorrida);
            Vector2 de = transform.position;
            EfeitoMasmorra.Faixa(de, de + direcaoCorrida * AlcanceCorrida, 1f, CorAviso, timer);
        }
        else if (recargaBola <= 0f && DistanciaJogador < 8f)
        {
            estado = Estado.Mirando;
            timer = 0.6f;
            recargaBola = Random.Range(2.6f, 3.6f);
            alvo = PosicaoJogador - new Vector2(0f, 0.4f);   // nos pés dela
            EfeitoMasmorra.Marca(alvo, CorAviso, RaioBola, timer + 0.7f);
        }
    }

    private void Cuspir()
    {
        int forca = dano, queima = Queima;
        Sprite chao = brasa;
        Material mat = visual.sharedMaterial;
        ProjetilMasmorra.Arco(Boca, alvo, 1.6f, 0.7f, bolaFogo, mat, ponto =>
        {
            EfeitoMasmorra.Anel(ponto, CorFogo, RaioBola, 0.35f);
            Transform j = ProjetilMasmorra.Jogadora;
            if (j != null && Vector2.Distance((Vector2)j.position + new Vector2(0f, -0.9f), ponto) <= RaioBola)
                ProjetilMasmorra.Ferir(forca);
            ZonaMasmorra.Brasa(ponto, chao, mat, 4f, queima);
        });
        Recuperar(0.5f);
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }
}
