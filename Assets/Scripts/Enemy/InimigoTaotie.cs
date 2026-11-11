using System.Collections.Generic;
using UnityEngine;

// Taotie, a Fera Devoradora (chefe da arena do andar 50). Pesado e guloso;
// quatro ataques, como os outros chefes:
//  - Mordida (perto): abre a boca, marca o chão à frente, avança e morde;
//    quem leva é jogada para trás.
//  - Inspirar Devorador: enche o peito e puxa a jogadora para a boca (um
//    cone de ar na frente dele); correndo para trás ela resiste. Quem chega
//    na boca no fim leva uma mordida.
//  - Cuspe de Lava: 3 marcas no chão, 3 bolas de lava em arco e poças de
//    lava que queimam por alguns segundos.
//  - Fome Insaciável (abaixo de 50% da vida): rochas de obsidiana brotam em
//    volta e voam para a boca (machucam quem estiver no caminho); ele
//    cresce, esquenta, marca um círculo grande e solta um anel de lava.
//    É preciso sair do círculo a tempo.
public class InimigoTaotie : InimigoBase
{
    private enum Estado { Andando, Mordida, Inspirar, Cuspe, Devorar, Aquecer, Recuperando }

    private const float RaioMordida = 1.5f;
    private const float AlcanceSopro = 8f, AnguloSopro = 70f, ForcaPuxao = 3.6f;
    private const float RaioBolaLava = 1f;
    private const float RaioAnel = 4.5f;
    private const float Crescer = 1.15f;
    private static readonly Color CorAviso = new Color(1f, 0.45f, 0.25f);
    private static readonly Color CorLava = new Color(1f, 0.55f, 0.18f, 0.95f);
    private static readonly Color CorQuente = new Color(1f, 0.62f, 0.5f);

    [Header("Movimento")]
    public float velocidadeAndar = 1.1f;

    [Header("Animações (desenhadas pelo ArteInimigos)")]
    public Sprite[] andando;
    public Sprite[] mordendo;
    public Sprite[] inspirando;
    public Sprite bolaLava;
    public Sprite pocaLava;
    public Sprite rocha;

    private Estado estado = Estado.Andando;
    private float timer, recargaMordida = 1.5f, recargaSopro = 5f, recargaCuspe = 3f, recargaFuria;
    private bool golpeDado, emFuria;
    private int lado = 1;
    private Vector2 pontoMordida;
    private readonly List<Vector2> alvosLava = new List<Vector2>();
    private readonly List<Transform> rochas = new List<Transform>();
    private Vector3 escalaNormal;
    private Color corNormal;
    private float proximoRisco;
    private Player controleJogadora;

    private bool MeiaVida => vida.CurrentHealth <= vida.MaxHealth * 0.5f;
    private float Escala => transform.localScale.y / Mathf.Max(0.01f, escalaNormal.y);
    // Boca e centro do corpo (o desenho olha para a direita; espelha com o lado).
    private Vector2 Boca => (Vector2)transform.position + new Vector2(lado * 1.8f, 0.9f) * Escala;
    private Vector2 Corpo => (Vector2)transform.position + new Vector2(0f, 1.2f) * Escala;
    private Vector2 PesJogadora => PosicaoJogador - new Vector2(0f, 0.4f);

    protected override void Awake()
    {
        base.Awake();
        escalaNormal = transform.localScale;
    }

    private void Start()
    {
        // Guardado depois do ChefeMasmorra tingir (chefes 70/90).
        escalaNormal = transform.localScale;
        corNormal = corBase;
    }

