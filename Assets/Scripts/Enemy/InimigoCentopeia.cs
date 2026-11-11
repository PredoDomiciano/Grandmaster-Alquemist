using System.Collections.Generic;
using UnityEngine;

// Centopeia Gigante (chefe da arena do andar 70). Comprida e venenosa.
// Quatro ataques, como os outros chefes:
//  - Mandíbulas: marca o chão na frente da cabeça e morde; envenena.
//  - Corrida em Curva: marca um caminho em S que passa por ela, corre por
//    ele (atravessa a jogadora) e deixa um rastro de poças tóxicas.
//  - Mergulho na Terra: afunda (não leva dano), o chão racha embaixo da
//    jogadora seguindo os pés dela, trava numa marca e sai da terra.
//  - Anel que Aperta (abaixo de 50% da vida): dá uma volta em torno dela,
//    fecha um anel de gomos e vai apertando; quem não sair antes de fechar
//    leva o aperto (dano forte + veneno). Passar pelo anel arranha um pouco.
public class InimigoCentopeia : InimigoBase
{
    private enum Estado
    {
        Andando, MirandoMordida, Mordendo, MirandoCorrida, Correndo,
        Afundando, Enterrado, Travando, Emergindo, Volta, Apertando, Recuperando
    }

    private const float RaioMordida = 1.1f;
    private const float RaioEmergir = 1.4f;
    private const float RaioAnel = 3.6f;
    private const float RaioAnelFechado = 0.7f;
    private const float TempoVolta = 0.9f;
    private const float TempoAperto = 1.9f;
    private const int GomosNoAnel = 18;
    private static readonly Color CorAviso = new Color(1f, 0.45f, 0.35f);
    private static readonly Color CorVeneno = new Color(0.6f, 1f, 0.3f);
    private static readonly Color CorTerra = new Color(0.72f, 0.55f, 0.35f, 0.9f);

