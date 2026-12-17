using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

// Pesca com a vara na mão (clique esquerdo, via UsarItemDaMao):
//  1. de frente para a água, o clique lança a boia (gasta estamina): a vara
//     vai para trás, joga para a frente e a boia voa em arco até a água;
//  2. a boia balança até um peixe morder (4 a 10 s); um "!" aparece em cima
//     da jogadora, a boia afunda e a ponta da vara enverga;
//  3. clicar logo (menos de 1 s) fisga e abre o MinigamePesca; demorar deixa
//     o peixe escapar. Clicar antes da mordida recolhe a linha.
// A vara e a linha são desenhadas com LineRenderer (vara de bambu com cabo de
// laca, linha com curva quando frouxa e reta quando o peixe puxa). Virada para
// cima, a vara fica atrás do corpo.
// Água = tiles do Tilemap "Water" (fazenda, vila) ou o desenho de um lago
// ("Lago de Carpas" da floresta). O peixe sorteado depende da cena e da hora
// (ItemPeixe). Fica no objeto da jogadora (criado na primeira pesca).
public class Pescaria : MonoBehaviour
{
    private enum Estado { Parada, Lancando, Esperando, Mordida }

    private const int CustoEstamina = 4;
    private const float TempoLancamento = 0.6f;     // vara para trás, para a frente e boia voando
    private const float SoltaBoia = 0.32f;          // momento do lançamento em que a boia sai
    private const float JanelaMordida = 0.9f;
    private const float EsperaMinima = 4f, EsperaMaxima = 10f;
    private const float AlturaPes = -1.05f;         // do pivô da jogadora até os pés
    private const float ComprimentoVara = 1.25f;
    private const int PontosLinha = 10;

    private Estado estado = Estado.Parada;
    private Player jogadora;
    private PlayerHealth vida;
    private PlayerActionArea area;
    private InventoryManager inventario;

    private GameObject boia, exclamacao;
    private LineRenderer vara, contornoVara, linha;
    private Vector3 pontoAgua;
    private Vector2 direcao;          // direção cardinal para onde ela olha
    private float timer;
    private float esperaMordida;
    private ItemPeixe peixeDaVez;

    // Corpo da jogadora durante a pesca (o Animator fica desligado e a pose vem da PosesPesca).
    private Animator animador;
    private SpriteRenderer corpo;
    private PosesPesca poses;
    private int quadro;

    private static Sprite spriteBoia, spriteExclamacao;
    private static Material materialLinha;

    public bool Pescando => estado != Estado.Parada;

    private void Awake()
    {
        jogadora = GetComponent<Player>();
        vida = GetComponent<PlayerHealth>();
        area = GetComponent<PlayerActionArea>();
        inventario = GetComponent<InventoryManager>();
        animador = GetComponent<Animator>();
        corpo = GetComponent<SpriteRenderer>();
    }

    // Clique com a vara na mão.
    public void Usar(ItemFerramenta itemVara)
    {
        switch (estado)
        {
            case Estado.Parada: Lancar(); break;
            case Estado.Esperando: Recolher("Você recolheu a linha."); break;
            case Estado.Mordida: Fisgar(); break;
        }
    }

    private void Lancar()
    {
        // Só as 4 direções: na diagonal, vale o eixo mais forte.
        Vector2 olhar = area != null ? area.FacingDirection : Vector2.down;
        if (olhar.sqrMagnitude < 0.01f) olhar = Vector2.down;
        direcao = Mathf.Abs(olhar.x) >= Mathf.Abs(olhar.y) ? new Vector2(Mathf.Sign(olhar.x), 0f) : new Vector2(0f, Mathf.Sign(olhar.y));

        if (!AchaAgua(out pontoAgua))
        {
            AvisoTela.Mostrar("Pesca", "Fique de frente para a água para lançar a linha.", TemaUI.CremeApagado, 2f);
            return;
        }
        if (jogadora != null && !jogadora.TryBeginAction()) return;
        if (vida != null && !vida.UseToolStamina(CustoEstamina))
        {
            jogadora?.EndAction();
            AvisoTela.Mostrar("Cansada demais", "Descanse um pouco antes de pescar.", TemaUI.VermelhoAviso, 2f);
            return;
        }

        // A jogadora passa a fazer as poses de pesca (o Animator volta ao recolher).
        poses = PosesPesca.Carregar();
        if (poses != null && animador != null) animador.enabled = false;

        CriarVisual();
        estado = Estado.Lancando;
        timer = 0f;
    }

