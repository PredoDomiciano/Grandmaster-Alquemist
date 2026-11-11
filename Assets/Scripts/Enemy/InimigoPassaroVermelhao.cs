using System.Collections;
using UnityEngine;

// Pássaro Vermelhão (guardião da arena do andar 60). Voa baixo pela arena.
// Quatro ataques, como os outros guardiões:
//  - Bicada de Fogo: marca o chão na frente e bica; queima.
//  - Chuva de Penas de Fogo: sobe bem alto, marca vários pontos em volta
//    dela e as penas caem em fogo, deixando brasa.
//  - Rasante Flamejante: marca uma faixa, passa voando rente ao chão por
//    ela (atravessa a jogadora) e deixa uma linha de brasa.
//  - Renascer das Cinzas (uma vez, abaixo de 50% da vida): desaba num monte
//    de cinzas (não leva dano), marca um círculo grande, explode num anel de
//    fogo e volta com parte da vida, mais rápido.
public class InimigoPassaroVermelhao : InimigoBase
{
    private enum Estado { Voando, Mirando, Bicando, Subindo, NoAlto, Descendo, MirandoRasante, Rasante, Cinzas, Recuperando }

    private const float AlturaVoo = 0.35f;
    private const float AlturaChuva = 3.2f;
    private const float RaioBicada = 1.1f;
    private const float RaioRenascer = 4f;
    private const float LarguraRasante = 1.3f;
    private static readonly Color CorAviso = new Color(1f, 0.45f, 0.2f);
    private static readonly Color CorFogo = new Color(1f, 0.6f, 0.2f, 0.95f);