    protected override void Pensar()
    {
        if (MeiaVida && !emFuria)
        {
            emFuria = true;
            recargaFuria = 0.8f;
            EfeitoMasmorra.Anel(Corpo, CorLava, 3.5f, 0.6f);
        }

        timer -= Time.deltaTime;
        recargaMordida -= Time.deltaTime;
        recargaSopro -= Time.deltaTime;
        recargaCuspe -= Time.deltaTime;
        recargaFuria -= Time.deltaTime;

        switch (estado)
        {
            case Estado.Andando:
                Tocar(andando, 4f);
                VoltarAoNormal();
                if (!JogadorVivo) { VelocidadeDesejada = Vector2.zero; break; }
                Virar();
                VelocidadeDesejada = DistanciaJogador > 2.6f ? DirecaoJogador * velocidadeAndar : Vector2.zero;
                EscolherAtaque();
                break;

            case Estado.Mordida:
                if (timer > 0f)
                {
                    VelocidadeDesejada = Vector2.zero;
                    Tocar(inspirando, 1f);   // boca bem aberta antes de avançar
                }
                else
                {
                    Tocar(mordendo, 1f);
                    VelocidadeDesejada = timer > -0.15f ? new Vector2(lado * 6f, 0f) : Vector2.zero;
                    if (!golpeDado)
                    {
                        golpeDado = true;
                        if (AcertarJogador(pontoMordida, RaioMordida, Mathf.RoundToInt(dano * 1.2f))) Empurrar(10f, 0.25f);
                    }
                }
                if (timer <= -0.5f) Recuperar(0.6f);
                break;

            case Estado.Inspirar:
                VelocidadeDesejada = Vector2.zero;
                Tocar(inspirando, 1f);
                if (timer < 2.2f)
                {
                    // 0,6 s de aviso antes de puxar; depois o cone fica marcado enquanto puxa.
                    if (!golpeDado)
                    {
                        golpeDado = true;
                        EfeitoMasmorra.Cone(Boca, new Vector2(lado, 0f), AlcanceSopro, AnguloSopro, new Color(1f, 0.85f, 0.7f, 0.5f), 2.2f);
                    }
                    Sugar();
                }
                if (timer <= 0f)
                {
                    // Quem chegou na boca leva a dentada.
                    if (AcertarJogador(Boca, 1.3f, Mathf.RoundToInt(dano * 1.3f))) Empurrar(9f, 0.3f);
                    Tocar(mordendo, 1f);
                    Recuperar(0.8f);
                }
                break;

            case Estado.Cuspe:
                VelocidadeDesejada = Vector2.zero;
                Tocar(timer > 0.3f ? andando : mordendo, timer > 0.3f ? 1f : 1f);
                if (timer <= 0f)
                {
                    CuspirLava();
                    Recuperar(0.8f);
                }
                break;

            case Estado.Devorar:
                VelocidadeDesejada = Vector2.zero;
                Tocar(inspirando, 1f);
                Devorar();
                if (timer <= 0f)
                {
                    LimparRochas();
                    estado = Estado.Aquecer;
                    timer = 1.3f;
                    EfeitoMasmorra.Marca(transform.position + new Vector3(0f, 0.4f, 0f), CorAviso, RaioAnel, timer);
                }
                break;

            case Estado.Aquecer:
                VelocidadeDesejada = Vector2.zero;
                Tocar(andando, 1f);
                // Esquenta: pisca entre o vermelho e a cor da fúria.
                corBase = Color.Lerp(CorQuente, new Color(1f, 0.85f, 0.5f), Mathf.PingPong(Time.time * 6f, 1f));
                if (timer <= 0f)
                {
                    SoltarAnel();
                    Recuperar(1.2f);
                }
                break;

            case Estado.Recuperando:
                VelocidadeDesejada = Vector2.zero;
                if (timer < 0.5f) Tocar(andando, 2f);
                if (timer <= 0f) estado = Estado.Andando;
                break;
        }
    }

    private void EscolherAtaque()
    {
        if (emFuria && recargaFuria <= 0f)
        {
            estado = Estado.Devorar;
            timer = 2.2f;
            recargaFuria = Random.Range(14f, 17f);
            BrotarRochas();
        }
        else if (DistanciaJogador < 3.2f && recargaMordida <= 0f)
        {
            estado = Estado.Mordida;
            timer = 0.55f;
            golpeDado = false;
            recargaMordida = Random.Range(2.2f, 3f);
            pontoMordida = (Vector2)transform.position + new Vector2(lado * 2.6f, 0.5f) * Escala;
            EfeitoMasmorra.Marca(pontoMordida - new Vector2(0f, 0.3f), CorAviso, RaioMordida, timer);
        }
        else if (DistanciaJogador < AlcanceSopro - 0.5f && recargaSopro <= 0f)
        {
            estado = Estado.Inspirar;
            timer = 2.8f;
            golpeDado = false;
            recargaSopro = Random.Range(9f, 12f);
            EfeitoMasmorra.Cone(Boca, new Vector2(lado, 0f), AlcanceSopro, AnguloSopro, new Color(1f, 1f, 1f, 0.8f), 0.6f);
        }
        else if (DistanciaJogador < 9f && recargaCuspe <= 0f)
        {
            estado = Estado.Cuspe;
            timer = 0.9f;
            recargaCuspe = Random.Range(5.5f, 7f);
            alvosLava.Clear();
            alvosLava.Add(PesJogadora);
            for (int i = 0; i < 2; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                alvosLava.Add(PesJogadora + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * Random.Range(1.8f, 2.6f));
            }
            foreach (Vector2 p in alvosLava) EfeitoMasmorra.Marca(p, CorAviso, RaioBolaLava, timer + 0.9f);
        }
    }

