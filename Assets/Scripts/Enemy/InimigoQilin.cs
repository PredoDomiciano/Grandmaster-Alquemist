using System.Collections;
using UnityEngine;

// Qilin do Trovão (chefe da arena do andar 90). Quatro ataques, como os
// outros chefes:
//  - Coice de Casco: de perto, ergue as patas da frente, marca o chão e
//    pisa; empurra a jogadora para longe.
//  - Galope nas Nuvens: marca uma faixa longa e galopa por ela no ar
//    (atravessa a jogadora); raios caem pela linha por onde passou.
//  - Chifre do Trovão: os chifres acendem, 3 pontos são marcados (um nos
//    pés dela) e os raios caem neles.
//  - Tempestade (fúria, abaixo de 50%): o céu da arena escurece e raios
//    marcados seguem os passos dela por alguns segundos, enquanto ele
//    continua atacando.
public class InimigoQilin : InimigoBase
{
    private enum Estado { Andando, MirandoCoice, Coice, MirandoGalope, Galope, Chifre, Recuperando }

    private const float RaioCoice = 1.25f;
    private const float LarguraGalope = 1.4f;
    private static readonly Color CorAviso = new Color(1f, 0.92f, 0.45f);
    private static readonly Color CorRaio = new Color(0.85f, 0.95f, 1f, 0.95f);

