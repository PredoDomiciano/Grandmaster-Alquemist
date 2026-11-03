#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Desenha (pixel art em 3/4, com volume e sombra de contato) os inimigos da
// masmorra até o andar 10 e monta os prefabs e os itens que eles derrubam:
//  - Javali Presa-de-Ferro: andar (4), preparar (2), investir (4), tonto (2);
//  - Morcego Lamento-de-Jade: voar (4), mergulho (1), sombra no chão;
//  - Pangolim Couraça-de-Bronze: andar (4), enrolar (3), bola (4), guarda (2), tonto (2);
//  - Núcleo de Fera (1º Grau), Núcleo de Fera Maior (2º Grau), Cristal de Qi
//    Celeste e Cristal de Qi Celeste Maior.
// Menu: Ferramentas/Masmorra/Criar Inimigos. Quadros em Assets/Sprites/Inimigos,
// prefabs em Assets/Resources/Inimigos, itens em Assets/Resources/Itens.
public static class ArteInimigos
{
    private const int PPU = 16;
    private const string PastaSprites = "Assets/Sprites/Inimigos";
    private const string PastaPrefabs = "Assets/Resources/Inimigos";
    private const string PastaItens = "Assets/Resources/Itens";

    // ------------------------------------------------------------------
    // Tela de pintura
    // ------------------------------------------------------------------

    private class Tela
    {
        public readonly int L, A;
        public readonly Color32[] Px;

        public Tela(int l, int a)
        {
            L = l; A = a;
            Px = new Color32[l * a];
        }

        public bool Dentro(int x, int y) => x >= 0 && y >= 0 && x < L && y < A;
        public bool Opaco(int x, int y) => Dentro(x, y) && Px[y * L + x].a > 0;
        public Color32 Ler(int x, int y) => Dentro(x, y) ? Px[y * L + x] : new Color32(0, 0, 0, 0);

        public void P(int x, int y, Color32 c)
        {
            if (Dentro(x, y)) Px[y * L + x] = c;
        }

        public void Ret(int x0, int y0, int x1, int y1, Color32 c)
        {
            for (int x = x0; x <= x1; x++)
                for (int y = y0; y <= y1; y++)
                    P(x, y, c);
        }

        public void Elipse(float cx, float cy, float rx, float ry, Color32 c)
        {
            for (int x = 0; x < L; x++)
                for (int y = 0; y < A; y++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny <= 1f) P(x, y, c);
                }
        }

        // Elipse com volume: luz vindo de cima à esquerda, sombra embaixo.
        public void Volume(float cx, float cy, float rx, float ry, Color32 claro, Color32 medio, Color32 escuro)
        {
            for (int x = 0; x < L; x++)
                for (int y = 0; y < A; y++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    float d = nx * nx + ny * ny;
                    if (d > 1f) continue;
                    float luz = -0.45f * nx + 0.8f * ny;
                    Color32 c = luz > 0.4f ? claro : luz < -0.3f ? escuro : medio;
                    if (d > 0.8f && ny < -0.2f) c = escuro;   // borda de baixo sempre na sombra
                    P(x, y, c);
                }
        }

        public void Triangulo(Vector2 a, Vector2 b, Vector2 c, Color32 cor)
        {
            for (int x = 0; x < L; x++)
                for (int y = 0; y < A; y++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    float d1 = Lado(p, a, b), d2 = Lado(p, b, c), d3 = Lado(p, c, a);
                    bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
                    if (!(neg && pos)) P(x, y, cor);
                }
        }

        private static float Lado(Vector2 p, Vector2 a, Vector2 b) => (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);

