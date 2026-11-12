using System.Collections;
using UnityEngine;

// Serpente de Nove Cabeças (guardiã da arena do andar 80). Pesada, rasteja
// devagar e ataca com as cabeças. Quatro ataques, como os outros guardiões:
//  - Botes: duas cabeças marcam o chão na frente e mordem; envenena.
//  - Sopro Tóxico: as bocas abrem, um leque marcado no chão e o sopro deixa
//    nuvens de névoa tóxica (somam toxina).
//  - Chuva de Veneno: 4 marcas no chão (uma nos pés dela) e as cabeças cospem
//    bolas que viram poças tóxicas.
//  - Nove Botes (fúria, abaixo de 50%): nove faixas em leque, todas marcadas,
//    com um buraco sem cabeça. As cabeças batem uma de cada vez; quem achar o
//    buraco não leva nada.
public class InimigoSerpente : InimigoBase
{
    private enum Estado { Rastejando, MirandoBote, MirandoSopro, Cuspindo, NoveBotes, Recuperando }

    private const float RaioBote = 0.95f;
    private const float RaioSopro = 5f, AnguloSopro = 55f;
    private const float AlcanceNove = 7.5f, LarguraNove = 1.05f, LequeNove = 170f;
    private static readonly Color CorAviso = new Color(0.65f, 0.95f, 0.3f);
    private static readonly Color CorVeneno = new Color(0.6f, 0.95f, 0.3f, 0.95f);