    [Header("Movimento")]
    public float velocidade = 2f;
    public float velocidadeCorrida = 9f;
    public float velocidadeEnterrada = 6f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] mandibula;
    public Sprite gomo;

    private Estado estado = Estado.Andando;
    private float timer, recargaMordida = 1.5f, recargaCorrida = 4f, recargaMergulho = 7f, recargaAnel;
    private float proximaRachadura, anguloAnel;
    private bool golpeDado, emFuria;
    private int frente = 1;
    private Vector2 pontoMordida, centroAnel, ultimaPoca;
    private readonly List<Vector2> caminho = new List<Vector2>();
    private int passo;
    private readonly List<SpriteRenderer> gomos = new List<SpriteRenderer>();

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;
    private Vector2 Pes => PosicaoJogador - new Vector2(0f, 0.4f);
    private int Veneno => Mathf.Max(1, Mathf.RoundToInt(dano * 0.1f));

    protected override void Pensar()
    {
        if (MeiaVida && !emFuria)
        {
            emFuria = true;
            recargaAnel = 0.5f;
            EfeitoMasmorra.Anel((Vector2)transform.position, new Color(CorVeneno.r, CorVeneno.g, CorVeneno.b, 0.9f), 3f, 0.6f);
        }

        timer -= Time.deltaTime;
        recargaMordida -= Time.deltaTime;
        recargaCorrida -= Time.deltaTime;
        recargaMergulho -= Time.deltaTime;
        recargaAnel -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Andando:
                Tocar(andando, 5f);
                if (!JogadorVivo) { VelocidadeDesejada = Vector2.zero; break; }
                VelocidadeDesejada = DistanciaJogador > 2f ? DirecaoJogador * velocidade : Vector2.zero;
                Virar(DirecaoJogador);
                EscolherAtaque();
                break;

            case Estado.MirandoMordida:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 2f);
                if (timer <= 0f)
                {
                    estado = Estado.Mordendo;
                    timer = 0.4f;
                }
                break;

            case Estado.Mordendo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(mandibula, 1f);
                if (!golpeDado)
                {
                    golpeDado = true;
                    EfeitoMasmorra.Anel(pontoMordida, new Color(1f, 0.85f, 0.55f, 0.9f), RaioMordida, 0.25f);
                    if (AcertarJogador(pontoMordida + new Vector2(0f, 0.4f), RaioMordida, dano))
                        VenenoMasmorra.Aplicar(Veneno, 4f);
                }
                if (timer <= 0f) Recuperar(0.5f);
                break;

            case Estado.MirandoCorrida:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 8f);
                if (timer <= 0f)
                {
                    estado = Estado.Correndo;
                    timer = 3f;   // limite, caso uma parede segure
                    passo = 1;
                    ultimaPoca = transform.position;
                    golpeDado = false;
                    AtravessarJogadora(true);
                }
                break;

            case Estado.Correndo:
                Tocar(andando, 14f);
                Correr();
                break;

            case Estado.Afundando:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 14f);
                // Treme e some na terra.
                visual.transform.localPosition = new Vector3(Random.Range(-0.06f, 0.06f), -0.5f * (1f - Mathf.Clamp01(timer / 0.5f)), 0f);
                if (timer <= 0f)
                {
                    estado = Estado.Enterrado;
                    timer = 1.4f;
                    visual.enabled = false;
                    visual.transform.localPosition = Vector3.zero;
                    AtravessarJogadora(true);
                }
                break;

            case Estado.Enterrado:
                vida.Invulneravel = true;
                // A terra racha seguindo os pés dela.
                Vector2 ir = JogadorVivo ? Pes - (Vector2)transform.position : Vector2.zero;
                VelocidadeDesejada = ir.sqrMagnitude > 0.04f ? ir.normalized * velocidadeEnterrada : Vector2.zero;
                if (Time.time >= proximaRachadura)
                {
                    proximaRachadura = Time.time + 0.16f;
                    EfeitoMasmorra.Anel((Vector2)transform.position, CorTerra, 0.5f, 0.3f);
                }
                if (timer <= 0f)
                {
                    estado = Estado.Travando;
                    timer = 0.65f;
                    golpeDado = false;
                    EfeitoMasmorra.Marca(transform.position, CorAviso, RaioEmergir, timer);
                }
                break;

            case Estado.Travando:
                vida.Invulneravel = true;
                VelocidadeDesejada = Vector2.zero;
                if (Time.time >= proximaRachadura)
                {
                    proximaRachadura = Time.time + 0.1f;
                    EfeitoMasmorra.Anel((Vector2)transform.position + Random.insideUnitCircle * 0.6f, CorTerra, 0.35f, 0.2f);
                }
                if (timer <= 0f)
                {
                    estado = Estado.Emergindo;
                    timer = 0.5f;
                    Emergir();
                }
                break;

            case Estado.Emergindo:
                VelocidadeDesejada = Vector2.zero;
                Tocar(mandibula, 1f);
                if (timer <= 0f) Recuperar(0.8f);
                break;

            case Estado.Volta:
            case Estado.Apertando:
                Tocar(andando, 16f);
                Apertar();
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
        if (emFuria && recargaAnel <= 0f && DistanciaJogador < 7f)
        {
            estado = Estado.Volta;
            timer = TempoVolta;
            recargaAnel = Random.Range(12f, 15f);
            centroAnel = Pes;
            Vector2 de = (Vector2)transform.position - centroAnel;
            anguloAnel = Mathf.Atan2(de.y / 0.75f, de.x) * Mathf.Rad2Deg;
            golpeDado = false;
            AtravessarJogadora(true);
            EfeitoMasmorra.Marca(centroAnel, CorAviso, RaioAnel, TempoVolta + TempoAperto);
        }
        else if (DistanciaJogador < 2.8f && recargaMordida <= 0f)
        {
            estado = Estado.MirandoMordida;
            timer = 0.5f;
            golpeDado = false;
            recargaMordida = Random.Range(1.6f, 2.4f);
            Virar(DirecaoJogador);
            pontoMordida = (Vector2)transform.position + new Vector2(frente * 2.1f, 0.1f);
            EfeitoMasmorra.Marca(pontoMordida, CorAviso, RaioMordida, timer);
        }
        else if (recargaMergulho <= 0f)
        {
            estado = Estado.Afundando;
            timer = 0.5f;
            recargaMergulho = Random.Range(9f, 12f);
            EfeitoMasmorra.Anel((Vector2)transform.position, CorTerra, 2f, 0.5f);
        }
        else if (recargaCorrida <= 0f && DistanciaJogador > 2.5f)
        {
            // Caminho em S: começa nele, passa por ela e segue um pouco.
            estado = Estado.MirandoCorrida;
            timer = 0.9f;
            recargaCorrida = Random.Range(6f, 8f);
            Vector2 a = transform.position, fim = Pes + DirecaoJogador * 3f;
            Vector2 lado = Vector2.Perpendicular((fim - a).normalized) * 1.7f;
            caminho.Clear();
            caminho.Add(a);
            caminho.Add(Vector2.Lerp(a, fim, 0.3f) + lado);
            caminho.Add(Vector2.Lerp(a, fim, 0.65f) - lado);
            caminho.Add(fim);
            for (int i = 0; i < caminho.Count - 1; i++)
                EfeitoMasmorra.Faixa(caminho[i], caminho[i + 1], 1.2f, CorAviso, timer);
        }
    }

    private void Correr()
    {
        if (passo >= caminho.Count || timer <= 0f)
        {
            AtravessarJogadora(false);
            Recuperar(0.7f);
            return;
        }
        Vector2 ir = caminho[passo] - (Vector2)transform.position;
        if (ir.magnitude < 0.35f) { passo++; return; }
        VelocidadeDesejada = ir.normalized * velocidadeCorrida;
        Virar(ir);
        if (!golpeDado && AcertarJogador((Vector2)transform.position + new Vector2(frente * 1f, 0.4f), 1.2f, Mathf.RoundToInt(dano * 1.1f)))
        {
            golpeDado = true;
            VenenoMasmorra.Aplicar(Veneno, 4f);
        }
        if (Vector2.Distance(ultimaPoca, transform.position) >= 0.95f)
        {
            ultimaPoca = transform.position;
            ZonaMasmorra.PocaToxica(ultimaPoca, 4.5f, Mathf.Max(1, Mathf.RoundToInt(dano * 0.08f)), 0.8f);
        }
    }

    private void Emergir()
    {
        visual.enabled = true;
        vida.Invulneravel = false;
        AtravessarJogadora(false);
        Vector2 centro = transform.position;
        EfeitoMasmorra.Anel(centro, CorTerra, RaioEmergir, 0.4f);
        EfeitoMasmorra.Anel(centro, new Color(1f, 0.85f, 0.55f, 0.85f), RaioEmergir * 0.6f, 0.3f);
        if (JogadorVivo && Vector2.Distance(Pes, centro) <= RaioEmergir)
        {
            ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 1.6f));
            VenenoMasmorra.Aplicar(Veneno, 4f);
        }
    }

    // Anel que Aperta: primeiro a volta (os gomos vão ficando para trás),
    // depois o anel inteiro encolhe até o centro.
    private void Apertar()
    {
        float raio;
        if (estado == Estado.Volta)
        {
            float t = 1f - Mathf.Clamp01(timer / TempoVolta);
            raio = RaioAnel;
            float a = anguloAnel + 360f * t;
            int precisa = Mathf.Min(GomosNoAnel, Mathf.FloorToInt(t * GomosNoAnel) + 1);
            while (gomos.Count < precisa) gomos.Add(NovoGomo());
            PosicionarGomos(raio, a);
            IrPara(PontoNoAnel(a, raio));
            if (timer <= 0f)
            {
                estado = Estado.Apertando;
                timer = TempoAperto;
                anguloAnel = a;
            }
        }
        else
        {
            float t = 1f - Mathf.Clamp01(timer / TempoAperto);
            raio = Mathf.Lerp(RaioAnel, RaioAnelFechado, t * t * (3f - 2f * t));
            float a = anguloAnel + 120f * t;
            PosicionarGomos(raio, a);
            IrPara(PontoNoAnel(a, raio));

            // Cruzar o anel (ou ficar em cima dele) arranha.
            if (JogadorVivo && Mathf.Abs(DistanciaNoAnel(Pes) - raio) < 0.35f)
                AcertarJogador(PosicaoJogador, 99f, Mathf.RoundToInt(dano * 0.5f));

            if (timer <= 0f)
            {
                // Fechou: quem ficou dentro leva o aperto.
                EfeitoMasmorra.Anel(centroAnel, new Color(CorVeneno.r, CorVeneno.g, CorVeneno.b, 0.95f), RaioAnelFechado + 0.6f, 0.35f);
                if (JogadorVivo && DistanciaNoAnel(Pes) <= RaioAnelFechado + 0.5f)
                {
                    ProjetilMasmorra.Ferir(Mathf.RoundToInt(dano * 2f));
                    VenenoMasmorra.Aplicar(Mathf.RoundToInt(Veneno * 1.5f), 5f);
                }
                LimparGomos();
                AtravessarJogadora(false);
                Recuperar(1.2f);
            }
        }
    }

    // O anel é achatado em y (vista 3/4), como as marcas no chão.
    private Vector2 PontoNoAnel(float graus, float raio)
    {
        float a = graus * Mathf.Deg2Rad;
        return centroAnel + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.75f) * raio;
    }

    private float DistanciaNoAnel(Vector2 p)
    {
        Vector2 d = p - centroAnel;
        return new Vector2(d.x, d.y / 0.75f).magnitude;
    }

    private void PosicionarGomos(float raio, float anguloCabeca)
    {
        // Os gomos ficam atrás da cabeça, espalhados pelo resto da volta.
        for (int i = 0; i < gomos.Count; i++)
        {
            float a = anguloCabeca - 20f - i * (340f / GomosNoAnel);
            Vector2 p = PontoNoAnel(a, raio);
            gomos[i].transform.position = p;
            gomos[i].flipX = Mathf.Sin(a * Mathf.Deg2Rad) > 0f;
            OrdenarPelaBase.Ajustar(gomos[i].gameObject);
        }
    }

    private SpriteRenderer NovoGomo()
    {
        var sr = new GameObject("Gomo da Centopeia").AddComponent<SpriteRenderer>();
        sr.sprite = gomo;
        sr.sortingOrder = visual.sortingOrder;
        sr.sharedMaterial = visual.sharedMaterial;
        sr.color = corBase;
        return sr;
    }

    private void LimparGomos()
    {
        foreach (SpriteRenderer g in gomos)
            if (g != null) Destroy(g.gameObject);
        gomos.Clear();
    }

    // Anda até o ponto do anel (rápido; a física ainda respeita as paredes).
    private void IrPara(Vector2 alvo)
    {
        Vector2 ir = alvo - (Vector2)transform.position;
        VelocidadeDesejada = Vector2.ClampMagnitude(ir / Mathf.Max(Time.fixedDeltaTime, 0.02f), 22f);
        if (ir.sqrMagnitude > 0.0004f) Virar(ir);
    }

    private void Virar(Vector2 direcao)
    {
        if (Mathf.Abs(direcao.x) > 0.05f) frente = direcao.x > 0f ? 1 : -1;
        visual.flipX = frente < 0;
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
        vida.Invulneravel = false;
        visual.enabled = true;
        visual.transform.localPosition = Vector3.zero;
    }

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
        visual.enabled = true;
        LimparGomos();
        AtravessarJogadora(false);
        base.AoMorrer();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        LimparGomos();
    }
}