        public void Linha(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, err = dx + dy;
            while (true)
            {
                P(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        // Contorno de 1 px em volta de tudo que é opaco.
        public void Contorno(Color32 c)
        {
            var marcar = new List<int>();
            for (int x = 0; x < L; x++)
                for (int y = 0; y < A; y++)
                {
                    if (Opaco(x, y)) continue;
                    if (Opaco(x - 1, y) || Opaco(x + 1, y) || Opaco(x, y - 1) || Opaco(x, y + 1)) marcar.Add(y * L + x);
                }
            foreach (int i in marcar) Px[i] = c;
        }

        // Sombra de contato no chão, só onde ainda está vazio (fica por baixo).
        public void Sombra(float cx, float cy, float rx, float ry)
        {
            for (int x = 0; x < L; x++)
                for (int y = 0; y < A; y++)
                {
                    float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                    if (nx * nx + ny * ny <= 1f && !Opaco(x, y)) Px[y * L + x] = new Color32(0, 0, 0, 90);
                }
        }

        public void Estrela(int cx, int cy)
        {
            var amarelo = new Color32(255, 226, 90, 255);
            P(cx, cy, new Color32(255, 255, 230, 255));
            P(cx - 1, cy, amarelo); P(cx + 1, cy, amarelo); P(cx, cy - 1, amarelo); P(cx, cy + 1, amarelo);
        }
    }

    private static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    // ------------------------------------------------------------------
    // Javali Presa-de-Ferro (32x32, olhando para a direita, pés em y = 4)
    // ------------------------------------------------------------------

    private enum PoseJavali { Andar, Preparar, Investir, Tonto }

    private static Tela Javali(PoseJavali pose, int fase)
    {
        var t = new Tela(32, 32);
        Color32 pernaLonge = C(46, 28, 20), pernaPerto = C(80, 52, 36), casco = C(28, 18, 14);
        bool aceso = pose == PoseJavali.Preparar || pose == PoseJavali.Investir;

        int bob = pose == PoseJavali.Andar ? fase % 2 : pose == PoseJavali.Investir ? (fase + 1) % 2 : 0;
        int cabeca = aceso ? 1 : 0;

        // Passos: cada perna anda alguns pixels para frente/trás.
        int a = new[] { 0, 1, 0, -1 }[fase % 4];
        int tFrente = 0, tTras = 0, pFrente = 0, pTras = 0, levantaPerto = 0;
        switch (pose)
        {
            case PoseJavali.Andar: pTras = a; tTras = -a; pFrente = -a; tFrente = a; break;
            case PoseJavali.Investir:
                pFrente = tFrente = new[] { 2, 1, -1, 0 }[fase % 4];
                pTras = tTras = new[] { -2, -1, 1, 0 }[fase % 4];
                break;
            case PoseJavali.Preparar: pFrente = fase == 0 ? -1 : 1; levantaPerto = fase == 0 ? 1 : 0; break;
        }

        void Perna(int x, int dx, Color32 cor, int levanta)
        {
            t.Ret(x + dx, 4 + levanta, x + dx + 1, 8, cor);
            t.Ret(x + dx, 4 + levanta, x + dx + 1, 4 + levanta, casco);
        }

        Perna(10, tTras, pernaLonge, 0);
        Perna(21, tFrente, pernaLonge, 0);

        // Corpo e rabinho.
        t.Volume(15f, 12f + bob, 9.5f, 5.5f, C(124, 84, 56), C(90, 58, 40), C(56, 34, 24));
        t.P(5, 13 + bob, pernaLonge); t.P(5, 14 + bob, pernaLonge); t.P(4, 14 + bob, pernaLonge);

        // Crista de cerdas no lombo (acende laranja no preparo e na investida).
        Color32 crista = aceso ? C(255, 150, 60) : C(40, 24, 16);
        Color32 pontaCrista = aceso ? C(255, 226, 150) : C(64, 40, 28);
        for (int x = 7; x <= 19; x++)
        {
            int topo = -1;
            for (int y = t.A - 1; y >= 0; y--) if (t.Opaco(x, y)) { topo = y; break; }
            if (topo < 0) continue;
            t.P(x, topo + 1, crista);
            if (x % 2 == 0) t.P(x, topo + 2, pontaCrista);
        }

        Perna(12, pTras, pernaPerto, 0);
        Perna(23, pFrente, pernaPerto, levantaPerto);

        // Cabeça, focinho, presa de ferro com veio vermelho, orelha e olho.
        int o = bob - cabeca;
        t.Volume(24f, 12f + o, 4.5f, 4f, C(130, 88, 58), C(96, 62, 42), C(62, 40, 28));
        t.Ret(27, 10 + o, 29, 12 + o, C(158, 106, 86));
        t.Ret(27, 10 + o, 29, 10 + o, C(120, 78, 62));
        t.P(29, 12 + o, C(176, 124, 102));
        t.P(29, 11 + o, C(60, 30, 24));
        t.P(28, 9 + o, C(200, 50, 36));
        t.P(29, 9 + o, C(96, 96, 112));
        t.P(30, 10 + o, C(160, 160, 176));
        t.P(30, 9 + o, C(96, 96, 112));
        t.P(22, 16 + o, C(166, 104, 84)); t.P(21, 17 + o, C(100, 64, 44)); t.P(22, 17 + o, C(100, 64, 44));
        t.P(25, 13 + o, aceso ? C(235, 70, 40) : C(20, 10, 8));

        if (pose == PoseJavali.Tonto)
        {
            if (fase == 0) { t.Estrela(21, 21); t.Estrela(27, 22); }
            else { t.Estrela(23, 23); t.Estrela(28, 20); }
        }

        t.Contorno(C(26, 14, 10));

        // Poeira atrás da investida (sem contorno, translúcida).
        if (pose == PoseJavali.Investir)
        {
            int px = 3 - fase % 2;
            for (int x = px - 1; x <= px + 1; x++)
                for (int y = 4; y <= 6; y++)
                    if (!t.Opaco(x, y)) t.P(x, y, C(190, 170, 140, 120));
        }

        t.Sombra(16f, 4.5f, 10f, 2.2f);
        return t;
    }

    // ------------------------------------------------------------------
    // Morcego Lamento-de-Jade (24x24, de frente; a sombra é outro sprite)
    // ------------------------------------------------------------------

    private static Tela Morcego(int fase, bool mergulho)
    {
        var t = new Tela(24, 24);
        Color32 membrana = C(70, 170, 120, 235), membranaClara = C(130, 220, 170, 240), osso = C(36, 84, 64);

        void Asa(Vector2 ombro, Vector2 ponta, Vector2 baixo)
        {
            foreach (bool espelho in new[] { false, true })
            {
                Vector2 M(Vector2 v) => espelho ? new Vector2(24f - v.x, v.y) : v;
                t.Triangulo(M(ombro), M(ponta), M(baixo), membrana);
                Vector2 meio = (ponta + baixo) * 0.5f;
                t.Triangulo(M(ombro), M(ponta), M(Vector2.Lerp(ponta, meio, 0.5f)), membranaClara);
                Vector2 a = M(ombro), b = M(ponta);
                t.Linha(Mathf.FloorToInt(a.x), Mathf.FloorToInt(a.y), Mathf.FloorToInt(b.x), Mathf.FloorToInt(b.y), osso);
            }
        }

        if (mergulho)
        {
            Asa(new Vector2(9.5f, 13f), new Vector2(7f, 16f), new Vector2(8.5f, 8f));
        }
        else
        {
            Vector2[] pontas = { new Vector2(2f, 20f), new Vector2(1f, 13f), new Vector2(3f, 5f), new Vector2(1f, 13f) };
            Vector2[] baixos = { new Vector2(5.5f, 10f), new Vector2(4f, 8f), new Vector2(7f, 6f), new Vector2(4f, 8f) };
            Asa(new Vector2(9.5f, 12.5f), pontas[fase % 4], baixos[fase % 4]);
        }

        Color32 claro = C(104, 88, 120), medio = C(72, 60, 86), escuro = C(44, 36, 56);
        t.Volume(12f, 11f, 3f, 3.6f, claro, medio, escuro);
        t.Volume(12f, 14.6f, 2.6f, 2.2f, claro, medio, escuro);
        t.P(10, 16, medio); t.P(10, 17, medio); t.P(14, 16, medio); t.P(14, 17, medio);
        t.P(11, 15, C(170, 255, 200)); t.P(13, 15, C(170, 255, 200));
        t.P(11, 13, C(240, 240, 230)); t.P(13, 13, C(240, 240, 230));
        t.P(11, 7, escuro); t.P(13, 7, escuro);

        t.Contorno(C(20, 14, 26));
        return t;
    }

    private static Tela SombraPequena(int l, int a)
    {
        var t = new Tela(l, a);
        t.Elipse(l / 2f, a / 2f, l / 2f - 0.5f, a / 2f - 0.5f, C(0, 0, 0, 90));
        return t;
    }

    // ------------------------------------------------------------------
    // Pangolim Couraça-de-Bronze (48x48, olhando para a direita, pés em y = 5)
    // ------------------------------------------------------------------

    private enum PosePangolim { Andar, Enrolar, Bola, Guarda, Tonto }

    private static readonly Color32 EscamaEscura = C(92, 58, 24), EscamaMedia = C(160, 106, 46),
        EscamaClara = C(216, 162, 82), EscamaBrilho = C(248, 210, 130), Runa = C(255, 150, 60);

    private static Tela Pangolim(PosePangolim pose, int fase)
    {
        var t = new Tela(48, 48);
        if (pose == PosePangolim.Bola || (pose == PosePangolim.Enrolar && fase == 2))
        {
            Bola(t, pose == PosePangolim.Bola ? fase : 0);
            t.Contorno(C(32, 18, 8));
            t.Sombra(24f, 5.5f, 11f, 2.4f);
            return t;
        }

        bool guarda = pose == PosePangolim.Guarda;
        bool enrolando = pose == PosePangolim.Enrolar;
        int bob = pose == PosePangolim.Andar ? fase % 2 : 0;
        int a = pose == PosePangolim.Andar ? new[] { 0, 1, 0, -1 }[fase % 4] : 0;
        Color32 pele = C(128, 94, 72), peleClara = C(152, 114, 90), peleEscura = C(96, 68, 52), garra = C(214, 204, 184);

        void Perna(int x, int dx, Color32 cor)
        {
            t.Ret(x + dx, 5, x + dx + 2, 10, cor);
            t.P(x + dx + 2, 5, garra); t.P(x + dx + 3, 5, garra);
        }

        if (!guarda && !(enrolando && fase == 1))
        {
            Perna(14, -a, peleEscura);
            Perna(29, a, peleEscura);
        }

        // Cauda grossa de escamas.
        float rx = enrolando && fase == 1 ? 12f : 14f;
        float ry = guarda ? 8.5f : enrolando && fase == 1 ? 11f : 9.5f;
        float cy = guarda ? 14f : 16f + bob;
        if (enrolando && fase == 1)
        {
            t.Volume(12f, 24f, 4f, 3.5f, EscamaClara, EscamaMedia, EscamaEscura);   // cauda já por cima
        }
        else
        {
            t.Volume(9f, 12f + bob, 4f, 3.5f, EscamaClara, EscamaMedia, EscamaEscura);
            t.Volume(6f, 9.5f + bob, 3f, 2.6f, EscamaClara, EscamaMedia, EscamaEscura);
            t.Volume(3.5f, 7f + bob, 2f, 1.8f, EscamaClara, EscamaMedia, EscamaEscura);
        }

        // Corpo em domo com fileiras de escamas.
        t.Volume(22f, cy, rx, ry, guarda ? EscamaBrilho : EscamaClara, EscamaMedia, EscamaEscura);
        Escamas(t, 22f, cy, rx, ry);

        if (!guarda && !(enrolando && fase == 1))
        {
            Perna(17, a, pele);
            Perna(32, -a, pele);
        }

        // Cabeça (some na guarda e no fim do enrolar).
        if (!guarda && !(enrolando && fase == 1))
        {
            int dx = enrolando ? -2 : 0, dy = enrolando ? -2 : 0;
            t.Volume(37f + dx, 12f + bob + dy, 5f, 4f, peleClara, pele, peleEscura);
            t.Ret(41 + dx, 11 + bob + dy, 43 + dx, 12 + bob + dy, peleClara);
            t.P(43 + dx, 12 + bob + dy, C(50, 30, 22));
            t.P(38 + dx, 13 + bob + dy, C(20, 10, 8));
            for (int x = 34 + dx; x <= 38 + dx; x++) t.P(x, 15 + bob + dy, EscamaClara);
        }

        // Runas acesas ao longo da espinha (mais fortes na guarda).
        for (int x = 14; x <= 30; x += 4)
        {
            float k = (x - 22f) / rx;
            int y = Mathf.RoundToInt(cy + ry * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k))) - 2;
            t.P(x, y, Runa);
            if (guarda && fase == 0) { t.P(x, y - 1, C(255, 220, 140)); t.P(x + 1, y, Runa); }
        }

        if (pose == PosePangolim.Tonto)
        {
            if (fase == 0) { t.Estrela(34, 21); t.Estrela(40, 23); }
            else { t.Estrela(36, 24); t.Estrela(41, 20); }
        }

        t.Contorno(C(32, 18, 8));
        t.Sombra(22f, 5.5f, 16f, 2.6f);
        return t;
    }