    [Header("Movimento")]
    public float velocidade = 1.5f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] parada;
    public Sprite[] bote;
    public Sprite[] sopro;
    public Sprite bolaToxica;

    private Estado estado = Estado.Rastejando;
    private float timer;
    private float recargaBote = 1.5f, recargaSopro = 4f, recargaChuva = 7f, recargaNove;
    private Vector2 direcaoAtaque;
    private Vector2[] pontosBote = new Vector2[2];

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;
    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);
    private Vector2 Boca => (Vector2)transform.position + new Vector2(0f, 0.9f);
    private int Veneno => Mathf.Max(1, Mathf.RoundToInt(dano * 0.08f));

    protected override void Pensar()
    {
        timer -= Time.deltaTime;
        recargaBote -= Time.deltaTime;
        recargaSopro -= Time.deltaTime;
        recargaChuva -= Time.deltaTime;
        recargaNove -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Rastejando:
                Tocar(parada, 2.5f);
                if (!JogadorVivo) { VelocidadeDesejada = Vector2.zero; break; }
                float dist = DistanciaJogador;
                Vector2 dir = DirecaoJogador;
                VelocidadeDesejada = dist > 3.5f ? dir * velocidade : dist < 1.6f ? -dir * velocidade * 0.6f : Vector2.zero;
                Olhar(dir);
                EscolherAtaque();
                break;

            case Estado.MirandoBote:
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f)
                {
                    Tocar(bote, 1f);
                    foreach (Vector2 p in pontosBote)
                    {
                        EfeitoMasmorra.Anel(p, CorVeneno, RaioBote, 0.25f);
                        if (JogadorVivo && Vector2.Distance(Pes, p) <= RaioBote)
                        {
                            ProjetilMasmorra.Ferir(dano);
                            VenenoMasmorra.Aplicar(Veneno, 3f);
                        }
                    }
                    Recuperar(0.6f);
                }
                break;

            case Estado.MirandoSopro:
                VelocidadeDesejada = Vector2.zero;
                Tocar(sopro, 1f);
                if (timer <= 0f)
                {
                    Vector2 origem = transform.position;
                    if (JogadorVivo && EfeitoMasmorra.NoCone(Pes, origem, direcaoAtaque, RaioSopro, AnguloSopro))
                    {
                        ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 0.8f));
                        ToxinaMasmorra.Somar(4f);
                    }
                    // Nuvens de névoa ficam no leque.
                    foreach (float distancia in new[] { 1.8f, 3.2f, 4.4f })
                        for (int lado = -1; lado <= 1; lado++)
                        {
                            if (distancia < 2f && lado != 0) continue;
                            Vector2 d = Quaternion.Euler(0f, 0f, lado * AnguloSopro * 0.32f) * direcaoAtaque;
                            ZonaMasmorra.NevoaToxica(origem + d * distancia, 4f, 2f, 1.1f);
                        }
                    Recuperar(0.8f);
                }
                break;

            case Estado.Cuspindo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(sopro, 1f);
                if (timer <= 0f) Recuperar(0.5f);
                break;

            case Estado.NoveBotes:
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f) Recuperar(0.9f);
                break;

            case Estado.Recuperando:
                Tocar(parada, 2f);
                VelocidadeDesejada = Vector2.zero;
                if (timer <= 0f) estado = Estado.Rastejando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        Vector2 dir = DirecaoJogador;
        if (MeiaVida && recargaNove <= 0f)
        {
            estado = Estado.NoveBotes;
            timer = 2.6f;
            recargaNove = Random.Range(11f, 13f);
            StartCoroutine(NoveBotes(dir));
        }
        else if (DistanciaJogador < 3f && recargaBote <= 0f)
        {
            // Duas cabeças, lado a lado, na frente.
            estado = Estado.MirandoBote;
            timer = 0.6f;
            recargaBote = Random.Range(1.8f, 2.6f);
            Vector2 lado = Vector2.Perpendicular(dir) * 0.75f;
            Vector2 frente = (Vector2)transform.position + dir * 1.5f;
            pontosBote[0] = frente + lado;
            pontosBote[1] = frente - lado;
            foreach (Vector2 p in pontosBote) EfeitoMasmorra.Marca(p, CorAviso, RaioBote, timer);
        }
        else if (recargaSopro <= 0f && DistanciaJogador < RaioSopro)
        {
            estado = Estado.MirandoSopro;
            timer = 0.85f;
            recargaSopro = Random.Range(6f, 8f);
            direcaoAtaque = dir;
            EfeitoMasmorra.Cone(transform.position, dir, RaioSopro, AnguloSopro, CorAviso, timer);
        }
        else if (recargaChuva <= 0f)
        {
            estado = Estado.Cuspindo;
            timer = 1.5f;
            recargaChuva = Random.Range(8f, 10f);
            StartCoroutine(ChuvaDeVeneno());
        }
    }

    // 4 marcas (uma nos pés dela); as bolas saem das cabeças em arco.
    private IEnumerator ChuvaDeVeneno()
    {
        var pontos = new Vector2[4];
        for (int i = 0; i < pontos.Length; i++)
        {
            pontos[i] = i == 0 ? Pes : Pes + Random.insideUnitCircle * 3f;
            EfeitoMasmorra.Marca(pontos[i], CorAviso, 0.8f, 1f);
        }
        yield return new WaitForSeconds(0.25f);
        foreach (Vector2 p in pontos)
        {
            Vector2 alvo = p;
            ProjetilMasmorra.Arco(Boca + Random.insideUnitCircle * 0.8f, alvo, 2.2f, 0.75f, bolaToxica, visual.sharedMaterial, pousou =>
            {
                EfeitoMasmorra.Anel(pousou, CorVeneno, 0.8f, 0.25f);
                if (JogadorVivo && Vector2.Distance(Pes, pousou) <= 0.8f)
                    ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 0.9f));
                ZonaMasmorra.PocaToxica(pousou, 5f, Veneno, 1.5f);
            });
            yield return new WaitForSeconds(0.1f);
        }
    }

    // Nove faixas em leque, todas marcadas de uma vez, uma sem cabeça.
    private IEnumerator NoveBotes(Vector2 dir)
    {
        Vector2 origem = transform.position;
        int buraco = Random.Range(1, 8);
        var direcoes = new Vector2[9];
        for (int i = 0; i < 9; i++)
        {
            float ang = -LequeNove * 0.5f + LequeNove * i / 8f;
            direcoes[i] = Quaternion.Euler(0f, 0f, ang) * dir;
            if (i != buraco) EfeitoMasmorra.Faixa(origem, origem + direcoes[i] * AlcanceNove, LarguraNove, CorAviso, 1.1f);
        }
        EfeitoMasmorra.Anel(origem, CorVeneno, 2f, 0.4f);
        yield return new WaitForSeconds(1.1f);
        Tocar(bote, 1f);
        for (int i = 0; i < 9; i++)
        {
            if (i == buraco) continue;
            Vector2 fim = origem + direcoes[i] * AlcanceNove;
            EfeitoMasmorra.Anel(fim, CorVeneno, 0.7f, 0.2f);
            EfeitoMasmorra.Anel(origem + direcoes[i] * AlcanceNove * 0.5f, CorVeneno, 0.6f, 0.2f);
            if (JogadorVivo && EfeitoMasmorra.NaFaixa(Pes, origem, fim, LarguraNove))
            {
                ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 1.3f));
                VenenoMasmorra.Aplicar(Veneno, 3f);
            }
            yield return new WaitForSeconds(0.12f);
        }
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }
}
