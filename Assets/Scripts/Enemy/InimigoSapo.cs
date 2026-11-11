using UnityEngine;

// Sapo Venenoso (andares 61-69, sozinho). Fica longe, pulando:
//  - Língua Chicote: incha o papo, marca uma faixa fina até ela, a língua
//    estica e, se pegar, dá dano e puxa a jogadora para perto dele.
//  - Cusparada Tóxica: marca o chão onde ela está, cospe uma bola em arco
//    e deixa uma poça tóxica (veneno + toxina) onde cair.
public class InimigoSapo : InimigoBase
{
    private enum Estado { Parado, Pulando, MirandoLingua, Lingua, Cuspindo, Recuperando }

    private const float DistanciaBoa = 4f;
    private const float AlcanceLingua = 5.5f;
    private const float LarguraLingua = 0.55f;
    private static readonly Color CorAviso = new Color(1f, 0.45f, 0.6f);
    private static readonly Color CorToxica = new Color(0.6f, 1f, 0.3f);
    private static readonly Color CorLingua = new Color(0.92f, 0.43f, 0.55f);

    [Header("Movimento")]
    public float velocidadePulo = 4.5f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] parado;
    public Sprite[] pulando;
    public Sprite[] garganta;
    public Sprite[] lingua;
    public Sprite bolaToxica;

    private Estado estado = Estado.Parado;
    private float timer, recargaPulo = 0.8f, recargaLingua = 2f, recargaCuspe = 3.5f;
    private bool golpeDado;
    private Vector2 direcao, alvo;
    private SpriteRenderer linguaSr;

    private Vector2 Boca => (Vector2)transform.position + new Vector2(visual.flipX ? -0.7f : 0.7f, 0.45f);
    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaPulo -= Time.deltaTime;
        recargaLingua -= Time.deltaTime;
        recargaCuspe -= Time.deltaTime;
        if (estado != Estado.Pulando) visual.transform.localPosition = Vector3.zero;

        switch (estado)
        {
            case Estado.Parado:
                VelocidadeDesejada = Vector2.zero;
                Tocar(parado, 1f);
                if (!JogadorVivo || DistanciaJogador > raioDeteccao) break;
                Olhar(DirecaoJogador);
                float dist = DistanciaJogador;
                if (recargaLingua <= 0f && dist > 1.5f && dist < AlcanceLingua - 0.3f)
                {
                    estado = Estado.MirandoLingua;
                    timer = 0.6f;
                    golpeDado = false;
                    recargaLingua = Random.Range(3.5f, 5f);
                    direcao = DirecaoJogador;
                    EfeitoMasmorra.Faixa(Boca - new Vector2(0f, 0.4f), Boca - new Vector2(0f, 0.4f) + direcao * AlcanceLingua,
                        LarguraLingua, CorAviso, timer);
                }
                else if (recargaCuspe <= 0f && dist > 2f)
                {
                    estado = Estado.Cuspindo;
                    timer = 0.55f;
                    golpeDado = false;
                    recargaCuspe = Random.Range(4f, 5.5f);
                    alvo = Pes;
                    EfeitoMasmorra.Marca(alvo, CorToxica, 0.9f, timer + 0.7f);
                }
                else if (recargaPulo <= 0f && (dist < DistanciaBoa - 1f || dist > DistanciaBoa + 1.5f))
                {
                    // Pula para ficar a uma distância boa (nem perto, nem longe).
                    estado = Estado.Pulando;
                    timer = 0.4f;
                    Vector2 fuga = dist < DistanciaBoa ? -DirecaoJogador : DirecaoJogador;
                    direcao = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f)) * fuga);
                    Olhar(direcao);
                }
                break;

            case Estado.Pulando:
                Tocar(pulando, 1f);
                VelocidadeDesejada = direcao * velocidadePulo;
                visual.transform.localPosition = new Vector3(0f, Mathf.Sin(Mathf.Clamp01(1f - timer / 0.4f) * Mathf.PI) * 0.5f, 0f);
                if (timer <= 0f)
                {
                    estado = Estado.Recuperando;
                    timer = 0.25f;
                    recargaPulo = Random.Range(0.8f, 1.4f);
                }
                break;

            case Estado.MirandoLingua:
                VelocidadeDesejada = Vector2.zero;
                Tocar(garganta, 1f);
                if (timer <= 0f)
                {
                    estado = Estado.Lingua;
                    timer = 0.4f;
                }
                break;

            case Estado.Lingua:
                VelocidadeDesejada = Vector2.zero;
                Tocar(lingua, 1f);
                // Estica em 0,12 s e volta no resto.
                float t = 1f - timer / 0.4f;
                float comprimento = AlcanceLingua * (t < 0.3f ? t / 0.3f : 1f - (t - 0.3f) / 0.7f);
                DesenharLingua(comprimento);
                if (!golpeDado && t >= 0.3f)
                {
                    golpeDado = true;
                    Vector2 de = Boca - new Vector2(0f, 0.4f);
                    if (EfeitoMasmorra.NaFaixa(Pes, de, de + direcao * AlcanceLingua, LarguraLingua + 0.25f)
                        && AcertarJogador(PosicaoJogador, 99f, dano))
                    {
                        // Puxa para o sapo.
                        Player p = jogador.GetComponent<Player>();
                        if (p != null) p.Arrastar(-direcao * 9f, 0.35f);
                    }
                }
                if (timer <= 0f)
                {
                    DesenharLingua(0f);
                    Recuperar(0.5f);
                }
                break;

            case Estado.Cuspindo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(garganta, 1f);
                Olhar(alvo - (Vector2)transform.position);
                if (timer <= 0f && !golpeDado)
                {
                    golpeDado = true;
                    int veneno = Mathf.Max(1, Mathf.RoundToInt(dano * 0.1f));
                    int forca = dano;
                    ProjetilMasmorra.Arco(Boca, alvo, 2f, 0.7f, bolaToxica, visual.sharedMaterial, pouso =>
                    {
                        EfeitoMasmorra.Anel(pouso, new Color(CorToxica.r, CorToxica.g, CorToxica.b, 0.9f), 0.9f, 0.3f);
                        Transform j = ProjetilMasmorra.Jogadora;
                        if (j != null && Vector2.Distance((Vector2)j.position + new Vector2(0f, -0.9f), pouso) <= 0.9f)
                        {
                            ProjetilMasmorra.Ferir(forca);
                            VenenoMasmorra.Aplicar(veneno, 4f);
                        }
                        ZonaMasmorra.PocaToxica(pouso, 5f, veneno, 1f);
                    });
                    Recuperar(0.5f);
                }
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(parado, 1f);
                if (timer <= 0f) estado = Estado.Parado;
                break;
        }
    }

    // Língua: um traço rosa saindo da boca na direção da mira.
    private void DesenharLingua(float comprimento)
    {
        if (linguaSr == null)
        {
            linguaSr = new GameObject("Lingua").AddComponent<SpriteRenderer>();
            linguaSr.transform.SetParent(transform, false);
            linguaSr.sprite = ArteCultivo.Branco;
            linguaSr.color = CorLingua;
            linguaSr.sortingOrder = visual.sortingOrder + 1;
        }
        linguaSr.enabled = comprimento > 0.05f;
        if (!linguaSr.enabled) return;
        Vector2 de = Boca;
        linguaSr.transform.position = de + direcao * comprimento * 0.5f;
        linguaSr.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg);
        linguaSr.transform.localScale = new Vector3(comprimento / 0.25f, 0.6f, 1f);
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoMorrer()
    {
        DesenharLingua(0f);
        base.AoMorrer();
    }
}