    [Header("Movimento")]
    public float velocidade = 2.4f;
    public float velocidadeRasante = 12f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] voando;
    public Sprite[] bicando;
    public Sprite[] rasante;
    public Sprite[] cinzas;
    public Sprite pena;
    public Sprite brasa;

    private Estado estado = Estado.Voando;
    private float timer, fase, altura = AlturaVoo, ritmo = 1f;
    private float recargaBicada = 1.5f, recargaChuva = 5f, recargaRasante = 3.5f;
    private bool golpeDado, renasceu;
    private Vector2 pontoBicada, inicioRasante, fimRasante, ultimaBrasa;

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;
    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    protected override void Pensar()
    {
        float dt = Time.deltaTime * ritmo;
        timer -= dt;
        recargaBicada -= dt;
        recargaChuva -= dt;
        recargaRasante -= dt;

        fase += Time.deltaTime * 4f;
        float balanco = estado == Estado.Cinzas ? 0f : Mathf.Sin(fase) * 0.12f;
        visual.transform.localPosition = new Vector3(0f, altura + balanco, 0f);

        if (MeiaVida && !renasceu && estado != Estado.Rasante && estado != Estado.NoAlto)
        {
            ComecarRenascer();
            return;
        }

        switch (estado)
        {
            case Estado.Voando:
                Tocar(voando, 6f * ritmo);
                altura = Mathf.MoveTowards(altura, AlturaVoo, 4f * Time.deltaTime);
                if (!JogadorVivo) { VelocidadeDesejada = Vector2.zero; break; }
                // Fica a uma distância média, rodeando de leve.
                Vector2 dir = DirecaoJogador;
                float dist = DistanciaJogador;
                Vector2 lado = Vector2.Perpendicular(dir) * 0.5f;
                Vector2 ir = dist > 3.2f ? dir + lado : dist < 1.8f ? -dir + lado : lado;
                VelocidadeDesejada = ir.normalized * velocidade * ritmo;
                Olhar(dir);
                EscolherAtaque();
                break;

            case Estado.Mirando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(voando, 10f);
                if (timer <= 0f)
                {
                    estado = Estado.Bicando;
                    timer = 0.35f;
                }
                break;

            case Estado.Bicando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(bicando, 1f);
                if (!golpeDado)
                {
                    golpeDado = true;
                    EfeitoMasmorra.Anel(pontoBicada, CorFogo, RaioBicada, 0.3f);
                    if (AcertarJogador(pontoBicada + new Vector2(0f, 0.4f), RaioBicada, dano))
                        QueimaduraMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.08f)), 3f);
                }
                if (timer <= 0f) Recuperar(0.45f);
                break;

            case Estado.Subindo:
                // Sobe batendo as asas até sumir quase da tela.
                VelocidadeDesejada = Vector2.zero;
                Tocar(voando, 12f);
                altura = Mathf.MoveTowards(altura, AlturaChuva, 6f * Time.deltaTime);
                if (altura >= AlturaChuva - 0.01f)
                {
                    estado = Estado.NoAlto;
                    timer = 2.2f;
                    StartCoroutine(ChuvaDePenas());
                }
                break;

            case Estado.NoAlto:
                Tocar(voando, 12f);
                VelocidadeDesejada = JogadorVivo ? DirecaoJogador * velocidade * 0.5f : Vector2.zero;
                if (timer <= 0f) estado = Estado.Descendo;
                break;

            case Estado.Descendo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(voando, 8f);
                altura = Mathf.MoveTowards(altura, AlturaVoo, 5f * Time.deltaTime);
                if (altura <= AlturaVoo + 0.01f) Recuperar(0.4f);
                break;

            case Estado.MirandoRasante:
                VelocidadeDesejada = Vector2.zero;
                Tocar(voando, 10f);
                Olhar(fimRasante - inicioRasante);
                if (timer <= 0f)
                {
                    estado = Estado.Rasante;
                    timer = Vector2.Distance(inicioRasante, fimRasante) / velocidadeRasante;
                    ultimaBrasa = transform.position;
                    golpeDado = false;
                    AtravessarJogadora(true);
                }
                break;

            case Estado.Rasante:
                Tocar(rasante, 1f);
                altura = Mathf.MoveTowards(altura, 0.1f, 4f * Time.deltaTime);
                VelocidadeDesejada = (fimRasante - inicioRasante).normalized * velocidadeRasante;
                if (!golpeDado && AcertarJogador((Vector2)transform.position + new Vector2(0f, 0.4f), 1f, Mathf.RoundToInt(dano * 1.2f)))
                {
                    golpeDado = true;
                    QueimaduraMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.08f)), 3f);
                }
                // Linha de brasa por onde passou.
                if (Vector2.Distance(ultimaBrasa, transform.position) >= 0.7f)
                {
                    ultimaBrasa = transform.position;
                    ZonaMasmorra.Brasa(ultimaBrasa, brasa, visual.sharedMaterial, 3.5f, Mathf.Max(1, Mathf.RoundToInt(dano * 0.08f)));
                }
                if (timer <= 0f)
                {
                    AtravessarJogadora(false);
                    Recuperar(0.6f);
                }
                break;

            case Estado.Cinzas:
                VelocidadeDesejada = Vector2.zero;
                Tocar(cinzas, 1f);
                vida.Invulneravel = true;
                altura = 0f;
                if (timer <= 0f) Renascer();
                break;

            case Estado.Recuperando:
                Tocar(voando, 6f);
                VelocidadeDesejada = Vector2.zero;
                altura = Mathf.MoveTowards(altura, AlturaVoo, 4f * Time.deltaTime);
                if (timer <= 0f) estado = Estado.Voando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        if (DistanciaJogador < 2.8f && recargaBicada <= 0f)
        {
            estado = Estado.Mirando;
            timer = 0.5f;
            golpeDado = false;
            recargaBicada = Random.Range(1.6f, 2.4f);
            pontoBicada = (Vector2)transform.position + DirecaoJogador * 1.6f;
            Olhar(DirecaoJogador);
            EfeitoMasmorra.Marca(pontoBicada, CorAviso, RaioBicada, timer);
        }
        else if (recargaChuva <= 0f)
        {
            estado = Estado.Subindo;
            recargaChuva = Random.Range(9f, 12f);
            EfeitoMasmorra.Anel((Vector2)transform.position, CorFogo, 1.5f, 0.4f);
        }
        else if (recargaRasante <= 0f && DistanciaJogador > 2.2f)
        {
            // A faixa passa por ela e segue um pouco depois.
            estado = Estado.MirandoRasante;
            timer = 0.8f;
            recargaRasante = Random.Range(5f, 7f);
            inicioRasante = transform.position;
            fimRasante = Pes + DirecaoJogador * 3f;
            EfeitoMasmorra.Faixa(inicioRasante, fimRasante, LarguraRasante, CorAviso, timer);
        }
    }

    // Marca vários pontos (um embaixo dela) e as penas caem uma a uma.
    private IEnumerator ChuvaDePenas()
    {
        int n = renasceu ? 9 : 7;
        var pontos = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            pontos[i] = i == 0 ? Pes : Pes + Random.insideUnitCircle * 3.2f;
            EfeitoMasmorra.Marca(pontos[i], CorAviso, 0.75f, 0.9f + i * 0.12f);
        }
        yield return new WaitForSeconds(0.6f);
        for (int i = 0; i < n; i++)
        {
            StartCoroutine(PenaCaindo(pontos[i], 0.3f));
            yield return new WaitForSeconds(0.12f);
        }
    }

    private IEnumerator PenaCaindo(Vector2 ponto, float duracao)
    {
        var go = new GameObject("Pena de Fogo");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = pena;
        sr.sortingOrder = 30;
        if (visual != null) sr.sharedMaterial = visual.sharedMaterial;
        Destroy(go, duracao + 0.05f);   // some mesmo se o pássaro morrer no meio
        for (float t = 0f; t < duracao; t += Time.deltaTime)
        {
            if (go == null) yield break;
            go.transform.position = ponto + new Vector2(0f, 6f * (1f - t / duracao));
            yield return null;
        }
        if (go != null) Destroy(go);
        EfeitoMasmorra.Anel(ponto, CorFogo, 0.75f, 0.25f);
        if (JogadorVivo && Vector2.Distance(Pes, ponto) <= 0.75f)
        {
            ProjetilMasmorra.Ferir(dano);
            QueimaduraMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.08f)), 3f);
        }
        ZonaMasmorra.Brasa(ponto, brasa, visual != null ? visual.sharedMaterial : null, 3f, Mathf.Max(1, Mathf.RoundToInt(dano * 0.08f)));
    }

    private void ComecarRenascer()
    {
        renasceu = true;
        AtravessarJogadora(false);
        estado = Estado.Cinzas;
        timer = 1.6f;
        vida.Invulneravel = true;
        EfeitoMasmorra.Anel((Vector2)transform.position, new Color(0.6f, 0.55f, 0.55f, 0.9f), 2f, 0.4f);
        EfeitoMasmorra.Marca(transform.position, CorAviso, RaioRenascer, timer);
    }

    // Explode das cinzas e volta mais forte e mais rápido.
    private void Renascer()
    {
        Vector2 centro = transform.position;
        EfeitoMasmorra.Anel(centro, CorFogo, RaioRenascer, 0.5f);
        EfeitoMasmorra.Anel(centro, new Color(1f, 0.9f, 0.5f, 0.85f), RaioRenascer * 0.6f, 0.35f);
        if (JogadorVivo && Vector2.Distance(Pes, centro) <= RaioRenascer)
        {
            ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 1.8f));
            QueimaduraMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.1f)), 4f);
        }
        for (int i = 0; i < 8; i++)
        {
            float a = i * Mathf.PI * 2f / 8f;
            ZonaMasmorra.Brasa(centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * RaioRenascer * 0.75f,
                brasa, visual.sharedMaterial, 4f, Mathf.Max(1, Mathf.RoundToInt(dano * 0.08f)));
        }
        vida.Invulneravel = false;
        vida.Curar(Mathf.RoundToInt(vida.MaxHealth * 0.25f));
        ritmo = 1.3f;
        recargaChuva = 2.5f;
        altura = AlturaVoo;
        Recuperar(0.5f);
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    // No rasante ele passa pela jogadora (o dano vem do AcertarJogador).
    private Collider2D[] meusColisores, colisoresJogadora;
    private void AtravessarJogadora(bool sim)
    {
        if (jogador == null) return;
        if (meusColisores == null) meusColisores = GetComponentsInChildren<Collider2D>();
        if (colisoresJogadora == null) colisoresJogadora = jogador.GetComponentsInChildren<Collider2D>();
        foreach (Collider2D a in meusColisores)
            foreach (Collider2D b in colisoresJogadora)
                if (a != null && b != null) Physics2D.IgnoreCollision(a, b, sim);
    }

    protected override void AoMorrer()
    {
        vida.Invulneravel = false;
        AtravessarJogadora(false);
        base.AoMorrer();
    }
}