    [Header("Movimento")]
    public float velocidade = 2.4f;
    public float velocidadeGalope = 11f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] coice;
    public Sprite[] chifre;
    public Sprite[] galope;

    private Estado estado = Estado.Andando;
    private float timer, recargaCoice = 1.5f, recargaGalope = 3.5f, recargaChifre = 6f, recargaTempestade;
    private bool golpeDado, emTempestade;
    private Vector2 pontoCoice, inicioGalope, fimGalope, ultimoRaio;
    private GameObject ceuEscuro;

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;
    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaCoice -= Time.deltaTime;
        recargaGalope -= Time.deltaTime;
        recargaChifre -= Time.deltaTime;
        recargaTempestade -= Time.deltaTime;

        if (MeiaVida && !emTempestade && recargaTempestade <= 0f && estado != Estado.Galope)
            StartCoroutine(Tempestade());

        switch (estado)
        {
            case Estado.Andando:
                Tocar(andando, 4f);
                if (!JogadorVivo) { VelocidadeDesejada = Vector2.zero; break; }
                Vector2 dir = DirecaoJogador;
                VelocidadeDesejada = DistanciaJogador > 2f ? dir * velocidade : Vector2.zero;
                Olhar(dir);
                EscolherAtaque();
                break;

            case Estado.MirandoCoice:
                VelocidadeDesejada = Vector2.zero;
                Tocar(coice, 1f);
                if (timer <= 0f)
                {
                    estado = Estado.Coice;
                    timer = 0.3f;
                    golpeDado = false;
                }
                break;

            case Estado.Coice:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 1f);
                if (!golpeDado)
                {
                    golpeDado = true;
                    EfeitoMasmorra.Anel(pontoCoice, CorRaio, RaioCoice + 0.3f, 0.3f);
                    if (JogadorVivo && Vector2.Distance(Pes, pontoCoice) <= RaioCoice)
                    {
                        ProjetilMasmorra.Ferir(dano);
                        Player p = jogador.GetComponent<Player>();
                        Vector2 empurra = (Pes - (Vector2)transform.position).normalized;
                        if (p != null) p.Arrastar(empurra * 10f, 0.3f);
                    }
                }
                if (timer <= 0f) Recuperar(0.5f);
                break;

            case Estado.MirandoGalope:
                VelocidadeDesejada = Vector2.zero;
                Tocar(galope, 1f);
                Olhar(fimGalope - inicioGalope);
                if (timer <= 0f)
                {
                    estado = Estado.Galope;
                    golpeDado = false;
                    timer = 2f;   // se bater numa parede, para assim mesmo
                    ultimoRaio = transform.position;
                    Atravessar(true);
                }
                break;

            case Estado.Galope:
                Tocar(galope, 1f);
                Vector2 rumo = (fimGalope - inicioGalope).normalized;
                VelocidadeDesejada = rumo * velocidadeGalope;
                if (!golpeDado && AcertarJogador((Vector2)transform.position + new Vector2(0f, 0.4f), 1.1f, Mathf.RoundToInt(dano * 1.1f)))
                    golpeDado = true;
                // Deixa raios pela linha (caem logo depois de ele passar).
                if (Vector2.Distance(ultimoRaio, transform.position) >= 1.5f)
                {
                    ultimoRaio = transform.position;
                    RaioMasmorra.Cair(ultimoRaio, 0.5f, Mathf.RoundToInt(dano * 0.8f), 0.75f, 0.25f);
                }
                bool passou = Vector2.Dot((Vector2)transform.position - fimGalope, rumo) >= 0f;
                if (passou || timer <= 0f)
                {
                    Atravessar(false);
                    Recuperar(0.7f);
                }
                break;

            case Estado.Chifre:
                VelocidadeDesejada = Vector2.zero;
                Tocar(chifre, 1f);
                if (timer <= 0f) Recuperar(0.6f);
                break;

            case Estado.Recuperando:
                Tocar(andando, 3f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        Vector2 dir = DirecaoJogador;
        if (DistanciaJogador < 2.6f && recargaCoice <= 0f)
        {
            estado = Estado.MirandoCoice;
            timer = 0.55f;
            recargaCoice = Random.Range(1.8f, 2.6f);
            pontoCoice = (Vector2)transform.position + dir * 1.3f;
            EfeitoMasmorra.Marca(pontoCoice, CorAviso, RaioCoice, timer);
        }
        else if (recargaChifre <= 0f)
        {
            estado = Estado.Chifre;
            timer = 1.4f;
            recargaChifre = Random.Range(7f, 9f);
            EfeitoMasmorra.Anel((Vector2)transform.position + new Vector2(0.8f * (visual.flipX ? -1f : 1f), 3f), CorAviso, 1.2f, 0.4f);
            for (int i = 0; i < 3; i++)
            {
                Vector2 p = i == 0 ? Pes : Pes + Random.insideUnitCircle * 2.5f;
                RaioMasmorra.Cair(p, 1f + i * 0.15f, Mathf.RoundToInt(dano * 1.1f), 1f, 0.3f);
            }
        }
        else if (recargaGalope <= 0f && DistanciaJogador > 3f)
        {
            // A faixa passa por ela e segue mais um pouco.
            estado = Estado.MirandoGalope;
            timer = 0.9f;
            recargaGalope = Random.Range(5f, 7f);
            inicioGalope = transform.position;
            fimGalope = Pes + dir * 3f;
            EfeitoMasmorra.Faixa(inicioGalope, fimGalope, LarguraGalope, CorAviso, timer);
        }
    }

    // O céu escurece e os raios caem nos passos dela.
    private IEnumerator Tempestade()
    {
        emTempestade = true;
        recargaTempestade = 13f;
        ceuEscuro = new GameObject("Ceu da Tempestade");
        ceuEscuro.transform.position = transform.position;
        ceuEscuro.transform.localScale = new Vector3(400f, 400f, 1f);
        var sr = ceuEscuro.AddComponent<SpriteRenderer>();
        sr.sprite = ArteCultivo.Branco;
        sr.sortingOrder = 41;   // por cima do chão e dos bichos, abaixo dos raios
        Destroy(ceuEscuro, 7.5f);

        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            if (sr == null) break;
            sr.color = new Color(0.04f, 0.05f, 0.16f, 0.4f * t / 0.6f);
            yield return null;
        }
        for (float t = 0f; t < 6f; t += 0.45f)
        {
            if (!JogadorVivo) break;
            RaioMasmorra.Cair(Pes, 0.7f, Mathf.RoundToInt(dano * 0.9f), 0.8f, 0.3f);
            yield return new WaitForSeconds(0.45f);
        }
        for (float t = 0f; t < 0.6f; t += Time.deltaTime)
        {
            if (sr == null) break;
            sr.color = new Color(0.04f, 0.05f, 0.16f, 0.4f * (1f - t / 0.6f));
            yield return null;
        }
        if (ceuEscuro != null) Destroy(ceuEscuro);
        emTempestade = false;
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoMorrer()
    {
        Atravessar(false);
        StopAllCoroutines();
        if (ceuEscuro != null) Destroy(ceuEscuro);
        emTempestade = false;
        base.AoMorrer();
    }
}
