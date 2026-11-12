using UnityEngine;

// Jiangshi (andares 91-99, bando). Morto saltador: só anda pulando, com os
// braços esticados.
//  - Saltos em Linha: marca uma linha reta até a jogadora e vem por ela em 3
//    pulos; cada pouso machuca quem está embaixo.
//  - Talismã: acertar o rosto (de frente) arranca o talismã da testa. Sem
//    ele o jiangshi trava no lugar por 3 segundos (hora de bater) e depois
//    cola outro.
public class InimigoJiangshi : InimigoBase
{
    private enum Estado { Pulando, MirandoLinha, SaltosEmLinha, Travado, Recuperando }

    private const float ComprimentoLinha = 5f, LarguraLinha = 1f;
    private const float RaioPouso = 0.8f;
    private const float DuracaoPulo = 0.32f;
    private static readonly Color CorAviso = new Color(0.95f, 0.85f, 0.4f);
    private static readonly Color CorPouso = new Color(0.75f, 0.8f, 1f, 0.85f);

    [Header("Movimento")]
    public float distanciaPulo = 1.1f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] parado;
    public Sprite[] saltando;
    public Sprite[] semTalisma;
    public Sprite talisma;

    // Os pulos em linha do bando têm uma folga entre eles.
    private static float proximaLinhaDoBando;

    private Estado estado = Estado.Pulando;
    private float timer, recargaLinha, recargaTalisma, tempoPulo = -1f, esperaPulo;
    private int pulosFaltando;
    private Vector2 inicioPulo, fimPulo, rumoLinha;

    protected override void Awake()
    {
        base.Awake();
        recargaLinha = Random.Range(2f, 4f);
        esperaPulo = Random.Range(0f, 0.6f);
    }

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaLinha -= Time.deltaTime;
        recargaTalisma -= Time.deltaTime;
        esperaPulo -= Time.deltaTime;

        // Pulo em andamento: anda pelo chão e o desenho faz o arco.
        bool noAr = AndarPulo(out bool pousou);

        switch (estado)
        {
            case Estado.Pulando:
                if (noAr) break;
                Tocar(parado, 1f);
                VelocidadeDesejada = Vector2.zero;
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) break;
                Olhar(DirecaoJogador);

                if (recargaLinha <= 0f && Time.time >= proximaLinhaDoBando && DistanciaJogador < 6f)
                {
                    estado = Estado.MirandoLinha;
                    timer = 0.7f;
                    proximaLinhaDoBando = Time.time + 1.2f;
                    recargaLinha = Random.Range(4f, 6f);
                    rumoLinha = DirecaoJogador;
                    Vector2 de = transform.position;
                    EfeitoMasmorra.Faixa(de, de + rumoLinha * ComprimentoLinha, LarguraLinha, CorAviso, timer);
                }
                else if (esperaPulo <= 0f && DistanciaJogador > 0.9f)
                {
                    // Pulinho em direção a ela.
                    esperaPulo = Random.Range(0.35f, 0.55f);
                    ComecarPulo((Vector2)transform.position + DirecaoJogador * distanciaPulo);
                }
                break;

            case Estado.MirandoLinha:
                Tocar(parado, 1f);
                VelocidadeDesejada = Vector2.zero;
                Olhar(rumoLinha);
                if (timer <= 0f)
                {
                    estado = Estado.SaltosEmLinha;
                    pulosFaltando = 3;
                    ProximoPuloDaLinha();
                }
                break;

            case Estado.SaltosEmLinha:
                if (pousou)
                {
                    EfeitoMasmorra.Anel(transform.position, CorPouso, RaioPouso, 0.25f);
                    if (JogadorVivo && Vector2.Distance(Pes, transform.position) <= RaioPouso)
                        ProjetilMasmorra.Ferir(dano);
                    if (pulosFaltando > 0) ProximoPuloDaLinha();
                    else Recuperar(0.6f);
                }
                break;

            case Estado.Travado:
                // Sem o talismã: parado, tremendo de leve.
                Tocar(semTalisma, 1f);
                VelocidadeDesejada = Vector2.zero;
                visual.transform.localPosition = new Vector3(Random.Range(-0.03f, 0.03f), 0f, 0f);
                if (timer <= 0f)
                {
                    visual.transform.localPosition = Vector3.zero;
                    EfeitoMasmorra.Anel(transform.position + new Vector3(0f, 1.6f, 0f), CorAviso, 0.5f, 0.3f);
                    Recuperar(0.4f);
                }
                break;

            case Estado.Recuperando:
                if (noAr) break;
                Tocar(parado, 1f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f) estado = Estado.Pulando;
                break;
        }
    }

    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    private void ProximoPuloDaLinha()
    {
        pulosFaltando--;
        ComecarPulo((Vector2)transform.position + rumoLinha * (ComprimentoLinha / 3f));
    }

    private void ComecarPulo(Vector2 destino)
    {
        inicioPulo = transform.position;
        fimPulo = destino;
        tempoPulo = 0f;
        Tocar(saltando, 1f);
    }

    // Move pelo chão em linha reta e sobe o desenho num arco. Devolve se
    // ainda está no ar; "pousou" fica true no quadro em que chegou.
    private bool AndarPulo(out bool pousou)
    {
        pousou = false;
        if (tempoPulo < 0f) return false;
        tempoPulo += Time.deltaTime;
        float t = Mathf.Clamp01(tempoPulo / DuracaoPulo);
        VelocidadeDesejada = (fimPulo - inicioPulo) / DuracaoPulo;
        visual.transform.localPosition = new Vector3(0f, Mathf.Sin(t * Mathf.PI) * 0.45f, 0f);
        if (t >= 1f)
        {
            tempoPulo = -1f;
            VelocidadeDesejada = Vector2.zero;
            visual.transform.localPosition = Vector3.zero;
            Tocar(parado, 1f);
            pousou = true;
            return false;
        }
        return true;
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoSerFerido(int quanto)
    {
        base.AoSerFerido(quanto);
        if (estado == Estado.Travado || recargaTalisma > 0f || !JogadorVivo) return;
        // De frente = a jogadora está do lado para onde ele olha.
        bool olhaDireita = !visual.flipX;
        bool deFrente = (PosicaoJogador.x > transform.position.x) == olhaDireita;
        if (!deFrente) return;

        recargaTalisma = 6f;
        estado = Estado.Travado;
        timer = 3f;
        tempoPulo = -1f;
        VelocidadeDesejada = Vector2.zero;
        Tocar(semTalisma, 1f);
        SoltarTalisma();
    }

    // O talismã voa da testa e cai no chão ao lado.
    private void SoltarTalisma()
    {
        var go = new GameObject("Talisma Caido");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = talisma;
        sr.sortingOrder = visual.sortingOrder;
        sr.sharedMaterial = visual.sharedMaterial;
        Vector2 de = (Vector2)transform.position + new Vector2(0f, 1.7f);
        Vector2 ate = (Vector2)transform.position + new Vector2(visual.flipX ? 0.8f : -0.8f, 0.05f);
        go.AddComponent<TalismaCaindo>().Comecar(de, ate);
        Destroy(go, 3f);
    }

    protected override void AoMorrer()
    {
        visual.transform.localPosition = Vector3.zero;
        base.AoMorrer();
    }
}
