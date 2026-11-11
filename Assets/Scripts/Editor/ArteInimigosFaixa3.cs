#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Terceira faixa da masmorra (andares 21-30, Veios de Jade), com os desenhos
// aprovados pelo Pedro em Docs/Bestiario (sprites/ e gerador/mobs.js):
//  - Golem de Jade: andar (4), erguer o braço (2, com e sem rocha), socar (2),
//    lançar (1), a rocha que voa e a rachadura de jade que corre pelo chão;
//  - Lesma de Cristal: rastejar (2), encolher (2), a lasca de cristal e a poça
//    do rastro grudento;
//  - Tigre Branco (chefe do andar 30): andar (4), agachar (1), salto (1),
//    garrada (2), rugido (2) e a lâmina de vento da fúria;
//  - materiais: Coração de Jade, Muco de Cristal e Garra do Tigre Branco.
// Os desenhos seguem o mobs.js ponto a ponto, numa tela com y para baixo
// (Desenho), e no fim viram uma Tela comum para salvar.
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static void CriarFaixa3(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, Dictionary<string, ItemData> materiais)
    {
        // Golem de Jade (sozinho, andares 21-29).
        var dg = GolemTela(PoseGolem.Andar, 0);
        float pgX = (24f + GolemOX) / dg.W, pgY = (dg.H - (43f + GolemOY)) / dg.H;
        var golem = Montar("Golem", camada, material, ordem, 0.6f, 0.5f, 12f, 240, out SpriteRenderer srG, Vector3.zero);
        CaixaDeAcerto(srG, new Vector2(2.2f, 2.4f), new Vector2(0.05f, 1.3f));
        var cg = golem.AddComponent<InimigoGolem>();
        cg.visual = srG;
        cg.andando = Quadros("Golem", "andar", 4, f => GolemTela(PoseGolem.Andar, f).ParaTela(), pgX, pgY);
        cg.erguendo = Quadros("Golem", "erguer", 2, f => GolemTela(PoseGolem.Erguer, f).ParaTela(), pgX, pgY);
        cg.socando = Quadros("Golem", "socar", 2, f => GolemTela(PoseGolem.Socar, f).ParaTela(), pgX, pgY);
        cg.erguendoRocha = Quadros("Golem", "erguer_rocha", 2, f => GolemTela(PoseGolem.ErguerRocha, f).ParaTela(), pgX, pgY);
        cg.lancando = Quadros("Golem", "lancar", 1, f => GolemTela(PoseGolem.Lancar, f).ParaTela(), pgX, pgY);
        cg.rocha = Salvar("Golem", "rocha", RochaGolem().ParaTela(), 0.5f, 0.5f);
        cg.rachadura = Salvar("Golem", "rachadura", RachaduraJade().ParaTela(), 0.5f, 2.5f / 12f);
        cg.dano = 16; cg.raioDeteccao = 7f; cg.resistenciaRecuo = 0.8f;
        cg.nucleo = nucleo; cg.chanceNucleo = 0.3f; cg.cristal = cristal; cg.chanceCristal = 0.008f;
        cg.extra = materiais["Golem"]; cg.chanceExtra = 0.55f;
        srG.sprite = cg.andando[0];
        SalvarPrefab(golem);

        // Lesma de Cristal (bando, andares 21-29).
        var dl = LesmaTela(11f, 3.5f, 0f, 0, 0);
        float plX = (13f + LesmaOX) / dl.W, plY = (dl.H - (18f + LesmaOY)) / dl.H;
        var lesma = Montar("Lesma", camada, material, ordem, 0.35f, 0.25f, 1.5f, 90, out SpriteRenderer srL, Vector3.zero);
        CaixaDeAcerto(srL, new Vector2(1.6f, 1.1f), new Vector2(0.05f, 0.5f));
        var cl = lesma.AddComponent<InimigoLesma>();
        cl.visual = srL;
        cl.rastejando = new[]
        {
            Salvar("Lesma", "andar_0", LesmaTela(11f, 3.5f, 0f, 0, 0).ParaTela(), plX, plY),
            Salvar("Lesma", "andar_1", LesmaTela(12.2f, 3.1f, 1f, 0, 1).ParaTela(), plX, plY),
        };
        cl.encolhendo = new[]
        {
            Salvar("Lesma", "encolher_0", LesmaTela(9.2f, 4.2f, -1f, 1, 0).ParaTela(), plX, plY),
            Salvar("Lesma", "encolher_1", LesmaTela(8.2f, 4.8f, -1.5f, 2, 1).ParaTela(), plX, plY),
        };
        cl.lasca = Salvar("Lesma", "lasca", LascaCristal().ParaTela(), 0.5f, 0.5f);
        cl.poca = Salvar("Lesma", "poca", PocaGrudenta().ParaTela(), 0.5f, 0.5f);
        cl.dano = 9; cl.raioDeteccao = 6.5f;
        cl.nucleo = nucleo; cl.chanceNucleo = 0.12f; cl.cristal = cristal; cl.chanceCristal = 0.004f;
        cl.extra = materiais["Lesma"]; cl.chanceExtra = 0.5f;
        srL.sprite = cl.rastejando[0];
        SalvarPrefab(lesma);

        // Tigre Branco (chefe do andar 30).
        var dt = TigreTela(PoseTigre.Andar, 0);
        float ptX = (34f + TigreOX) / dt.W, ptY = (dt.H - (43f + TigreOY)) / dt.H;
        var tigre = Montar("Tigre", camada, material, ordem, 1f, 0.8f, 20f, 1100, out SpriteRenderer srT, Vector3.zero);
        CaixaDeAcerto(srT, new Vector2(3.6f, 2.2f), new Vector2(0.4f, 1.3f));
        var ct = tigre.AddComponent<InimigoTigre>();
        ct.visual = srT;
        ct.andando = Quadros("Tigre", "andar", 4, f => TigreTela(PoseTigre.Andar, f).ParaTela(), ptX, ptY);
        ct.agachado = Quadros("Tigre", "agachar", 1, f => TigreTela(PoseTigre.Agachar, f).ParaTela(), ptX, ptY);
        ct.saltando = Quadros("Tigre", "salto", 1, f => TigreTela(PoseTigre.Salto, f).ParaTela(), ptX, ptY);
        ct.garra = Quadros("Tigre", "garra", 2, f => TigreTela(PoseTigre.Garra, f).ParaTela(), ptX, ptY);
        ct.rugindo = Quadros("Tigre", "rugir", 2, f => TigreTela(PoseTigre.Rugir, f).ParaTela(), ptX, ptY);
        ct.laminaVento = Salvar("Tigre", "lamina_vento", LaminaVento().ParaTela(), 0.5f, 0.5f);
        ct.dano = 20; ct.raioDeteccao = 11f; ct.resistenciaRecuo = 0.92f;
        ct.nucleo = nucleoMaior; ct.chanceNucleo = 1f; ct.cristal = cristalMaior; ct.chanceCristal = 0.07f;
        ct.extra = materiais["Tigre"]; ct.chanceExtra = 1f;
        srT.sprite = ct.andando[0];
        SalvarPrefab(tigre);
    }

    // ------------------------------------------------------------------
    // Tela com y para baixo e os mesmos pincéis do mobs.js
    // ------------------------------------------------------------------

    private class Desenho
    {
        public readonly int W, H;
        public Color32[] P;
        private readonly int[] carimbo;   // em que pincelada cada pixel foi pintado (para a Peca)
        private int pincelada;
        // Deslocamento somado a tudo que é pintado: serve para mexer uma parte
        // inteira (cabeça, braço, perna) sem reescrever as coordenadas.
        public int OX, OY;

        public Desenho(int w, int h, int ox, int oy)
        {
            W = w; H = h; OX = ox; OY = oy;
            P = new Color32[w * h];
            carimbo = new int[w * h];
        }

        public void Set(float x, float y, Color32 c)
        {
            int ix = Mathf.FloorToInt(x) + OX, iy = Mathf.FloorToInt(y) + OY;
            if (c.a == 0 || ix < 0 || iy < 0 || ix >= W || iy >= H) return;
            P[iy * W + ix] = c;
            carimbo[iy * W + ix] = pincelada;
        }

        public Color32 Get(float x, float y)
        {
            int ix = Mathf.FloorToInt(x) + OX, iy = Mathf.FloorToInt(y) + OY;
            return ix < 0 || iy < 0 || ix >= W || iy >= H ? new Color32(0, 0, 0, 0) : P[iy * W + ix];
        }

        private Color32 Bruto(int x, int y) => x < 0 || y < 0 || x >= W || y >= H ? new Color32(0, 0, 0, 0) : P[y * W + x];

        // Elipse com 4 tons (luz de cima/esquerda).
        public void Ell(float cx, float cy, float rx, float ry, Color32 c, bool liso = false)
        {
            Color32[] t = Tons(c);
            for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
                for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny > 1f) continue;
                    Set(x, y, liso ? t[1] : Tom(t, -0.55f * nx - 0.8f * ny));
                }
        }

        public void Poly(float[] pts, Color32 c)
        {
            Color32[] t = Tons(c);
            float x0 = 1e9f, x1 = -1e9f, y0 = 1e9f, y1 = -1e9f;
            for (int i = 0; i < pts.Length; i += 2)
            {
                x0 = Mathf.Min(x0, pts[i]); x1 = Mathf.Max(x1, pts[i]);
                y0 = Mathf.Min(y0, pts[i + 1]); y1 = Mathf.Max(y1, pts[i + 1]);
            }
            float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f, hw = Mathf.Max(1f, (x1 - x0) / 2f), hh = Mathf.Max(1f, (y1 - y0) / 2f);
            int n = pts.Length / 2;
            for (int y = Mathf.FloorToInt(y0); y <= y1; y++)
                for (int x = Mathf.FloorToInt(x0); x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    bool dentro = false;
                    for (int i = 0, j = n - 1; i < n; j = i++)
                    {
                        float xi = pts[i * 2], yi = pts[i * 2 + 1], xj = pts[j * 2], yj = pts[j * 2 + 1];
                        if ((yi > py) != (yj > py) && px < (xj - xi) * (py - yi) / (yj - yi) + xi) dentro = !dentro;
                    }
                    if (dentro) Set(x, y, Tom(t, -0.5f * (px - cx) / hw - 0.8f * (py - cy) / hh));
                }
        }

        public void Lin(float x0, float y0, float x1, float y1, Color32 c, int g = 1)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f));
            for (int i = 0; i <= n; i++)
            {
                float x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n;
                for (int a = 0; a < g; a++)
                    for (int b = 0; b < g; b++)
                        Set(x + a - (g >> 1), y + b - (g >> 1), c);
            }
        }

        // Linha só por cima do que já foi pintado (listras, rachaduras, veios).
        public void LinM(float x0, float y0, float x1, float y1, Color32 c, int g = 1)
        {
            int n = Mathf.Max(1, Mathf.CeilToInt(Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0)) * 2f));
            for (int i = 0; i <= n; i++)
            {
                float x = x0 + (x1 - x0) * i / n, y = y0 + (y1 - y0) * i / n;
                for (int a = 0; a < g; a++)
                {
                    Color32 v = Get(Mathf.Floor(x + a), Mathf.Floor(y));
                    if (v.a == 255) Set(x + a, y, c);
                }
            }
        }

        // Tubo: círculos ao longo de uma linha quebrada (pescoço, cauda).
        public void Tubo(float[] pts, float r0, float r1, Color32 c)
        {
            int n = pts.Length / 2;
            var seg = new float[n];
            float total = 0f;
            for (int i = 1; i < n; i++)
            {
                seg[i] = Mathf.Sqrt(Sq(pts[i * 2] - pts[i * 2 - 2]) + Sq(pts[i * 2 + 1] - pts[i * 2 - 1]));
                total += seg[i];
            }
            float acc = 0f;
            for (int i = 1; i < n; i++)
            {
                float ax = pts[i * 2 - 2], ay = pts[i * 2 - 1], bx = pts[i * 2], by = pts[i * 2 + 1];
                int passos = Mathf.Max(1, Mathf.CeilToInt(seg[i] * 1.5f));
                for (int k = 0; k < passos; k++)
                {
                    float f = (float)k / passos, t = (acc + seg[i] * f) / total;
                    float r = r0 + (r1 - r0) * t;
                    Ell(ax + (bx - ax) * f, ay + (by - ay) * f, r, r, c);
                }
                acc += seg[i];
            }
        }

        // Peça da frente: desenha e escurece a borda onde ela encosta no que
        // já estava pintado (separa braço, cabeça e perna do corpo).
        public void Peca(System.Action desenhar, float k = 0.5f)
        {
            var antes = (Color32[])P.Clone();
            pincelada++;
            int esta = pincelada;
            desenhar();
            pincelada++;
            var borda = new List<int>();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int i = y * W + x;
                    if (carimbo[i] != esta || P[i].a == 0) continue;
                    if (Encosta(x + 1, y, antes, esta) || Encosta(x - 1, y, antes, esta) ||
                        Encosta(x, y + 1, antes, esta) || Encosta(x, y - 1, antes, esta)) borda.Add(i);
                }
            foreach (int i in borda) P[i] = Dk(P[i], k);
        }

        private bool Encosta(int x, int y, Color32[] antes, int esta)
        {
            if (x < 0 || y < 0 || x >= W || y >= H) return false;
            int j = y * W + x;
            return antes[j].a > 0 && carimbo[j] != esta;
        }

        // Contorno na cor escura do próprio bicho (vizinho mais escuro × 0,4).
        public void Contorno()
        {
            var novo = (Color32[])P.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (P[y * W + x].a > 0) continue;
                    bool achou = false;
                    Color32 viz = default;
                    foreach (Vector2Int d in Vizinhos)
                    {
                        Color32 v = Bruto(x + d.x, y + d.y);
                        if (v.a != 255) continue;
                        if (!achou || v.r + v.g + v.b < viz.r + viz.g + viz.b) { viz = v; achou = true; }
                    }
                    if (achou) novo[y * W + x] = Dk(viz, 0.4f);
                }
            P = novo;
        }

        public void Sombra(float cx, float cy, float rx, float ry)
        {
            for (int y = Mathf.FloorToInt(cy - ry); y <= cy + ry; y++)
                for (int x = Mathf.FloorToInt(cx - rx); x <= cx + rx; x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny <= 1f && Get(x, y).a == 0) Set(x, y, C(0, 0, 0, 80));
                }
        }

        // Halo translúcido em volta de algo que brilha (depois do contorno).
        public void Brilho(float cx, float cy, float r, Color32 c, int a = 70)
        {
            for (int y = Mathf.FloorToInt(cy - r); y <= cy + r; y++)
                for (int x = Mathf.FloorToInt(cx - r); x <= cx + r; x++)
                {
                    float k = Mathf.Sqrt(Sq(x + 0.5f - cx) + Sq(y + 0.5f - cy)) / r;
                    if (k > 1f || Get(x, y).a != 0) continue;
                    Set(x, y, C(c.r, c.g, c.b, Mathf.RoundToInt(a * (1f - k))));
                }
        }

        // Apaga uma elipse (recorte da lâmina de vento).
        public void Apagar(float cx, float cy, float rx, float ry)
        {
            for (int y = Mathf.FloorToInt(cy - ry - 1); y <= Mathf.CeilToInt(cy + ry + 1); y++)
                for (int x = Mathf.FloorToInt(cx - rx - 1); x <= Mathf.CeilToInt(cx + rx + 1); x++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny > 1f) continue;
                    int ix = x + OX, iy = y + OY;
                    if (ix >= 0 && iy >= 0 && ix < W && iy < H) P[iy * W + ix] = new Color32(0, 0, 0, 0);
                }
        }

        // Vira a Tela do ArteInimigos (y para cima).
        public Tela ParaTela()
        {
            var t = new Tela(W, H);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    t.Px[(H - 1 - y) * W + x] = P[y * W + x];
            return t;
        }

        private static readonly Vector2Int[] Vizinhos = { new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1) };
    }

    private static float Sq(float v) => v * v;

    private static Color32 Dk(Color32 c, float k) =>
        new Color32((byte)Mathf.RoundToInt(c.r * k), (byte)Mathf.RoundToInt(c.g * k), (byte)Mathf.RoundToInt(c.b * k), c.a);

    private static Color32 Lt(Color32 c, float k) =>
        new Color32((byte)Mathf.Min(255, Mathf.RoundToInt(c.r + (255 - c.r) * (k - 1f))),
                    (byte)Mathf.Min(255, Mathf.RoundToInt(c.g + (255 - c.g) * (k - 1f))),
                    (byte)Mathf.Min(255, Mathf.RoundToInt(c.b + (255 - c.b) * (k - 1f))), c.a);

    private static Color32[] Tons(Color32 c) => new[] { Lt(c, 1.3f), c, Dk(c, 0.76f), Dk(c, 0.56f) };

    private static Color32 Tom(Color32[] t, float luz) => luz > 0.6f ? t[0] : luz > -0.2f ? t[1] : luz > -0.65f ? t[2] : t[3];

    // Pontos de um polígono com as pontas de baixo (pés) deslocadas: a parte
    // de cima fica presa ao corpo e o pé anda (perna que balança).
    private static float[] PernaQueAnda(float[] pts, float topo, float base_, float dxTopo, float dyTopo, float dxPe, float dyPe)
    {
        var r = new float[pts.Length];
        for (int i = 0; i < pts.Length; i += 2)
        {
            float f = Mathf.Clamp01((pts[i + 1] - topo) / (base_ - topo));
            r[i] = pts[i] + Mathf.Lerp(dxTopo, dxPe, f);
            r[i + 1] = pts[i + 1] + Mathf.Lerp(dyTopo, dyPe, f);
        }
        return r;
    }

    // ------------------------------------------------------------------
    // Golem de Jade (46x46 no desenho aprovado; tela maior para o braço
    // erguido e o soco no chão). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseGolem { Andar, Erguer, ErguerRocha, Socar, Lancar }

    private const int GolemOX = 3, GolemOY = 9;

    private static Desenho GolemTela(PoseGolem pose, int f)
    {
        var d = new Desenho(60, 56, GolemOX, GolemOY);
        Color32 P = C(122, 128, 112), PE = Dk(P, 0.76f), J = C(60, 178, 122), JB = C(190, 255, 225);

        // Passo: corpo sobe e desce, pernas e braços balançam.
        int bob = 0, inclina = 0;
        float peTras = 0f, peTrasY = 0f, peFrente = 0f, peFrenteY = 0f, bracoTras = 0f;
        switch (pose)
        {
            case PoseGolem.Andar:
                bob = f % 2 == 1 ? -1 : 0;
                if (f == 1) { peFrente = 2f; peFrenteY = -2f; peTras = -1f; bracoTras = 1f; }
                if (f == 3) { peTras = 2f; peTrasY = -2f; peFrente = -1f; bracoTras = -1f; }
                break;
            case PoseGolem.Erguer:
            case PoseGolem.ErguerRocha:
                inclina = -1; bob = f == 1 ? -1 : 0; peFrente = 1f;
                break;
            case PoseGolem.Socar:
                inclina = 2; bob = 2; peFrente = 2f; peTras = -2f; bracoTras = -2f;
                break;
            case PoseGolem.Lancar:
                inclina = 2; bob = 0; peFrente = 2f; peTras = -1f; bracoTras = -2f;
                break;
        }

        // Braço de trás (mexe com o corpo).
        d.OX += inclina + (int)bracoTras; d.OY += bob;
        d.Ell(10, 22, 5, 6, PE); d.Ell(8, 31, 5, 6, PE); d.Ell(8, 38, 5.5f, 4, PE);
        d.OX -= inclina + (int)bracoTras; d.OY -= bob;

        // Perna de trás.
        d.Poly(PernaQueAnda(new float[] { 14, 33, 21, 33, 21, 42, 13, 42 }, 33, 42, 0, bob, peTras, peTrasY), PE);

        d.OX += inclina; d.OY += bob;
        // Cristais de jade nas costas.
        foreach (float[] t in new[]
        {
            new float[] { 9, 17, 10, 6, 14, 16 }, new float[] { 13, 15, 16, 4, 19, 15 },
            new float[] { 6, 20, 3, 12, 10, 18 }, new float[] { 18, 15, 21, 8, 23, 16 },
        })
        {
            d.Poly(t, J);
            d.Lin(t[0] + 1, t[1] - 1, t[2], t[3] + 1, JB);
        }
        // Tronco.
        d.Ell(22, 26, 12, 10, P); d.Ell(22, 34, 9, 3.5f, PE);
        d.OX -= inclina; d.OY -= bob;

        // Perna da frente.
        float[] perna = PernaQueAnda(new float[] { 24, 33, 31, 33, 32, 42, 23, 42 }, 33, 42, 0, bob, peFrente, peFrenteY);
        d.Peca(() => { d.Poly(perna, P); d.Ell(28 + peFrente, 42 + peFrenteY, 5, 2, Dk(P, 0.9f)); });

        d.OX += inclina; d.OY += bob;
        // Núcleo de jade no peito, com veios.
        Color32 nucleo = pose == PoseGolem.Erguer || pose == PoseGolem.ErguerRocha ? Lt(J, 1.15f) : J;
        d.Peca(() => { d.Ell(24, 25, 4.5f, 4.5f, nucleo); d.Ell(24, 25, 2, 2, JB); }, 0.6f);
        foreach (Vector2 a in new[] { V(17, 20), V(17, 31), V(31, 21), V(30, 31) }) d.LinM(24, 25, a.x, a.y, Dk(J, 0.85f));
        // Cabeça de bloco com a fenda dos olhos.
        d.Peca(() =>
        {
            d.Poly(new float[] { 25, 6, 36, 6, 37, 15, 25, 16 }, Lt(P, 1.08f));
            d.Lin(26, 9, 36, 9, Dk(P, 0.55f));
            d.Poly(new float[] { 28, 13, 36, 13, 35, 16, 28, 16 }, P);
        });
        d.Set(31, 11, JB); d.Set(34, 11, JB);
        foreach (Vector2 m in new[] { V(14, 18), V(15, 19), V(29, 33), V(17, 31) }) d.Set(m.x, m.y, C(96, 140, 80));   // musgo

        // Braço da frente: depende do golpe.
        switch (pose)
        {
            case PoseGolem.Andar:
                d.OX -= (int)bracoTras;
                d.Peca(() => { d.Ell(36, 21, 5.5f, 5.5f, P); d.Ell(38, 30, 5, 6.5f, P); d.Ell(39, 39, 6.5f, 4.8f, Lt(P, 1.05f)); });
                foreach (float x in new[] { 36f, 39f, 42f }) d.Set(x, 37, J);
                d.LinM(36, 26, 39, 30, Dk(P, 0.6f));
                d.OX += (int)bracoTras;
                break;
            case PoseGolem.Erguer:
            case PoseGolem.ErguerRocha:
                // Punho erguido acima da cabeça (aviso do soco ou da pedrada).
                d.Peca(() => { d.Ell(36, 19, 5.5f, 5.5f, P); d.Ell(39, 11, 5, 6.5f, P); d.Ell(40, 2, 6.5f, 4.8f, Lt(P, 1.05f)); });
                foreach (float x in new[] { 37f, 40f, 43f }) d.Set(x, 5, J);
                d.LinM(37, 15, 39, 10, Dk(P, 0.6f));
                if (pose == PoseGolem.ErguerRocha)
                {
                    d.Peca(() =>
                    {
                        d.Ell(40, -5, 6, 4.5f, C(112, 118, 104));
                        d.LinM(36, -6, 40, -4, J); d.LinM(40, -4, 44, -7, J); d.Set(39, -7, JB);
                    }, 0.6f);
                }
                break;
            case PoseGolem.Socar:
                // Punho cravado no chão à frente.
                d.Peca(() => { d.Ell(37, 22, 5.5f, 5.5f, P); d.Ell(42, 31, 5, 6, P); d.Ell(46, 39, 7, 5, Lt(P, 1.05f)); });
                foreach (float x in new[] { 43f, 46f, 49f }) d.Set(x, 36, J);
                d.LinM(38, 26, 42, 31, Dk(P, 0.6f));
                break;
            case PoseGolem.Lancar:
                // Braço esticado para a frente, a mão aberta depois de soltar a rocha.
                d.Peca(() => { d.Ell(37, 20, 5.5f, 5.5f, P); d.Ell(43, 17, 6, 4.5f, P); d.Ell(49, 14, 5, 4.5f, Lt(P, 1.05f)); });
                foreach (float y in new[] { 12f, 15f }) d.Set(53, y, J);
                break;
        }
        d.LinM(13, 27, 17, 31, Dk(P, 0.6f));
        d.OX -= inclina; d.OY -= bob;

        d.Contorno();
        d.Sombra(24, 43, 15, 2.5f);
        d.OX += inclina; d.OY += bob;
        d.Brilho(24, 25, pose == PoseGolem.Erguer || pose == PoseGolem.ErguerRocha ? 10 : 8, C(150, 255, 200), 55 + 10 * (f % 2));
        d.Brilho(32, 11, 4, C(150, 255, 200), 60);
        d.OX -= inclina; d.OY -= bob;
        if (pose == PoseGolem.Socar)
        {
            // Pedrinhas e faíscas de jade saltando do soco.
            Color32 lasca = f == 0 ? C(150, 160, 140) : C(120, 128, 112);
            float sobe = f == 0 ? 0 : -3;
            foreach (Vector2 p in new[] { V(52, 40), V(54, 36), V(40, 41), V(50, 33) }) d.Set(p.x, p.y + sobe, lasca);
            foreach (Vector2 p in new[] { V(53, 38), V(45, 34) }) d.Set(p.x, p.y + sobe, JB);
            d.Brilho(46, 41, 6, C(150, 255, 200), 50);
        }
        return d;
    }

    private static Desenho RochaGolem()
    {
        var d = new Desenho(16, 14, 1, 1);
        d.Ell(7, 6, 6, 5, C(112, 118, 104));
        d.LinM(3, 5, 7, 7, C(60, 178, 122)); d.LinM(7, 7, 11, 4, C(60, 178, 122)); d.Set(5, 3, C(190, 255, 225));
        d.Contorno();
        return d;
    }

    // Rachadura no chão com lascas de jade brotando (corre pela faixa do soco).
    private static Desenho RachaduraJade()
    {
        var d = new Desenho(18, 12, 1, 0);
        Color32 J = C(60, 178, 122), JB = C(190, 255, 225);
        d.Ell(8, 9, 7, 1.6f, C(52, 48, 44), true);
        d.Poly(new float[] { 3, 9, 5, 2, 7, 9 }, J); d.Lin(4, 8, 5, 3, JB);
        d.Poly(new float[] { 7, 9, 10, 0, 12, 9 }, J); d.Lin(8, 8, 10, 1, JB);
        d.Poly(new float[] { 11, 9, 13, 4, 15, 9 }, Dk(J, 0.9f));
        d.Contorno();
        d.Brilho(9, 5, 6, C(150, 255, 200), 60);
        return d;
    }

    // ------------------------------------------------------------------
    // Lesma de Cristal (28x20 no desenho aprovado). rx/ry = tamanho do
    // corpo (estica para andar, encolhe antes das lascas); luz = 0..2.
    // ------------------------------------------------------------------

    private const int LesmaOX = 1, LesmaOY = 4;

    private static Desenho LesmaTela(float rx, float ry, float dxCabeca, int luz, int f)
    {
        var d = new Desenho(31, 24, LesmaOX, LesmaOY);
        Color32 corpo = C(150, 190, 170), cabeca = C(160, 200, 180), olho = C(190, 255, 225);
        Color32 cristal = luz == 0 ? C(110, 225, 210) : luz == 1 ? C(150, 240, 230) : C(196, 252, 246);
        float cy = 18.5f - ry, hx = 13f + rx - 2f + dxCabeca, hy = cy - 2f;
        float k = rx / 11f;

        d.Ell(13, cy, rx, ry, corpo);
        d.Ell(hx, hy, 4, 3.5f, cabeca);
        d.Lin(hx + 1, hy - 3, hx + 3, hy - 7 + (luz > 0 ? 1 : 0), corpo);
        d.Lin(hx - 1, hy - 3, hx - 1, hy - 7 + (luz > 0 ? 1 : 0), C(130, 170, 150));
        d.Set(hx + 3, hy - 8 + (luz > 0 ? 1 : 0), olho); d.Set(hx - 1, hy - 8 + (luz > 0 ? 1 : 0), olho);
        float baseY = cy - 2f;
        float[][] cristais =
        {
            new[] { -7f, 0f, -5f, -9f, -2f, 0f },
            new[] { -3f, 0f, 0f, -13f, 3f, 0f },
            new[] { 2f, 0f, 4f, -8f, 6f, 0f },
        };
        foreach (float[] c in cristais)
        {
            var pts = new[] { 13 + c[0] * k, baseY + c[1], 13 + c[2] * k, baseY + c[3], 13 + c[4] * k, baseY + c[5] };
            d.Poly(pts, cristal);
            d.Lin(pts[0] + 1, pts[1] - 1, pts[2], pts[3] + 1, C(225, 255, 250));
        }
        d.Set(hx + 2, hy - 1, C(20, 40, 30));
        // Brilho úmido do corpo, que corre enquanto ela rasteja.
        d.LinM(13 - rx * 0.6f + f * 2, cy - ry * 0.4f, 13 - rx * 0.6f + f * 2 + 3, cy - ry * 0.4f, Lt(corpo, 1.25f));

        d.Contorno();
        d.Sombra(13, 18, rx, 2);
        if (luz > 0)
        {
            d.Brilho(13, baseY - 6, 6 + 2 * luz, C(160, 255, 240), 40 + 25 * luz);
        }
        return d;
    }

    private static Desenho LascaCristal()
    {
        var d = new Desenho(14, 8, 2, 1);
        d.Poly(new float[] { 0, 3, 6, 0.5f, 10, 3, 6, 5.5f }, C(130, 235, 222));
        d.Lin(1, 3, 9, 3, C(225, 255, 250));
        d.Contorno();
        return d;
    }

    // Poça do rastro grudento (translúcida, sem contorno).
    private static Desenho PocaGrudenta()
    {
        var d = new Desenho(22, 10, 0, 0);
        d.Ell(11, 5, 10, 4, C(150, 220, 200, 120), true);
        d.Ell(11, 5, 7, 2.6f, C(170, 235, 215, 150), true);
        d.Set(7, 4, C(230, 255, 250, 200)); d.Set(8, 4, C(230, 255, 250, 200)); d.Set(14, 6, C(230, 255, 250, 170));
        return d;
    }

    // ------------------------------------------------------------------
    // Tigre Branco (68x46 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseTigre { Andar, Agachar, Salto, Garra, Rugir }

    private const int TigreOX = 3, TigreOY = 6;

    private static void ListraTigre(Desenho d, float x, float y, float len, Color32 c)
    {
        d.LinM(x, y, x + 2, y + len * 0.5f, c, 2);
        d.LinM(x + 2, y + len * 0.5f, x + 1, y + len, c);
    }

    private static Desenho TigreTela(PoseTigre pose, int f)
    {
        var d = new Desenho(76, 54, TigreOX, TigreOY);
        Color32 B = C(236, 236, 242), BS = Dk(B, 0.78f), L = C(38, 40, 58), AZ = C(120, 205, 255), BARRIGA = C(250, 250, 252);

        // Corpo (cdx, cdy), cabeça (hdx, hdy) e as patas: par A = frente de
        // perto + trás de longe, par B = trás de perto + frente de longe.
        int cdx = 0, cdy = 0, hdx = 0, hdy = 0, boca = 0;
        float aX = 0, aY = 0, bX = 0, bY = 0;                     // patas que andam
        float frenteX = 0, frenteY = 0, trasX = 0, trasY = 0;     // patas da frente / de trás (salto)
        float garraX = 0, garraY = 0;                             // pata da frente de perto (garrada)
        switch (pose)
        {
            case PoseTigre.Andar:
                cdy = f % 2 == 1 ? -1 : 0; hdy = cdy;
                if (f == 0) { aX = 3; bX = -3; }
                if (f == 1) { aY = -2; }
                if (f == 2) { aX = -3; bX = 3; }
                if (f == 3) { bY = -2; }
                break;
            case PoseTigre.Agachar:
                cdx = -1; cdy = 3; hdx = 0; hdy = 4;
                break;
            case PoseTigre.Salto:
                cdy = -3; hdx = 2; hdy = -3;
                frenteX = 6; frenteY = -5; trasX = -6; trasY = -3;
                break;
            case PoseTigre.Garra:
                hdy = 1; hdx = 1;
                if (f == 0) { garraX = 7; garraY = -10; }
                else { garraX = 10; garraY = -1; }
                break;
            case PoseTigre.Rugir:
                cdx = -1; hdx = 1; hdy = f == 0 ? -2 : -3; boca = f + 1;
                frenteX = 2;
                break;
        }

        // Patas do lado de longe (mais escuras).
        d.Poly(PernaQueAnda(new float[] { 44, 29, 49, 29, 49, 40, 51, 42, 45, 42 }, 29, 42, cdx, cdy, bX + frenteX, bY + frenteY), BS);
        d.Poly(PernaQueAnda(new float[] { 15, 30, 20, 30, 18, 36, 20, 42, 15, 42, 13, 36 }, 30, 42, cdx, cdy, aX + trasX, aY + trasY), BS);

        d.OX += cdx; d.OY += cdy;
        // Cauda com listras e ponta preta.
        float balanco = pose == PoseTigre.Andar ? (f % 2 == 0 ? 0 : 1) : pose == PoseTigre.Salto ? 3 : 0;
        d.Tubo(new float[] { 10, 23, 5, 21, 2 - balanco * 0.5f, 15, 4 - balanco, 9 + balanco, 8 - balanco, 7 + balanco }, 2.4f, 1.8f, B);
        foreach (Vector2 p in new[] { V(4, 19), V(2, 14), V(5, 10) }) d.LinM(p.x - 2, p.y, p.x + 2, p.y - 1, L);
        d.Ell(8 - balanco, 7 + balanco, 1.8f, 1.8f, L);
        // Corpo.
        d.Ell(17, 25, 9, 9, B); d.Ell(31, 26, 15, 7.5f, B); d.Ell(43, 23, 8.5f, 9.5f, B);
        d.Ell(30, 31, 12, 2.4f, BARRIGA);
        foreach (Vector2 l in new[] { V(11, 6), V(16, 8), V(21, 6), V(26, 8), V(31, 7), V(36, 8), V(41, 6) })
            ListraTigre(d, l.x, l.x < 14 || l.x > 40 ? 17 : 19, l.y, L);
        foreach (float x in new[] { 20f, 30f }) d.LinM(x, 31, x + 1, 28, L);
        d.OX -= cdx; d.OY -= cdy;

        // Pata de trás de perto.
        float[] tras = PernaQueAnda(new float[] { 12, 31, 19, 31, 17, 37, 20, 42, 13, 42, 11, 36 }, 31, 42, cdx, cdy, bX + trasX, bY + trasY);
        float tpX = 16 + bX + trasX, tpY = 42 + bY + trasY;
        d.Peca(() => { d.Poly(tras, B); d.Ell(tpX, tpY, 4, 1.5f, B); });
        d.LinM(12 + cdx, 34 + cdy, 16 + cdx, 34 + cdy, L);

        // Pata da frente de perto (a da garrada).
        float fX = aX + frenteX + garraX, fY = aY + frenteY + garraY;
        float[] frente = PernaQueAnda(new float[] { 40, 28, 47, 28, 46, 38, 49, 42, 41, 42, 41, 36 }, 28, 42, cdx, cdy, fX, fY);
        float fpX = 46 + fX, fpY = 42 + fY;
        d.Peca(() => { d.Poly(frente, B); d.Ell(fpX, fpY, 4.5f, 1.5f, B); });
        d.LinM(41 + cdx + fX * 0.4f, 33 + cdy + fY * 0.4f, 45 + cdx + fX * 0.4f, 33 + cdy + fY * 0.4f, L);
        if (pose == PoseTigre.Garra)
        {
            // Garras de fora.
            for (int i = 0; i < 3; i++) d.Lin(fpX + 3, fpY - 1 + i, fpX + 5, fpY + i, C(240, 236, 220));
        }

        // Cabeça.
        d.OX += hdx; d.OY += hdy;
        d.Peca(() =>
        {
            d.Ell(54, 20, 8, 7, B); d.Ell(50, 25, 4.5f, 3, BARRIGA); d.Ell(61, 23, 4.5f, 3.4f, C(248, 246, 244));
            d.Ell(49, 13.5f, 2.6f, 2.6f, B); d.Ell(55, 12.5f, 2.6f, 2.6f, B);
        }, 0.62f);
        d.Set(49, 13, C(225, 160, 170)); d.Set(55, 12, C(225, 160, 170));
        foreach (float y in new[] { 15f, 17f }) d.LinM(52, y, 56, y, L);
        d.LinM(54, 14, 54, 18, L);
        ListraTigre(d, 48, 17, 5, L); d.LinM(58, 17, 60, 19, L);
        d.Lin(56, 18, 59, 18, L); d.Set(57, 19, AZ); d.Set(58, 19, C(220, 245, 255));
        d.Set(65, 22, C(215, 125, 135));
        if (boca == 0)
        {
            d.LinM(61, 25, 65, 25, L);
        }
        else
        {
            // Boca aberta do rugido: garganta escura, presas e a língua.
            float ab = boca == 1 ? 2.2f : 3.2f;
            d.Peca(() => { d.Ell(62, 25.5f, 3.6f, ab, C(110, 24, 36), true); d.Ell(62, 25.5f + ab * 0.5f, 2.2f, ab * 0.45f, C(210, 110, 120), true); }, 0.7f);
            d.Set(60, 24, C(250, 248, 236)); d.Set(64, 24, C(250, 248, 236));
            d.Set(60, 27 + (boca - 1), C(250, 248, 236)); d.Set(64, 27 + (boca - 1), C(250, 248, 236));
        }
        d.OX -= hdx; d.OY -= hdy;

        d.Contorno();
        d.Sombra(34, 43, pose == PoseTigre.Salto ? 16 : 21, 2.5f);
        d.OX += hdx; d.OY += hdy;
        d.Brilho(57, 19, pose == PoseTigre.Rugir ? 7 : 5, C(120, 205, 255), pose == PoseTigre.Rugir ? 90 : 65);
        d.OX -= hdx; d.OY -= hdy;
        if (pose == PoseTigre.Garra && f == 1)
        {
            // Rastro da garrada: três riscos de luz à frente da pata.
            for (int i = 0; i < 3; i++) d.Lin(fpX + 5 + i * 1.5f, fpY - 12 + i * 2, fpX + 9 + i * 1.5f, fpY - 2 + i * 2, C(220, 240, 255, 190));
        }
        return d;
    }

    // Lâmina de vento que a Investida do Vento Branco deixa pelo caminho.
    private static Desenho LaminaVento()
    {
        var d = new Desenho(20, 12, 0, 0);
        d.Ell(10, 6, 9, 5, C(220, 240, 255, 230), true);
        d.Apagar(10, 8.5f, 8, 4.2f);
        d.Ell(10, 3.2f, 5, 1.2f, C(255, 255, 255, 240), true);
        d.Brilho(10, 5, 9, C(150, 210, 255), 50);
        return d;
    }

    // ------------------------------------------------------------------
    // Ícones dos materiais (16x16)
    // ------------------------------------------------------------------

    private static Tela IconeCoracaoJade()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Ell(8, 8.5f, 6, 5.5f, C(122, 128, 112));
        d.Peca(() => { d.Ell(8.5f, 8.5f, 3.2f, 3.2f, C(60, 178, 122)); d.Ell(8, 8, 1.4f, 1.4f, C(190, 255, 225)); }, 0.6f);
        d.LinM(3, 6, 6, 8, C(60, 178, 122)); d.LinM(11, 11, 13, 13, C(60, 178, 122));
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconeMucoCristal()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Ell(8, 10.5f, 6.5f, 4, C(150, 210, 190));
        d.Poly(new float[] { 5, 9, 7, 2, 9, 9 }, C(110, 225, 210)); d.Lin(6, 8, 7, 3, C(225, 255, 250));
        d.Poly(new float[] { 8.5f, 9, 10.5f, 4.5f, 12, 9 }, C(110, 225, 210));
        d.Set(4, 10, C(230, 255, 250)); d.Set(5, 10, C(230, 255, 250));
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconeGarraTigre()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Tubo(new float[] { 4, 12, 6, 7, 9, 4, 13, 3 }, 2.4f, 0.7f, C(240, 236, 224));
        d.Peca(() => d.Ell(4, 12.5f, 2.6f, 2, C(38, 40, 58)), 0.7f);
        d.Set(6, 7, C(255, 255, 255)); d.Set(7, 6, C(255, 255, 255));
        d.Contorno();
        return d.ParaTela();
    }
}
#endif