    // Vira para o lado da jogadora (pesado: só quando ela passa bem do meio).
    private void Virar()
    {
        float dx = PosicaoJogador.x - transform.position.x;
        if (Mathf.Abs(dx) > 0.6f) lado = dx > 0f ? 1 : -1;
        visual.flipX = lado < 0;
    }

    private Player Controle()
    {
        if (controleJogadora == null && jogador != null) controleJogadora = jogador.GetComponent<Player>();
        return controleJogadora;
    }

    private void Empurrar(float forca, float segundos)
    {
        Player p = Controle();
        if (p == null) return;
        Vector2 dir = PosicaoJogador - (Vector2)transform.position;
        if (dir.sqrMagnitude < 0.01f) dir = new Vector2(lado, 0f);
        p.Arrastar(dir.normalized * forca, segundos);
    }

    // Inspirar Devorador: puxa quem estiver no cone da frente e mostra o ar entrando.
    private void Sugar()
    {
        Vector2 frente = new Vector2(lado, 0f);
        if (JogadorVivo && EfeitoMasmorra.NoCone(PosicaoJogador, Boca, frente, AlcanceSopro, AnguloSopro))
        {
            Player p = Controle();
            Vector2 paraBoca = Boca - PosicaoJogador;
            if (p != null && paraBoca.sqrMagnitude > 0.2f) p.Arrastar(paraBoca.normalized * ForcaPuxao, 0.1f);
        }
        if (Time.time >= proximoRisco)
        {
            proximoRisco = Time.time + 0.08f;
            float a = Random.Range(-AnguloSopro * 0.5f, AnguloSopro * 0.5f) * Mathf.Deg2Rad;
            Vector2 de = Boca + new Vector2(Mathf.Cos(a) * lado, Mathf.Sin(a)) * Random.Range(3f, AlcanceSopro);
            Risco(de, Boca, new Color(1f, 1f, 1f, 0.55f), 0.35f, new Vector3(0.14f, 0.05f, 1f));
        }
    }

    private void CuspirLava()
    {
        int forca = dano, queima = Mathf.Max(1, Mathf.RoundToInt(dano * 0.12f));
        Sprite poca = pocaLava;
        Material mat = visual.sharedMaterial;
        for (int i = 0; i < alvosLava.Count; i++)
        {
            ProjetilMasmorra.Arco(Boca, alvosLava[i], 2.2f, 0.75f + i * 0.12f, bolaLava, mat, ponto =>
            {
                EfeitoMasmorra.Anel(ponto, CorLava, RaioBolaLava, 0.35f);
                Transform j = ProjetilMasmorra.Jogadora;
                if (j != null && Vector2.Distance((Vector2)j.position + new Vector2(0f, -0.9f), ponto) <= RaioBolaLava)
                    ProjetilMasmorra.Ferir(forca);
                ZonaMasmorra.Brasa(ponto, poca, mat, 5f, queima, 0.9f, 0.45f);
            });
        }
    }

