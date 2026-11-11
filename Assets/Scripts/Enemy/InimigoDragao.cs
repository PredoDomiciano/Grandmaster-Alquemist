using System.Collections;
using UnityEngine;

// Dragão Azul Celeste (guardião da arena do andar 100, o fim da 1ª mina).
// Quatro ataques, como os outros guardiões:
//  - Garra e Mordida: marca o chão na frente e golpeia; dá choque.
//  - Sopro de Trovão: marca uma faixa larga e longa e sopra um trovão por
//    ela (dano alto e tontura).
//  - Voo entre as Nuvens: sobe e some (não leva dano); uma sombra grande
//    segue a jogadora, para, marca o chão e ele cai ali com uma onda.
//  - Pérola do Dragão (fúria, abaixo de 50%): solta a pérola, que flutua
//    longe dele, cura o dragão aos pouquinhos e chama raios pela arena.
//    Três golpes na pérola a racham: ela se apaga e o dragão fica tonto 3 s.
//    Se ninguém bater nela, volta para a garra e ele tenta de novo depois.
public class InimigoDragao : InimigoBase
{
    private enum Estado { Voando, MirandoGarra, MirandoSopro, Subindo, NasNuvens, Travando, Caindo, Tonto, Recuperando }

    private const float RaioGarra = 1.3f;
    private const float LarguraSopro = 2.2f, AlcanceSopro = 8f;
    private const float RaioQueda = 2.6f, RaioOnda = 3.6f;
    private const float AlturaNuvens = 3.5f;
    private const int GolpesNaPerola = 3;
    private static readonly Color CorAviso = new Color(0.6f, 0.85f, 1f);
    private static readonly Color CorTrovao = new Color(0.85f, 0.95f, 1f, 0.95f);