    private void Update()
    {
        if (estado == Estado.Parada) return;

        // Trocou de item na mão: recolhe a linha.
        if (!(inventario != null && inventario.SelectedItem is ItemFerramenta f && f.tipo == TipoFerramenta.Pesca))
        {
            Recolher(null);
            return;
        }

        timer += Time.deltaTime;
        float giro = 0f;        // graus da vara em relação à posição de descanso (+ = para trás)
        float envergar = 0f;    // quanto a ponta é puxada para a boia
        float frouxa = 0.35f;   // quanto a linha cai entre a ponta e a boia
        Vector3 posBoia = pontoAgua;
        bool boiaNaVara = false;

        switch (estado)
        {
            case Estado.Lancando:
            {
                // 0-0,2 s: vara para trás; 0,2-0,32 s: joga para a frente; depois volta ao descanso.
                float t = timer;
                if (t < 0.2f) giro = Mathf.Lerp(0f, 70f, t / 0.2f);
                else if (t < SoltaBoia) giro = Mathf.Lerp(70f, -30f, (t - 0.2f) / (SoltaBoia - 0.2f));
                else giro = Mathf.Lerp(-30f, 0f, Mathf.Clamp01((t - SoltaBoia) / 0.2f));

                if (t < SoltaBoia)
                {
                    boiaNaVara = true;
                    frouxa = 0f;
                }
                else
                {
                    // A boia voa em arco da ponta até a água.
                    float u = Mathf.Clamp01((t - SoltaBoia) / (TempoLancamento - SoltaBoia));
                    posBoia = Vector3.Lerp(PontaDaVara(giro, 0f), pontoAgua, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * 1.4f;
                    frouxa = 0.1f;
                }

                if (timer >= TempoLancamento)
                {
                    EfeitoMasmorra.Anel(pontoAgua, new Color(0.8f, 0.92f, 1f, 0.8f), 0.5f, 0.4f);
                    estado = Estado.Esperando;
                    timer = 0f;
                    peixeDaVez = ItemPeixe.Sortear(SceneManager.GetActiveScene().name, TimeManager.Instance != null ? TimeManager.Instance.hour : 12);
                    esperaMordida = Random.Range(EsperaMinima, EsperaMaxima) * (Clima.Chovendo ? 0.7f : 1f);   // com chuva os peixes mordem mais rápido
                }
                break;
            }
            case Estado.Esperando:
                posBoia += Vector3.up * Mathf.Sin(timer * 3f) * 0.04f;
                giro = Mathf.Sin(timer * 1.3f) * 2f;   // a mão mexe de leve
                if (timer >= esperaMordida)
                {
                    if (peixeDaVez == null)
                    {
                        Recolher("Nada morde por aqui. Tente outra água ou outra hora.");
                        return;
                    }
                    estado = Estado.Mordida;
                    timer = 0f;
                    exclamacao.SetActive(true);
                    EfeitoMasmorra.Anel(pontoAgua, new Color(1f, 1f, 1f, 0.9f), 0.7f, 0.3f);
                }
                break;
            case Estado.Mordida:
                // A boia afunda e treme; a ponta enverga; a linha estica.
                posBoia += Vector3.down * 0.12f + Vector3.right * Mathf.Sin(timer * 30f) * 0.03f;
                envergar = 0.35f + Mathf.Sin(timer * 25f) * 0.08f;
                frouxa = 0f;
                exclamacao.transform.position = transform.position + new Vector3(0f, 1.35f + Mathf.Abs(Mathf.Sin(timer * 10f)) * 0.1f, 0f);
                if (timer >= JanelaMordida) Recolher("O peixe escapou... Clique assim que aparecer o \"!\".");
                break;
        }
        if (estado == Estado.Parada) return;

        AplicarPose();
        Vector3 ponta = PontaDaVara(giro, envergar, posBoia);
        if (boiaNaVara) posBoia = ponta + Vector3.down * 0.25f;
        DesenharVara(giro, envergar, posBoia);
        boia.transform.position = posBoia;
        DesenharLinha(ponta, posBoia + Vector3.up * 0.08f, frouxa);
    }

    private void Fisgar()
    {
        ItemPeixe peixe = peixeDaVez;
        exclamacao.SetActive(false);
        estado = Estado.Esperando;   // fica parada (o minijogo pausa o jogo)
        timer = -999f;               // não dispara outra mordida enquanto puxa
        MinigamePesca.Abrir(peixe, pescou =>
        {
            if (pescou)
            {
                bool coube = inventario != null && inventario.AddItem(peixe, 1);
                Recolher(null);
                if (coube) AvisoTela.Mostrar($"Pescou: {peixe.itemName}!", peixe.descricao, CorDaRaridade(peixe), 2.8f);
                else AvisoTela.Mostrar("Mochila cheia", $"O {peixe.itemName} voltou para a água.", TemaUI.VermelhoAviso, 2.4f);
            }
            else
            {
                Recolher("O peixe se soltou da linha.");
            }
        });
    }

    private void Recolher(string aviso)
    {
        estado = Estado.Parada;
        if (vara != null) Destroy(vara.gameObject);
        if (contornoVara != null) Destroy(contornoVara.gameObject);
        if (boia != null) Destroy(boia);
        if (exclamacao != null) Destroy(exclamacao);
        if (linha != null) Destroy(linha.gameObject);
        if (animador != null) animador.enabled = true;
        jogadora?.EndAction();
        if (!string.IsNullOrEmpty(aviso)) AvisoTela.Mostrar("Pesca", aviso, TemaUI.CremeApagado, 2.2f);
    }

    private void OnDisable()
    {
        if (estado != Estado.Parada) Recolher(null);
    }

    public static Color CorDaRaridade(ItemPeixe p) => p == null ? TemaUI.Creme :
        p.peso <= 2 ? TemaUI.Ouro : p.peso <= 12 ? (Color)new Color32(180, 140, 255, 255) : p.peso <= 40 ? TemaUI.Jade : TemaUI.Creme;

    // ------------------------------------------------------------------
    // Água
    // ------------------------------------------------------------------

    // Procura água a 1,5-3,5 unidades à frente dos pés.
    private bool AchaAgua(out Vector3 ponto)
    {
        var tilemaps = new List<Tilemap>();
        foreach (Tilemap t in FindObjectsByType<Tilemap>())
        {
            string n = t.gameObject.name;
            if (n.Contains("Water") || n.Contains("Agua") || n.Contains("Água")) tilemaps.Add(t);
        }
        var lagos = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>())
        {
            if (sr.gameObject.name.Contains("Lago")) lagos.Add(sr);
        }

        Vector3 pes = transform.position + new Vector3(0f, AlturaPes, 0f);
        for (float d = 1.5f; d <= 3.5f; d += 0.5f)
        {
            Vector3 p = pes + (Vector3)(direcao * d);
            foreach (Tilemap t in tilemaps)
            {
                if (t.HasTile(t.WorldToCell(p))) { ponto = p; return true; }
            }
            foreach (SpriteRenderer sr in lagos)
            {
                Bounds b = sr.bounds;
                b.Expand(new Vector3(-b.size.x * 0.2f, -b.size.y * 0.3f, 0f));   // só o miolo do lago, não a margem
                p.z = b.center.z;
                if (b.Contains(p)) { ponto = new Vector3(p.x, p.y, 0f); return true; }
            }
        }
        ponto = Vector3.zero;
        return false;
    }