    // Fome Insaciável, 1ª parte: rochas brotam em volta.
    private void BrotarRochas()
    {
        LimparRochas();
        for (int i = 0; i < 7; i++)
        {
            float a = (i + Random.value * 0.5f) * Mathf.PI * 2f / 7f;
            Vector2 p = Corpo + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.7f) * Random.Range(3.5f, 5f);
            var go = new GameObject("Rocha de Obsidiana");
            go.transform.position = p;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = rocha;
            sr.sortingOrder = 30;
            if (visual.sharedMaterial != null) sr.sharedMaterial = visual.sharedMaterial;
            Destroy(go, 4f);   // por garantia, se o Taotie morrer no meio
            rochas.Add(go.transform);
            EfeitoMasmorra.Anel(p, new Color(1f, 0.7f, 0.4f, 0.8f), 0.6f, 0.3f);
        }
    }

    // 2ª parte: as rochas voam para a boca (cada vez mais rápido) e ele cresce.
    private void Devorar()
    {
        float t = 1f - Mathf.Clamp01(timer / 2.2f);
        transform.localScale = escalaNormal * Mathf.Lerp(1f, Crescer, t);
        corBase = Color.Lerp(corNormal, CorQuente, t);
        if (t < 0.25f) return;   // primeiro elas aparecem paradas
        int forca = Mathf.Max(1, Mathf.RoundToInt(dano * 0.5f));
        for (int i = rochas.Count - 1; i >= 0; i--)
        {
            Transform r = rochas[i];
            if (r == null) { rochas.RemoveAt(i); continue; }
            r.position = Vector2.MoveTowards(r.position, Boca, (2f + 14f * (t - 0.25f)) * Time.deltaTime);
            r.Rotate(0f, 0f, 300f * Time.deltaTime);
            if (JogadorVivo && Vector2.Distance(r.position, PosicaoJogador) < 0.55f) ProjetilMasmorra.Ferir(forca);
            if (Vector2.Distance(r.position, Boca) < 0.3f)
            {
                EfeitoMasmorra.Anel(Boca, CorLava, 0.6f, 0.25f);
                Destroy(r.gameObject);
                rochas.RemoveAt(i);
            }
        }
    }

    private void LimparRochas()
    {
        foreach (Transform r in rochas) if (r != null) Destroy(r.gameObject);
        rochas.Clear();
    }

    // 3ª parte: o anel de lava. Queima quem ficou dentro do círculo.
    private void SoltarAnel()
    {
        Vector2 centro = (Vector2)transform.position + new Vector2(0f, 0.4f);
        EfeitoMasmorra.Anel(centro, CorLava, RaioAnel, 0.5f);
        EfeitoMasmorra.Anel(centro, new Color(1f, 0.85f, 0.4f, 0.8f), RaioAnel * 0.7f, 0.4f);
        if (JogadorVivo && Vector2.Distance(PesJogadora, centro) <= RaioAnel)
        {
            if (AcertarJogador(PosicaoJogador, 99f, Mathf.RoundToInt(dano * 1.6f)))
                QueimaduraMasmorra.Aplicar(Mathf.Max(1, Mathf.RoundToInt(dano * 0.12f)), 3f);
        }
        int queima = Mathf.Max(1, Mathf.RoundToInt(dano * 0.12f));
        for (int i = 0; i < 8; i++)
        {
            float a = (i + Random.value * 0.4f) * Mathf.PI * 2f / 8f;
            Vector2 p = centro + new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.6f) * RaioAnel * Random.Range(0.8f, 0.95f);
            ZonaMasmorra.Brasa(p, pocaLava, visual.sharedMaterial, 3f, queima, 0.9f, 0.45f);
        }
    }

    // Depois da fúria volta ao tamanho e à cor de antes, aos poucos.
    private void VoltarAoNormal()
    {
        if (escalaNormal == Vector3.zero) return;
        transform.localScale = Vector3.MoveTowards(transform.localScale, escalaNormal, 0.3f * Time.deltaTime);
        corBase = Color.Lerp(corBase, corNormal, 3f * Time.deltaTime);
    }

    // Risquinho branco que corre de um ponto a outro (o ar sendo sugado).
    private static void Risco(Vector2 de, Vector2 ate, Color cor, float duracao, Vector3 escala)
    {
        var go = new GameObject("Ar Sugado");
        go.transform.position = de;
        go.transform.localScale = escala;
        Vector2 d = ate - de;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = EfeitoMasmorra.DiscoBranco;
        sr.color = cor;
        sr.sortingOrder = 25;
        go.AddComponent<RiscoMovel>().Iniciar(de, ate, duracao);
    }

    private void Recuperar(float tempo)
    {
        estado = Estado.Recuperando;
        timer = tempo;
    }

    protected override void AoMorrer()
    {
        LimparRochas();
        base.AoMorrer();
    }
}