    // Fileiras de escamas: linhas mais escuras com falhas alternadas (como
    // telhas), só dentro da elipse do corpo.
    private static void Escamas(Tela t, float cx, float cy, float rx, float ry)
    {
        int baseY = Mathf.RoundToInt(cy - ry);
        for (int x = 0; x < t.L; x++)
            for (int y = 0; y < t.A; y++)
            {
                float nx = (x + 0.5f - cx) / rx, ny = (y + 0.5f - cy) / ry;
                if (nx * nx + ny * ny > 0.86f) continue;
                int fileira = (y - baseY) / 3;
                int u = (x + (fileira % 2) * 2) % 4, v = (y - baseY) % 3;
                if ((v == 0 && u != 0) || (u == 0 && v == 1))
                {
                    Color32 atual = t.Ler(x, y);
                    t.P(x, y, atual.r >= EscamaClara.r ? EscamaMedia : EscamaEscura);
                }
            }
    }

    // Bola rolando: escamas em espiral que giram a cada quadro.
    private static void Bola(Tela t, int fase)
    {
        const float cx = 24f, cy = 16f, r = 11.5f;
        t.Volume(cx, cy, r, r, EscamaClara, EscamaMedia, EscamaEscura);
        float giro = fase * Mathf.PI / 8f;
        for (int x = 0; x < t.L; x++)
            for (int y = 0; y < t.A; y++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > r - 0.8f || d < 1.5f) continue;
                float ang = Mathf.Atan2(dy, dx) + giro + d * 0.18f;
                int anel = Mathf.FloorToInt(d / 3.2f);
                float pedacos = 5f + anel * 3f;
                float frac = Mathf.Repeat(ang / (Mathf.PI * 2f) * pedacos, 1f);
                if (frac < 0.18f || Mathf.Repeat(d, 3.2f) < 0.7f)
                {
                    Color32 atual = t.Ler(x, y);
                    t.P(x, y, atual.r >= EscamaClara.r ? EscamaMedia : EscamaEscura);
                }
            }
        // Runa acesa girando com a bola.
        float ar = -giro * 2f;
        t.P(Mathf.RoundToInt(cx + Mathf.Cos(ar) * 7f), Mathf.RoundToInt(cy + Mathf.Sin(ar) * 7f), Runa);
        t.P(Mathf.RoundToInt(cx - Mathf.Cos(ar) * 7f), Mathf.RoundToInt(cy - Mathf.Sin(ar) * 7f), Runa);
    }

    // ------------------------------------------------------------------
    // Ícones dos itens (16x16, 1 px de folga para o contorno)
    // ------------------------------------------------------------------

    private static Tela IconeNucleo(bool maior)
    {
        var t = new Tela(16, 16);
        float r = maior ? 6f : 5f;
        Color32 brilho = maior ? C(255, 210, 120, 90) : C(255, 150, 60, 90);
        t.Elipse(8f, 8f, r + 1.4f, r + 1.4f, brilho);
        var halo = (Color32[])t.Px.Clone();
        System.Array.Clear(t.Px, 0, t.Px.Length);
        if (maior) t.Volume(8f, 8f, r, r, C(255, 226, 140), C(222, 160, 70), C(140, 90, 30));
        else t.Volume(8f, 8f, r, r, C(255, 196, 116), C(232, 122, 52), C(150, 62, 30));
        t.P(6, 10, C(255, 250, 220)); t.P(7, 10, C(255, 240, 190)); t.P(6, 9, C(255, 240, 190));
        if (maior) { t.P(8, 6, Runa); t.P(9, 7, Runa); t.P(10, 8, Runa); t.P(5, 7, Runa); }
        t.Contorno(C(60, 24, 10));
        for (int i = 0; i < t.Px.Length; i++) if (t.Px[i].a == 0) t.Px[i] = halo[i];
        return t;
    }

    private static Tela IconeCristal(bool maior)
    {
        var t = new Tela(16, 16);
        void Lasca(float x, float baseY, float alto, float largo)
        {
            var topo = new Vector2(x, baseY + alto);
            var esq = new Vector2(x - largo, baseY + alto * 0.35f);
            var dir = new Vector2(x + largo, baseY + alto * 0.35f);
            var fundo = new Vector2(x, baseY);
            t.Triangulo(topo, esq, fundo, C(210, 245, 255));
            t.Triangulo(topo, dir, fundo, C(110, 176, 230));
            t.Linha(Mathf.RoundToInt(x), Mathf.RoundToInt(baseY + 1), Mathf.RoundToInt(x), Mathf.RoundToInt(baseY + alto - 1), C(160, 220, 255));
        }
        if (maior)
        {
            Lasca(5f, 2f, 8f, 2.5f);
            Lasca(11f, 2f, 9f, 2.5f);
            Lasca(8f, 2f, 12f, 3f);
        }
        else
        {
            Lasca(8f, 2f, 12f, 3.5f);
        }
        t.Contorno(C(20, 40, 70));
        t.P(9, 11, C(255, 255, 255));
        return t;
    }

    // ------------------------------------------------------------------
    // Menu
    // ------------------------------------------------------------------

    [MenuItem("Ferramentas/Masmorra/Criar Inimigos")]
    public static void Criar()
    {
        Pasta("Assets/Sprites", "Inimigos");
        Pasta("Assets/Resources", "Inimigos");
        Pasta("Assets/Resources", "Itens");

        // Itens que os inimigos derrubam.
        ItemConsumivelQi nucleo = Item("Nucleo de Fera 1 Grau", "Núcleo de Fera (1º Grau)", "nucleo_fera_1",
            Salvar("Icones", "Nucleo_1", IconeNucleo(false), 0.5f, 0.5f), 50f, 0f, 2, 2f);
        ItemConsumivelQi nucleoMaior = Item("Nucleo de Fera 2 Grau Maior", "Núcleo de Fera Maior (2º Grau)", "nucleo_fera_2",
            Salvar("Icones", "Nucleo_2", IconeNucleo(true), 0.5f, 0.5f), 300f, 0f, 6, 3f);
        ItemConsumivelQi cristal = Item("Cristal de Qi Celeste", "Cristal de Qi Celeste", "cristal_qi_celeste",
            Salvar("Icones", "Cristal", IconeCristal(false), 0.5f, 0.5f), 0f, 0.10f, 99, 0f);
        ItemConsumivelQi cristalMaior = Item("Cristal de Qi Celeste Maior", "Cristal de Qi Celeste Maior", "cristal_qi_celeste_maior",
            Salvar("Icones", "Cristal_Maior", IconeCristal(true), 0.5f, 0.5f), 0f, 0.25f, 99, 0f);

        GameObject mole = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Mole.prefab");
        int camada = mole != null ? mole.layer : 10;
        SpriteRenderer srMole = mole != null ? mole.GetComponentInChildren<SpriteRenderer>() : null;
        Material material = srMole != null ? srMole.sharedMaterial : null;
        int ordem = srMole != null ? srMole.sortingOrder : 5;

        // Javali.
        float pjY = 4.5f / 32f;
        var javali = Montar("Javali", camada, material, ordem, 0.45f, 0.45f, 3f, 100, out SpriteRenderer srJ, Vector3.zero);
        CaixaDeAcerto(srJ, new Vector2(1.7f, 1.1f), new Vector2(0.05f, 0.65f));
        var cj = javali.AddComponent<InimigoJavali>();
        cj.visual = srJ;
        cj.andando = Quadros("Javali", "andar", 4, f => Javali(PoseJavali.Andar, f), 0.5f, pjY);
        cj.preparando = Quadros("Javali", "preparar", 2, f => Javali(PoseJavali.Preparar, f), 0.5f, pjY);
        cj.investindo = Quadros("Javali", "investir", 4, f => Javali(PoseJavali.Investir, f), 0.5f, pjY);
        cj.tonto = Quadros("Javali", "tonto", 2, f => Javali(PoseJavali.Tonto, f), 0.5f, pjY);
        cj.dano = 10; cj.raioDeteccao = 6f;
        cj.nucleo = nucleo; cj.chanceNucleo = 0.20f; cj.cristal = cristal; cj.chanceCristal = 0.005f;
        srJ.sprite = cj.andando[0];
        SalvarPrefab(javali);

        // Morcego (desenho no alto, sombra no chão).
        var morcego = Montar("Morcego", camada, material, ordem, 0.3f, 0.3f, 0.6f, 45, out SpriteRenderer srM, new Vector3(0f, 0.9f, 0f));
        CaixaDeAcerto(srM, new Vector2(1.2f, 1f), new Vector2(0f, 0.2f));
        var cm = morcego.AddComponent<InimigoMorcego>();
        cm.visual = srM;
        var voo = new List<Sprite>();
        for (int f = 0; f < 4; f++) voo.Add(Salvar("Morcego", $"voar_{f}", Morcego(f, false), 0.5f, 0.35f));
        cm.voando = voo.ToArray();
        cm.mergulhando = new[] { Salvar("Morcego", "mergulho_0", Morcego(0, true), 0.5f, 0.35f) };
        cm.dano = 6; cm.raioDeteccao = 6.5f;
        cm.nucleo = nucleo; cm.chanceNucleo = 0.12f; cm.cristal = cristal; cm.chanceCristal = 0.005f;
        srM.sprite = cm.voando[0];
        var sombra = new GameObject("Sombra");
        sombra.transform.SetParent(morcego.transform, false);
        var srS = sombra.AddComponent<SpriteRenderer>();
        srS.sprite = Salvar("Morcego", "sombra", SombraPequena(12, 5), 0.5f, 0.5f);
        srS.sortingOrder = ordem - 1;
        if (material != null) srS.sharedMaterial = material;
        SalvarPrefab(morcego);

        // Pangolim (guardião do andar 10).
        float ppY = 5.5f / 48f;
        var pangolim = Montar("Pangolim", camada, material, ordem, 1.1f, 1.0f, 20f, 600, out SpriteRenderer srP, Vector3.zero);
        CaixaDeAcerto(srP, new Vector2(2.8f, 1.7f), new Vector2(0f, 0.95f));
        var cp = pangolim.AddComponent<InimigoPangolim>();
        cp.visual = srP;
        cp.andando = Quadros("Pangolim", "andar", 4, f => Pangolim(PosePangolim.Andar, f), 0.5f, ppY);
        cp.enrolando = Quadros("Pangolim", "enrolar", 3, f => Pangolim(PosePangolim.Enrolar, f), 0.5f, ppY);
        cp.bola = Quadros("Pangolim", "bola", 4, f => Pangolim(PosePangolim.Bola, f), 0.5f, ppY);
        cp.guarda = Quadros("Pangolim", "guarda", 2, f => Pangolim(PosePangolim.Guarda, f), 0.5f, ppY);
        cp.tonto = Quadros("Pangolim", "tonto", 2, f => Pangolim(PosePangolim.Tonto, f), 0.5f, ppY);
        cp.dano = 15; cp.raioDeteccao = 9f; cp.resistenciaRecuo = 0.9f;
        cp.nucleo = nucleoMaior; cp.chanceNucleo = 1f; cp.cristal = cristalMaior; cp.chanceCristal = 0.05f;
        srP.sprite = cp.andando[0];
        SalvarPrefab(pangolim);

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        Debug.Log("[Inimigos] Javali, Morcego e Pangolim criados em " + PastaPrefabs + ".");
    }

    // Objeto base de um inimigo: Rigidbody (sem gravidade, sem girar),
    // colisor redondo nos pés, EnemyHealth e o filho "Visual" com o desenho.
    private static GameObject Montar(string nome, int camada, Material material, int ordem, float raio, float alturaColisor,
        float massa, int vida, out SpriteRenderer visual, Vector3 posVisual)
    {
        var raiz = new GameObject(nome) { layer = camada };
        var rb = raiz.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = massa;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var col = raiz.AddComponent<CircleCollider2D>();
        col.radius = raio;
        col.offset = new Vector2(0f, alturaColisor);

        var vidaComp = raiz.AddComponent<EnemyHealth>();
        var so = new SerializedObject(vidaComp);
        so.FindProperty("maxHealth").intValue = vida;
        so.ApplyModifiedPropertiesWithoutUndo();

        var go = new GameObject("Visual") { layer = camada };
        go.transform.SetParent(raiz.transform, false);
        go.transform.localPosition = posVisual;
        visual = go.AddComponent<SpriteRenderer>();
        visual.sortingOrder = ordem;
        if (material != null) visual.sharedMaterial = material;
        return raiz;
    }

    // Área de acerto do corpo inteiro (gatilho no "Visual"): o colisor físico
    // fica só nos pés, e a espada do jogador procura inimigos pela área do
    // golpe. Sem isto o golpe "passava por cima" do bicho sem dar dano. No
    // morcego ela sobe junto com o voo.
    private static void CaixaDeAcerto(SpriteRenderer visual, Vector2 tamanho, Vector2 deslocamento)
    {
        var caixa = visual.gameObject.AddComponent<BoxCollider2D>();
        caixa.isTrigger = true;
        caixa.size = tamanho;
        caixa.offset = deslocamento;
    }

    private static void SalvarPrefab(GameObject raiz)
    {
        PrefabUtility.SaveAsPrefabAsset(raiz, $"{PastaPrefabs}/{raiz.name}.prefab");
        Object.DestroyImmediate(raiz);
    }

    private static Sprite[] Quadros(string bicho, string anim, int n, System.Func<int, Tela> desenhar, float pivoX, float pivoY)
    {
        var lista = new Sprite[n];
        for (int f = 0; f < n; f++) lista[f] = Salvar(bicho, $"{anim}_{f}", desenhar(f), pivoX, pivoY);
        return lista;
    }

    private static Sprite Salvar(string bicho, string nome, Tela t, float pivoX, float pivoY)
    {
        Pasta(PastaSprites, bicho);
        string png = $"{PastaSprites}/{bicho}/{nome}.png";
        var tex = new Texture2D(t.L, t.A, TextureFormat.RGBA32, false);
        tex.SetPixels32(t.Px);
        tex.Apply();
        File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(png);

        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PPU;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        var config = new TextureImporterSettings();
        imp.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.Custom;
        config.spritePivot = new Vector2(pivoX, pivoY);
        imp.SetTextureSettings(config);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(png);
    }

    private static ItemConsumivelQi Item(string arquivo, string nome, string id, Sprite icone, float qi, float fracao, int nivel, float toxicidade)
    {
        string caminho = $"{PastaItens}/{arquivo}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemConsumivelQi>(caminho);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemConsumivelQi>();
            AssetDatabase.CreateAsset(item, caminho);
        }
        item.id = id;
        item.itemName = nome;
        item.icon = icone;
        item.isStackable = true;
        item.maxStack = 99;
        item.qi = qi;
        item.fracaoBarra = fracao;
        item.nivelFonte = nivel;
        item.toxicidade = toxicidade;
        EditorUtility.SetDirty(item);
        return item;
    }

    private static void Pasta(string pai, string nome)
    {
        if (!AssetDatabase.IsValidFolder($"{pai}/{nome}")) AssetDatabase.CreateFolder(pai, nome);
    }
}
#endif