    // ------------------------------------------------------------------
    // Vara, linha, boia e o "!"
    // ------------------------------------------------------------------

    // Lado da mão que segura a vara (de lado: a frente; de frente/costas: a direita).
    private float Lado => direcao.x != 0f ? direcao.x : 1f;

    // De frente a vara parte apontando para baixo: gira mais para subir no arremesso.
    private float FatorGiro => direcao.y < 0f ? 1.8f : 1f;

    // Quadro da pose: de lado, 0 = braços para trás no alto, 2 = braços para a
    // frente no alto (meio do arremesso), 3 = braços baixos de olhos fechados
    // (puxando na mordida), 5 = braços baixos de olhos abertos (esperando). De frente/costas só há
    // quadros limpos de braços no alto (0) e segurando (4).
    private int QuadroDaPose()
    {
        bool lado = direcao.x != 0f;
        bool armando = estado == Estado.Lancando && timer < 0.2f;
        if (armando) return 0;
        // De lado: braços altos (2) só no meio do arremesso; esperando e na mordida, braços baixos (3).
        // Na mordida, braços baixos de olhos fechados (3, fazendo força); esperando,
        // o mesmo quadro de olhos abertos (5, se existir).
        if (lado)
        {
            if (estado == Estado.Lancando && timer < SoltaBoia + 0.1f) return 2;
            if (estado == Estado.Mordida) return 3;
            return poses.lado != null && poses.lado.Length > 5 ? 5 : 3;
        }
        return 4;
    }