    [Header("Movimento")]
    public float velocidade = 2.2f;
    public float velocidadeNuvens = 6.5f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] voando;
    public Sprite[] garra;
    public Sprite[] sopro;
    public Sprite[] voandoSemPerola;
    public Sprite[] garraSemPerola;
    public Sprite[] soproSemPerola;
    public Sprite perola;
    public Sprite perolaRachada;

    private Estado estado = Estado.Voando;
    private float timer, altura, fase;
    private float recargaGarra = 1.5f, recargaSopro = 4f, recargaVoo = 7f, recargaPerola;
    private Vector2 pontoGarra, direcaoAtaque;
    private GameObject sombra;

    // Pérola solta (fúria).
    private GameObject perolaSolta;
    private SpriteRenderer srPerola;
    private int golpesPerola;
    private bool perolaQuebrada;
    private float fimPerola, curaAcumulada;

    // A fúria não desliga: a pérola cura e ele passaria de 50% de novo.
    private bool emFuria;
    private bool MeiaVida
    {
        get
        {
            if (!emFuria && vida.CurrentHealth <= vida.MaxHealth * 0.5f) emFuria = true;
            return emFuria;
        }
    }
    private bool ComPerola => perolaSolta == null && !perolaQuebrada;
    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaGarra -= Time.deltaTime;
        recargaSopro -= Time.deltaTime;
        recargaVoo -= Time.deltaTime;
        recargaPerola -= Time.deltaTime;

        // Flutua de leve sobre as nuvens.
        fase += Time.deltaTime * 2f;
        float boia = estado == Estado.Tonto ? 0f : Mathf.Sin(fase) * 0.1f;
        visual.transform.localPosition = new Vector3(0f, altura + boia, 0f);

        AtualizarPerola();

        Sprite[] voo = ComPerola ? voando : voandoSemPerola;
        switch (estado)
        {
            case Estado.Voando:
                Tocar(voo, 3f);
                if (!JogadorVivo) { VelocidadeDesejada = Vector2.zero; break; }
                float dist = DistanciaJogador;
                Vector2 dir = DirecaoJogador;
                Vector2 lado = Vector2.Perpendicular(dir) * 0.4f;
                Vector2 ir = dist > 4f ? dir : dist < 2.2f ? -dir + lado : lado;
                VelocidadeDesejada = ir.normalized * velocidade;
                Olhar(dir);
                EscolherAtaque();
                break;

            case Estado.MirandoGarra:
                VelocidadeDesejada = Vector2.zero;
                Tocar(ComPerola ? garra : garraSemPerola, 1f);
                if (timer <= 0f)
                {
                    EfeitoMasmorra.Anel(pontoGarra, CorTrovao, RaioGarra + 0.3f, 0.3f);
                    if (JogadorVivo && Vector2.Distance(Pes, pontoGarra) <= RaioGarra)
                        RaioMasmorra.Choque(dano, 0.25f);
                    Recuperar(0.5f);
                }
                break;

            case Estado.MirandoSopro:
                VelocidadeDesejada = Vector2.zero;
                Tocar(ComPerola ? sopro : soproSemPerola, 1f);
                if (timer <= 0f)
                {
                    Vector2 de = transform.position;
                    Vector2 ate = de + direcaoAtaque * AlcanceSopro;
                    for (float d = 1f; d <= AlcanceSopro; d += 1f)
                        EfeitoMasmorra.Anel(de + direcaoAtaque * d, CorTrovao, 0.9f, 0.25f + d * 0.02f);
                    if (JogadorVivo && EfeitoMasmorra.NaFaixa(Pes, de, ate, LarguraSopro))
                        RaioMasmorra.Choque(Mathf.RoundToInt(dano * 1.5f), 0.5f);
                    Recuperar(0.8f);
                }
                break;

            case Estado.Subindo:
                // Sobe e apaga; daí em diante não leva dano.
                VelocidadeDesejada = Vector2.zero;
                Tocar(voo, 8f);
                altura = Mathf.MoveTowards(altura, AlturaNuvens, 7f * Time.deltaTime);
                corBase = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - altura / AlturaNuvens));
                if (altura >= AlturaNuvens - 0.01f)
                {
                    estado = Estado.NasNuvens;
                    timer = 1.6f;
                    CriarSombra();
                }
                break;

            case Estado.NasNuvens:
                // A sombra (e ele, lá no alto) segue os pés dela.
                if (JogadorVivo)
                {
                    Vector2 falta = Pes - (Vector2)transform.position;
                    VelocidadeDesejada = falta.sqrMagnitude > 0.05f ? falta.normalized * velocidadeNuvens : Vector2.zero;
                }
                if (timer <= 0f)
                {
                    estado = Estado.Travando;
                    timer = 0.6f;
                    VelocidadeDesejada = Vector2.zero;
                    EfeitoMasmorra.Marca(transform.position, CorAviso, RaioQueda, timer);
                }
                break;

            case Estado.Travando:
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f)
                {
                    estado = Estado.Caindo;
                    corBase = Color.white;
                }
                break;

            case Estado.Caindo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(ComPerola ? garra : garraSemPerola, 1f);
                altura = Mathf.MoveTowards(altura, 0f, 16f * Time.deltaTime);
                if (altura <= 0.01f) Pousar();
                break;

            case Estado.Tonto:
                VelocidadeDesejada = Vector2.zero;
                Tocar(voo, 1f);
                if (Mathf.Repeat(timer, 0.6f) < Time.deltaTime)
                    EfeitoMasmorra.Anel(visual.transform.position + new Vector3(2.2f * (visual.flipX ? -1f : 1f), 3.2f, 0f),
                        new Color(1f, 0.95f, 0.5f, 0.9f), 0.6f, 0.3f);
                if (timer <= 0f) Recuperar(0.3f);
                break;

            case Estado.Recuperando:
                Tocar(voo, 2f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f) estado = Estado.Voando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        Vector2 dir = DirecaoJogador;
        if (MeiaVida && ComPerola && recargaPerola <= 0f)
        {
            SoltarPerola();
            Recuperar(0.6f);
        }
        else if (DistanciaJogador < 3f && recargaGarra <= 0f)
        {
            estado = Estado.MirandoGarra;
            timer = 0.55f;
            recargaGarra = Random.Range(1.8f, 2.6f);
            pontoGarra = (Vector2)transform.position + dir * 1.6f;
            EfeitoMasmorra.Marca(pontoGarra, CorAviso, RaioGarra, timer);
        }
        else if (recargaVoo <= 0f)
        {
            estado = Estado.Subindo;
            recargaVoo = Random.Range(10f, 13f);
            vida.Invulneravel = true;
            Atravessar(true);
            EfeitoMasmorra.Anel(transform.position, CorTrovao, 2f, 0.4f);
        }
        else if (recargaSopro <= 0f && DistanciaJogador < AlcanceSopro)
        {
            estado = Estado.MirandoSopro;
            timer = 1f;
            recargaSopro = Random.Range(5.5f, 7.5f);
            direcaoAtaque = dir;
            Vector2 de = transform.position;
            EfeitoMasmorra.Faixa(de, de + dir * AlcanceSopro, LarguraSopro, CorAviso, timer);
        }
    }

    // ------------------------------------------------------ Voo e queda

    private void CriarSombra()
    {
        if (sombra != null) Destroy(sombra);
        sombra = new GameObject("Sombra do Dragao");
        sombra.transform.SetParent(transform, false);
        sombra.transform.localScale = new Vector3(RaioQueda, RaioQueda * 0.6f, 1f);
        var sr = sombra.AddComponent<SpriteRenderer>();
        sr.sprite = EfeitoMasmorra.DiscoBranco;
        sr.color = new Color(0f, 0f, 0f, 0.35f);
        sr.sortingOrder = 1;
    }

    // Cai com uma onda: forte no meio, mais fraca na borda.
    private void Pousar()
    {
        altura = 0f;
        if (sombra != null) Destroy(sombra);
        vida.Invulneravel = false;
        Atravessar(false);
        Vector2 centro = transform.position;
        EfeitoMasmorra.Anel(centro, CorTrovao, RaioQueda, 0.3f);
        EfeitoMasmorra.Anel(centro, new Color(0.7f, 0.85f, 1f, 0.8f), RaioOnda, 0.45f);
        if (JogadorVivo)
        {
            float d = Vector2.Distance(Pes, centro);
            if (d <= RaioQueda) ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 1.6f));
            else if (d <= RaioOnda) ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 0.6f));
        }
        Recuperar(0.8f);
    }

    // --------------------------------------------------------- Pérola

    // A pérola flutua longe dele (do lado contrário da jogadora) e pode
    // levar golpes como um bicho (camada dos inimigos, vida invulnerável).
    private void SoltarPerola()
    {
        Vector2 longe = (Vector2)transform.position - DirecaoJogador * 3.5f + Random.insideUnitCircle * 1f;
        perolaSolta = new GameObject("Perola do Dragao") { layer = gameObject.layer };
        perolaSolta.transform.position = longe;
        var corpo = perolaSolta.AddComponent<Rigidbody2D>();
        corpo.bodyType = RigidbodyType2D.Kinematic;
        var saude = perolaSolta.AddComponent<EnemyHealth>();
        saude.Invulneravel = true;
        saude.OnBloqueado += BaterNaPerola;

        var desenho = new GameObject("Visual") { layer = gameObject.layer };
        desenho.transform.SetParent(perolaSolta.transform, false);
        desenho.transform.localPosition = new Vector3(0f, 1f, 0f);
        srPerola = desenho.AddComponent<SpriteRenderer>();
        srPerola.sprite = perola;
        srPerola.sortingOrder = visual.sortingOrder;
        srPerola.sharedMaterial = visual.sharedMaterial;
        srPerola.spriteSortPoint = SpriteSortPoint.Pivot;
        var caixa = desenho.AddComponent<CircleCollider2D>();
        caixa.isTrigger = true;
        caixa.radius = 0.55f;

        golpesPerola = 0;
        fimPerola = Time.time + 10f;
        EfeitoMasmorra.Anel(longe + new Vector2(0f, 1f), CorTrovao, 1.4f, 0.4f);
        StartCoroutine(RaiosDaPerola());
    }

    private void AtualizarPerola()
    {
        if (perolaSolta == null) return;
        // Cura o dragão (1,5% da vida por segundo) e brilha pulsando.
        curaAcumulada += vida.MaxHealth * 0.015f * Time.deltaTime;
        if (curaAcumulada >= 1f)
        {
            int n = Mathf.FloorToInt(curaAcumulada);
            curaAcumulada -= n;
            vida.Curar(n);
        }
        srPerola.transform.localPosition = new Vector3(0f, 1f + Mathf.Sin(Time.time * 3f) * 0.12f, 0f);
        if (Time.time >= fimPerola)
        {
            // Ninguém bateu: volta para a garra.
            EfeitoMasmorra.Anel(perolaSolta.transform.position + new Vector3(0f, 1f, 0f), CorTrovao, 1f, 0.3f);
            Destroy(perolaSolta);
            perolaSolta = null;
            recargaPerola = 12f;
        }
    }

    private void BaterNaPerola(int quanto)
    {
        if (perolaSolta == null) return;
        golpesPerola++;
        EfeitoMasmorra.Anel(perolaSolta.transform.position + new Vector3(0f, 1f, 0f), new Color(1f, 1f, 1f, 0.9f), 0.8f, 0.2f);
        if (golpesPerola >= GolpesNaPerola - 1) srPerola.sprite = perolaRachada;
        if (golpesPerola < GolpesNaPerola) return;

        // Rachou: some e o dragão fica tonto.
        EfeitoMasmorra.Anel(perolaSolta.transform.position + new Vector3(0f, 1f, 0f), CorTrovao, 2f, 0.4f);
        Destroy(perolaSolta);
        perolaSolta = null;
        perolaQuebrada = true;
        if (estado == Estado.Subindo || estado == Estado.NasNuvens || estado == Estado.Travando || estado == Estado.Caindo)
            Pousar();
        estado = Estado.Tonto;
        timer = 3f;
    }

    // Enquanto a pérola está solta, raios caem pela arena (às vezes nela).
    private IEnumerator RaiosDaPerola()
    {
        int n = 0;
        while (perolaSolta != null)
        {
            Vector2 centro = perolaSolta.transform.position;
            Vector2 p = n % 3 == 2 && JogadorVivo ? Pes : centro + Random.insideUnitCircle * 6f;
            RaioMasmorra.Cair(p, 0.8f, Mathf.RoundToInt(dano * 0.8f), 0.85f, 0.3f);
            n++;
            yield return new WaitForSeconds(0.5f);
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
        corBase = Color.white;
        altura = 0f;
        Atravessar(false);
        StopAllCoroutines();
        if (sombra != null) Destroy(sombra);
        if (perolaSolta != null) Destroy(perolaSolta);
        base.AoMorrer();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (perolaSolta != null) Destroy(perolaSolta);
    }
}