    private void AplicarPose()
    {
        if (poses == null || corpo == null) return;
        Sprite[] quadros = direcao.x != 0f ? poses.lado : direcao.y < 0f ? poses.baixo : poses.cima;
        if (quadros == null || quadros.Length == 0) return;
        quadro = Mathf.Clamp(QuadroDaPose(), 0, quadros.Length - 1);
        corpo.sprite = quadros[quadro];
        if (direcao.x != 0f) corpo.flipX = direcao.x < 0f;   // o lado esquerdo é o direito espelhado
    }

    // Onde fica a mão em relação ao pivô (meio do corpo): a da pose atual, se houver.
    private Vector3 Mao()
    {
        if (poses != null)
        {
            Vector2[] maos = direcao.x != 0f ? poses.maoLado : direcao.y < 0f ? poses.maoBaixo : poses.maoCima;
            if (maos != null && quadro < maos.Length)
            {
                Vector2 m = maos[quadro];
                if (direcao.x < 0f) m.x = -m.x;
                return transform.position + (Vector3)m;
            }
        }
        if (direcao.x != 0f) return transform.position + new Vector3(direcao.x * 0.3f, -0.25f, 0f);
        if (direcao.y > 0f) return transform.position + new Vector3(0.32f, -0.05f, 0f);
        return transform.position + new Vector3(0.32f, -0.3f, 0f);
    }

    // Direção da vara em descanso: de lado, para a frente e para cima (50°);
    // de frente/costas, para cima e um pouco para o lado da mão.
    private Vector2 DirecaoDescanso()
    {
        if (direcao.x != 0f) return new Vector2(direcao.x * Mathf.Cos(50f * Mathf.Deg2Rad), Mathf.Sin(50f * Mathf.Deg2Rad));
        if (direcao.y < 0f) return new Vector2(0.45f, -0.6f).normalized;   // de frente: a vara aponta para baixo, na frente dela
        return new Vector2(0.25f, 1f).normalized;                          // de costas: para cima, atrás da cabeça
    }

    // Ponta da vara, girada para trás (+) ou para a frente (-) e puxada para a boia.
    private Vector3 PontaDaVara(float giro, float envergar, Vector3? alvo = null)
    {
        Vector2 dir = Girar(DirecaoDescanso(), giro * Lado * FatorGiro);
        Vector3 ponta = Mao() + (Vector3)(dir * ComprimentoVara);
        if (envergar > 0f && alvo.HasValue) ponta = Vector3.Lerp(ponta, alvo.Value, envergar * 0.25f) + Vector3.down * envergar * 0.3f;
        return ponta;
    }

    private static Vector2 Girar(Vector2 v, float graus)
    {
        float r = graus * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
        return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
    }

    // Vara como curva: reta da mão até o meio, curvando para a ponta (enverga).
    private void DesenharVara(float giro, float envergar, Vector3 alvo)
    {
        Vector3 mao = Mao();
        Vector3 reta = mao + (Vector3)(Girar(DirecaoDescanso(), giro * Lado * FatorGiro) * ComprimentoVara);
        Vector3 ponta = PontaDaVara(giro, envergar, alvo);
        int n = vara.positionCount;
        for (int i = 0; i < n; i++)
        {
            float u = i / (n - 1f);
            // Curva quadrática: começa na direção da vara reta e termina na ponta envergada.
            Vector3 meio = Vector3.Lerp(mao, reta, 0.6f);
            Vector3 a = Vector3.Lerp(mao, meio, u), b = Vector3.Lerp(meio, ponta, u);
            vara.SetPosition(i, Vector3.Lerp(a, b, u));
            contornoVara.SetPosition(i, Vector3.Lerp(a, b, u));
        }
    }

    // Linha da ponta até a boia, caindo no meio quando frouxa.
    private void DesenharLinha(Vector3 ponta, Vector3 fim, float frouxa)
    {
        Vector3 meio = (ponta + fim) * 0.5f + Vector3.down * frouxa;
        for (int i = 0; i < PontosLinha; i++)
        {
            float u = i / (PontosLinha - 1f);
            Vector3 a = Vector3.Lerp(ponta, meio, u), b = Vector3.Lerp(meio, fim, u);
            linha.SetPosition(i, Vector3.Lerp(a, b, u));
        }
    }

    private void CriarVisual()
    {
        // Virada para cima, a vara e a linha ficam atrás do corpo.
        int ordem = direcao.y > 0f ? 4 : 7;

        // Contorno escuro por baixo (a vara fina sumia contra a água).
        contornoVara = NovaLinha("Vara de Pesca (contorno)", 6, 0.2f, 0.1f, ordem - 1);
        contornoVara.startColor = contornoVara.endColor = new Color32(52, 34, 20, 255);
        vara = NovaLinha("Vara de Pesca", 6, 0.12f, 0.045f, ordem);
        var cores = new Gradient();
        cores.SetKeys(
            new[]
            {
                new GradientColorKey(new Color32(170, 40, 34, 255), 0f),     // cabo de laca
                new GradientColorKey(new Color32(170, 40, 34, 255), 0.22f),
                new GradientColorKey(new Color32(150, 118, 52, 255), 0.25f), // bambu
                new GradientColorKey(new Color32(196, 166, 84, 255), 1f),
            },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        vara.colorGradient = cores;

        linha = NovaLinha("Linha de Pesca", PontosLinha, 0.025f, 0.02f, ordem);
        linha.startColor = linha.endColor = new Color(0.95f, 0.93f, 0.86f, 0.85f);

        boia = new GameObject("Boia");
        var srBoia = boia.AddComponent<SpriteRenderer>();
        srBoia.sprite = SpriteBoia;
        srBoia.sortingOrder = ordem;

        exclamacao = new GameObject("Mordida");
        var srEx = exclamacao.AddComponent<SpriteRenderer>();
        srEx.sprite = SpriteExclamacao;
        srEx.sortingOrder = 100;
        exclamacao.SetActive(false);
    }

    private static LineRenderer NovaLinha(string nome, int pontos, float larguraInicio, float larguraFim, int ordem)
    {
        var go = new GameObject(nome);
        var l = go.AddComponent<LineRenderer>();
        l.positionCount = pontos;
        l.startWidth = larguraInicio;
        l.endWidth = larguraFim;
        if (materialLinha == null) materialLinha = new Material(Shader.Find("Sprites/Default"));
        l.sharedMaterial = materialLinha;
        l.sortingOrder = ordem;
        l.useWorldSpace = true;
        l.numCapVertices = 2;
        return l;
    }

    // Boia vermelha e branca (8x8).
    private static Sprite SpriteBoia
    {
        get
        {
            if (spriteBoia != null) return spriteBoia;
            string[] g =
            {
                "...OO...",
                "..OrrO..",
                ".OrRrrO.",
                ".OrrrrO.",
                ".OwWwwO.",
                ".OwwwwO.",
                "..OwwO..",
                "...OO...",
            };
            spriteBoia = Grade(g, 16f);
            return spriteBoia;
        }
    }

    // "!" de mordida (6x12, dourado com contorno escuro).
    private static Sprite SpriteExclamacao
    {
        get
        {
            if (spriteExclamacao != null) return spriteExclamacao;
            string[] g =
            {
                ".OOOO.",
                "OyYYyO",
                "OyYYyO",
                "OyYyyO",
                ".OyyO.",
                ".OyyO.",
                ".OyyO.",
                "..OO..",
                "......",
                ".OOOO.",
                ".OyyO.",
                ".OOOO.",
            };
            spriteExclamacao = Grade(g, 12f);
            return spriteExclamacao;
        }
    }

    private static Sprite Grade(string[] g, float ppu)
    {
        int a = g.Length, l = g[0].Length;
        var tex = new Texture2D(l, a, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < a; y++)
            for (int x = 0; x < l; x++)
            {
                char c = g[a - 1 - y][x];
                tex.SetPixel(x, y, c switch
                {
                    'O' => new Color32(36, 20, 18, 255),
                    'r' => new Color32(214, 52, 44, 255),
                    'R' => new Color32(255, 140, 120, 255),
                    'w' => new Color32(236, 232, 222, 255),
                    'W' => new Color32(255, 255, 255, 255),
                    'y' => new Color32(240, 196, 80, 255),
                    'Y' => new Color32(255, 240, 170, 255),
                    _ => new Color32(0, 0, 0, 0),
                });
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, l, a), new Vector2(0.5f, 0.5f), ppu);
    }
}
