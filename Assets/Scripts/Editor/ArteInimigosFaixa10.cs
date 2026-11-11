#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Décima faixa da masmorra (andares 91-100, fundo do céu estrelado), com os
// desenhos aprovados pelo Pedro em Docs/Bestiario (sprites/ e gerador/mobs.js):
//  - Grou Celeste: parado (1), planando (2) e rajada de asas (1), mais a
//    pena-lâmina que ele solta;
//  - Jiangshi: parado (1), no salto (1) e sem o talismã (1, olhos acesos),
//    mais o talismã que cai no chão;
//  - Dragão Azul Celeste (guardião do andar 100): voar (2, o corpo ondula),
//    garra (1) e sopro (1), cada um com e sem a pérola na garra, e a pérola
//    solta da fúria;
//  - materiais: Pena do Grou Celeste, Talismã Rasgado e Escama do Dragão Azul.
// Usa a mesma tela com y para baixo (Desenho) do ArteInimigosFaixa3.
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static readonly Color32 Grou10 = C(238, 240, 248);
    private static readonly Color32 Noite10 = C(36, 42, 78);
    private static readonly Color32 Estrela10 = C(255, 248, 200);
    private static readonly Color32 Dragao10 = C(52, 122, 205);

    private static void CriarFaixa10(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, Dictionary<string, ItemData> materiais)
    {
        // Grou Celeste (sozinho, andares 91-99).
        var dG = GrouTela(PoseGrou.Parado, 0);
        float pgX = (20f + GrouOX) / dG.W, pgY = (dG.H - (43f + GrouOY)) / dG.H;
        var grou = Montar("Grou", camada, material, ordem, 0.35f, 0.2f, 1.5f, 200, out SpriteRenderer srG, Vector3.zero);
        CaixaDeAcerto(srG, new Vector2(1.6f, 2.2f), new Vector2(0.1f, 1.3f));
        var cg = grou.AddComponent<InimigoGrou>();
        cg.visual = srG;
        cg.parado = Quadros("Grou", "parado", 1, f => GrouTela(PoseGrou.Parado, f).ParaTela(), pgX, pgY);
        cg.planando = Quadros("Grou", "planar", 2, f => GrouTela(PoseGrou.Planar, f).ParaTela(), pgX, pgY);
        cg.rajada = Quadros("Grou", "rajada", 1, f => GrouTela(PoseGrou.Rajada, f).ParaTela(), pgX, pgY);
        cg.penaLamina = Salvar("Grou", "pena_lamina", PenaLamina().ParaTela(), 0.5f, 0.5f);
        cg.dano = 16; cg.raioDeteccao = 9f; cg.resistenciaRecuo = 0.2f;
        cg.nucleo = nucleo; cg.chanceNucleo = 0.3f; cg.cristal = cristal; cg.chanceCristal = 0.01f;
        cg.extra = materiais["Grou"]; cg.chanceExtra = 0.55f;
        srG.sprite = cg.parado[0];
        SalvarPrefab(grou);

        // Jiangshi (bando, andares 91-99).
        var dJ = JiangshiTela(PoseJiangshi.Parado);
        float pjX = (12f + JiaOX) / dJ.W, pjY = (dJ.H - (38f + JiaOY)) / dJ.H;
        var jia = Montar("Jiangshi", camada, material, ordem, 0.3f, 0.15f, 1f, 70, out SpriteRenderer srJ, Vector3.zero);
        CaixaDeAcerto(srJ, new Vector2(1f, 2.1f), new Vector2(0f, 1.1f));
        var cj = jia.AddComponent<InimigoJiangshi>();
        cj.visual = srJ;
        cj.parado = Quadros("Jiangshi", "parado", 1, f => JiangshiTela(PoseJiangshi.Parado).ParaTela(), pjX, pjY);
        cj.saltando = Quadros("Jiangshi", "salto", 1, f => JiangshiTela(PoseJiangshi.Salto).ParaTela(), pjX, pjY);
        cj.semTalisma = Quadros("Jiangshi", "sem_talisma", 1, f => JiangshiTela(PoseJiangshi.SemTalisma).ParaTela(), pjX, pjY);
        cj.talisma = Salvar("Jiangshi", "talisma", Talisma().ParaTela(), 0.5f, 0.5f);
        cj.dano = 9; cj.raioDeteccao = 9f; cj.resistenciaRecuo = 0.3f;
        cj.nucleo = nucleo; cj.chanceNucleo = 0.1f; cj.cristal = cristal; cj.chanceCristal = 0.004f;
        cj.extra = materiais["Jiangshi"]; cj.chanceExtra = 0.45f;
        srJ.sprite = cj.parado[0];
        SalvarPrefab(jia);

        // Dragão Azul Celeste (guardião do andar 100).
        var dD = DragaoTela(PoseDragao.Voar, 0, true);
        float pdX = (40f + DraOX) / dD.W, pdY = (dD.H - (62f + DraOY)) / dD.H;
        var dra = Montar("Dragao", camada, material, ordem, 1.2f, 0.5f, 30f, 2100, out SpriteRenderer srD, Vector3.zero);
        CaixaDeAcerto(srD, new Vector2(4.6f, 2.8f), new Vector2(0.2f, 1.8f));
        var cd = dra.AddComponent<InimigoDragao>();
        cd.visual = srD;
        cd.voando = Quadros("Dragao", "voar", 2, f => DragaoTela(PoseDragao.Voar, f, true).ParaTela(), pdX, pdY);
        cd.garra = Quadros("Dragao", "garra", 1, f => DragaoTela(PoseDragao.Garra, f, true).ParaTela(), pdX, pdY);
        cd.sopro = Quadros("Dragao", "sopro", 1, f => DragaoTela(PoseDragao.Sopro, f, true).ParaTela(), pdX, pdY);
        cd.voandoSemPerola = Quadros("Dragao", "voar_sem_perola", 2, f => DragaoTela(PoseDragao.Voar, f, false).ParaTela(), pdX, pdY);
        cd.garraSemPerola = Quadros("Dragao", "garra_sem_perola", 1, f => DragaoTela(PoseDragao.Garra, f, false).ParaTela(), pdX, pdY);
        cd.soproSemPerola = Quadros("Dragao", "sopro_sem_perola", 1, f => DragaoTela(PoseDragao.Sopro, f, false).ParaTela(), pdX, pdY);
        cd.perola = Salvar("Dragao", "perola", PerolaDragao(false).ParaTela(), 0.5f, 0.5f);
        cd.perolaRachada = Salvar("Dragao", "perola_rachada", PerolaDragao(true).ParaTela(), 0.5f, 0.5f);
        cd.dano = 21; cd.raioDeteccao = 13f; cd.resistenciaRecuo = 0.95f;
        cd.nucleo = nucleoMaior; cd.chanceNucleo = 1f; cd.cristal = cristalMaior; cd.chanceCristal = 0.1f;
        cd.extra = materiais["Dragao"]; cd.chanceExtra = 1f;
        srD.sprite = cd.voando[0];
        SalvarPrefab(dra);
    }

    // ------------------------------------------------------------------
    // Grou Celeste (40x46 no desenho aprovado): grou branco de pescoço
    // escuro, asas com pontas de céu estrelado.
    // ------------------------------------------------------------------

    private enum PoseGrou { Parado, Planar, Rajada }

    private const int GrouOX = 3, GrouOY = 4;

    private static Desenho GrouTela(PoseGrou pose, int f)
    {
        var d = new Desenho(48, 54, GrouOX, GrouOY);
        Color32 B = Grou10, N = Noite10, OURO = C(232, 200, 110), PERNA = C(70, 66, 80);
        bool voa = pose != PoseGrou.Parado;
        bool asaBaixa = pose == PoseGrou.Planar && f == 1;

        // Pernas: em pé ou recolhidas para trás no voo.
        if (voa) { d.Lin(19, 32, 13, 37, PERNA); d.Lin(21, 32, 15, 38, PERNA); }
        else { d.Lin(19, 32, 19, 43, PERNA); d.Lin(21, 32, 24, 36, PERNA); d.Lin(24, 36, 21, 38, PERNA); }

        int sobe = voa ? 4 : 0;
        d.OY -= sobe;
        // Asa de longe.
        if (asaBaixa)
        {
            d.Poly(new float[] { 16, 22, 4, 31, 9, 27, 2, 35, 13, 29 }, Dk(B, 0.8f));
            d.Poly(new float[] { 4, 31, 9, 27, 2, 35, 6, 30 }, N);
        }
        else if (pose == PoseGrou.Rajada)
        {
            d.Poly(new float[] { 17, 22, 12, 4, 15, 13, 8, 9, 13, 26 }, Dk(B, 0.8f));
            d.Poly(new float[] { 12, 4, 15, 13, 8, 9, 11, 8 }, N);
        }
        else
        {
            d.Poly(new float[] { 16, 22, 3, 7, 8, 17, 1, 21, 13, 28 }, Dk(B, 0.8f));
            d.Poly(new float[] { 3, 7, 8, 17, 1, 21, 5, 13 }, N);
        }
        // Cauda, corpo, pescoço e cabeça com a coroa vermelha.
        d.Poly(new float[] { 9, 26, 2, 31, 10, 30 }, N);
        d.Ell(17, 26, 9, 6.5f, B);
        d.Tubo(new float[] { 23, 22, 26, 14, 24, 9, 27, 6 }, 1.7f, 1.5f, N);
        d.Ell(29, 6, 2.8f, 2.4f, B);
        d.Set(29, 4, C(225, 50, 50)); d.Set(30, 4, C(225, 50, 50));
        d.Lin(32, 6, 38, 8, OURO);
        d.Set(30, 6, C(20, 20, 30));
        // Asa de perto.
        if (asaBaixa)
            d.Peca(() =>
            {
                d.Poly(new float[] { 15, 23, 31, 30, 27, 27, 35, 33, 24, 29, 15, 29 }, B);
                d.Poly(new float[] { 31, 30, 27, 27, 35, 33, 29, 29 }, N);
            });
        else if (pose == PoseGrou.Rajada)
            d.Peca(() =>
            {
                d.Poly(new float[] { 15, 23, 34, 7, 30, 15, 40, 13, 26, 25, 15, 29 }, B);
                d.Poly(new float[] { 34, 7, 30, 15, 40, 13, 33, 11 }, N);
            });
        else
            d.Peca(() =>
            {
                d.Poly(new float[] { 15, 23, 31, 14, 27, 20, 35, 21, 24, 27, 15, 29 }, B);
                d.Poly(new float[] { 31, 14, 27, 20, 35, 21, 29, 18 }, N);
            });
        Vector2[] estrelas = asaBaixa
            ? new[] { V(4, 33), V(6, 30), V(3, 34), V(30, 30), V(33, 32), V(28, 28), V(5, 29) }
            : pose == PoseGrou.Rajada
                ? new[] { V(12, 6), V(13, 11), V(9, 9), V(34, 9), V(37, 13), V(31, 13), V(5, 29) }
                : new[] { V(4, 10), V(6, 15), V(3, 20), V(30, 16), V(33, 20), V(28, 19), V(5, 29) };
        foreach (Vector2 p in estrelas) d.Set(p.x, p.y, Estrela10);
        d.OY += sobe;

        d.Contorno();
        d.Sombra(20, 43, voa ? 6 : 8, 1.8f);
        d.Brilho(30, 17 - sobe, 5, C(200, 210, 255), 50);
        d.Brilho(5, 14 - sobe, 5, C(200, 210, 255), 50);
        return d;
    }

    // Pena-lâmina: aponta para a direita (o projétil gira para o rumo).
    private static Desenho PenaLamina()
    {
        var d = new Desenho(14, 8, 2, 1);
        d.Poly(new float[] { 0, 3, 4, 1, 10, 3, 4, 5 }, Grou10);
        d.Poly(new float[] { 7, 2.2f, 10, 3, 7, 3.8f }, Noite10);
        d.Lin(1, 3, 8, 3, C(200, 205, 225));
        d.Contorno();
        d.Brilho(9, 3, 3, C(200, 210, 255), 70);
        return d;
    }

    // ------------------------------------------------------------------
    // Jiangshi (26x40 no desenho aprovado): morto saltador de túnica azul,
    // braços esticados e o talismã amarelo colado na testa.
    // ------------------------------------------------------------------

    private enum PoseJiangshi { Parado, Salto, SemTalisma }

    private const int JiaOX = 3, JiaOY = 4;

    private static Desenho JiangshiTela(PoseJiangshi pose)
    {
        var d = new Desenho(32, 46, JiaOX, JiaOY);
        Color32 R = C(52, 62, 115), P = C(172, 205, 182), CHAP = C(30, 30, 40), OURO = C(210, 170, 70);
        bool salto = pose == PoseJiangshi.Salto;
        int sobe = salto ? 4 : 0;

        d.OY -= sobe;
        d.Poly(new float[] { 9, 35, 12, 35, 12, 38, 8, 38 }, CHAP);
        d.Poly(new float[] { 13, 35, 16, 35, 17, 38, 13, 38 }, CHAP);
        // Túnica (abre um pouco no salto).
        if (salto) d.Poly(new float[] { 6, 14, 18, 14, 21, 35, 3, 35 }, R);
        else d.Poly(new float[] { 6, 14, 18, 14, 19, 36, 5, 36 }, R);
        d.Poly(new float[] { 9, 19, 15, 19, 15, 25, 9, 25 }, OURO);
        d.LinM(9, 22, 15, 22, Dk(OURO, 0.7f));
        // Braços esticados para a frente.
        d.Poly(new float[] { 15, 15, 24, 16, 24, 20, 15, 20 }, R);
        d.Poly(new float[] { 24, 16, 26, 16, 26, 19, 24, 19 }, P);
        // Cabeça e chapéu de oficial.
        d.Ell(12, 10, 4.5f, 4, P);
        d.Poly(new float[] { 6, 4, 18, 4, 17, 8, 7, 8 }, CHAP);
        d.Ell(12, 3, 1.5f, 1.5f, C(210, 50, 40));
        if (pose == PoseJiangshi.SemTalisma)
        {
            // Sem o talismã: o rosto aparece, olhos vermelhos e presas.
            d.Set(10, 10, C(255, 70, 50)); d.Set(14, 10, C(255, 70, 50));
            d.Lin(10, 13, 14, 13, C(60, 30, 30));
            d.Set(11, 14, C(240, 240, 230)); d.Set(13, 14, C(240, 240, 230));
            d.Lin(11, 7, 12, 9, C(240, 212, 92));   // pedacinho rasgado que ficou
        }
        else
        {
            d.Poly(new float[] { 11, 7, 14, 7, 14, 16, 11, 16 }, C(240, 212, 92));
            foreach (Vector2 p in new[] { V(12, 9), V(13, 10), V(12, 11), V(13, 12), V(12, 13) }) d.Set(p.x, p.y, C(200, 40, 40));
            d.Set(10, 11, C(60, 30, 30)); d.Set(15, 11, C(60, 30, 30));
        }
        d.OY += sobe;

        d.Contorno();
        d.Sombra(12, 38, salto ? 5 : 7, 1.6f);
        if (pose == PoseJiangshi.SemTalisma) { d.Brilho(10, 10, 3, C(255, 70, 50), 70); d.Brilho(14, 10, 3, C(255, 70, 50), 70); }
        return d;
    }

    // Talismã que cai no chão quando a jogadora acerta o rosto.
    private static Desenho Talisma()
    {
        var d = new Desenho(10, 14, 2, 1);
        d.Poly(new float[] { 0, 0, 5, 0, 5, 11, 0, 11 }, C(240, 212, 92));
        foreach (Vector2 p in new[] { V(2, 2), V(3, 3), V(2, 4), V(3, 5), V(2, 6), V(2, 8), V(3, 9) }) d.Set(p.x, p.y, C(200, 40, 40));
        d.Contorno();
        return d;
    }

    // ------------------------------------------------------------------
    // Dragão Azul Celeste (86x68 no desenho aprovado): corpo de serpente
    // ondulando sobre nuvens, barriga dourada, crista azul, chifres de cervo
    // e a pérola na garra da frente.
    // ------------------------------------------------------------------

    private enum PoseDragao { Voar, Garra, Sopro }

    private const int DraOX = 4, DraOY = 4;

    private static Desenho DragaoTela(PoseDragao pose, int f, bool comPerola)
    {
        var d = new Desenho(96, 76, DraOX, DraOY);
        Color32 A = Dragao10, BAR = C(232, 212, 150), BAR2 = C(80, 200, 235), OURO = C(250, 220, 120), NUV = C(230, 236, 250),
            CHIFRE = C(240, 230, 210), BOCA = C(90, 20, 40);
        bool abre = pose != PoseDragao.Voar;

        foreach (Vector3 n in new[] { new Vector3(10, 60, 6), new Vector3(20, 62, 7), new Vector3(32, 61, 6), new Vector3(58, 62, 6), new Vector3(70, 60, 7) })
            d.Ell(n.x, n.y, n.z, n.z * 0.55f, NUV);

        // Corpo ondulando (a onda corre entre os dois quadros).
        float[] cx = { 4, 12, 24, 34, 46, 58, 63, 58, 63 };
        float[] cy = { 52, 42, 37, 45, 53, 46, 33, 22, 14 };
        int nPts = cx.Length;
        var corpo = new float[nPts * 2];
        var barriga = new float[nPts * 2];
        for (int i = 0; i < nPts; i++)
        {
            float onda = i > 0 && i < nPts - 2 ? Mathf.Sin(i * 0.9f + f * Mathf.PI) * 1.5f : 0f;
            corpo[i * 2] = cx[i]; corpo[i * 2 + 1] = cy[i] + onda;
            barriga[i * 2] = cx[i]; barriga[i * 2 + 1] = cy[i] + onda + 2.5f;
        }
        d.Tubo(barriga, 4, 4, BAR);
        d.Tubo(corpo, 5, 4.5f, A);
        // Crista nas costas.
        for (int i = 1; i < nPts - 1; i++)
        {
            float x = corpo[i * 2], y = corpo[i * 2 + 1];
            d.Poly(new float[] { x - 2, y - 4, x, y - 8, x + 2, y - 4 }, BAR2);
        }
        // Patas com garras douradas (a da frente estica no golpe).
        foreach (int i in new[] { 2, 5 })
        {
            float x = corpo[i * 2], y = corpo[i * 2 + 1];
            if (pose == PoseDragao.Garra && i == 5)
            {
                d.Lin(x, y + 3, x + 7, y + 6, A, 2);
                for (int k = -1; k <= 1; k++) d.Lin(x + 7, y + 6, x + 10, y + 5 + k * 2, OURO);
            }
            else
            {
                d.Lin(x, y + 3, x + 2, y + 9, A, 2);
                for (int k = -1; k <= 1; k++) d.Set(x + 2 + k, y + 10, OURO);
            }
        }

        // Chifres de cervo, cabeça, focinho e juba.
        d.Lin(66, 10, 60, 2, CHIFRE); d.Lin(62, 5, 58, 6, CHIFRE); d.Lin(68, 9, 68, 1, CHIFRE);
        d.Ell(68, 14, 7, 5.5f, A);
        d.Ell(76, 16, 5.5f, 3.5f, Lt(A, 1.15f));
        foreach (int y in new[] { 8, 11, 14 }) d.Lin(62, y, 56, y + 3, BAR2);
        if (abre)
        {
            // Mandíbula de baixo caída, boca aberta com dentes.
            float cai = pose == PoseDragao.Sopro ? 4f : 2.5f;
            d.Ell(75, 17 + cai * 0.6f, 4.5f, 1.4f + cai * 0.35f, BOCA, true);
            d.Ell(75, 19.5f + cai, 5, 2.2f, Lt(A, 1.05f));
            for (int x = 72; x <= 79; x += 2) d.Set(x, 18, C(245, 245, 235));
            d.Lin(80, 19 + cai, 85, 25 + cai, OURO);
        }
        else
        {
            d.Lin(74, 18, 80, 18, C(30, 50, 90));
            d.Lin(80, 18, 85, 24, OURO);
        }
        d.Lin(78, 13, 85, 9, OURO);
        d.Set(70, 12, C(255, 230, 80)); d.Set(71, 12, C(40, 20, 10));
        if (comPerola) d.Ell(80, 34, 3.2f, 3.2f, C(240, 244, 255));

        d.Contorno();
        if (comPerola) d.Brilho(80, 34, 8, C(180, 210, 255), 90);
        foreach (Vector2 p in new[] { V(40, 30), V(18, 28), V(50, 20) }) d.Brilho(p.x, p.y, 4, C(255, 240, 140), 70);
        if (pose == PoseDragao.Sopro) d.Brilho(79, 19, 7, C(200, 230, 255), 110);
        return d;
    }

    // Pérola do Dragão (inteira ou rachada).
    private static Desenho PerolaDragao(bool rachada)
    {
        var d = new Desenho(20, 20, 0, 0);
        d.Ell(10, 10, 4.5f, 4.5f, C(240, 244, 255));
        d.Ell(9, 9, 1.6f, 1.6f, C(255, 255, 255), true);
        if (rachada)
        {
            Color32 r = C(90, 110, 160);
            d.LinM(7, 6, 10, 10, r); d.LinM(10, 10, 9, 14, r); d.LinM(10, 10, 14, 9, r);
        }
        d.Contorno();
        d.Brilho(10, 10, 10, C(180, 210, 255), rachada ? 50 : 100);
        return d;
    }

    // ------------------------------------------------------------------
    // Ícones dos materiais (16x16)
    // ------------------------------------------------------------------

    private static Tela IconePenaGrou()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Poly(new float[] { 2, 14, 5, 8, 10, 3, 14, 1, 12, 6, 7, 11 }, Grou10);
        d.Poly(new float[] { 10, 3, 14, 1, 12, 6, 11, 4 }, Noite10);
        d.Lin(2, 14, 12, 3, C(200, 205, 225));
        d.Set(12, 3, Estrela10);
        d.Contorno();
        d.Brilho(12, 3, 4, C(200, 210, 255), 70);
        return d.ParaTela();
    }

    private static Tela IconeTalismaRasgado()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Poly(new float[] { 4, 1, 12, 2, 11, 9, 13, 11, 10, 14, 5, 13, 6, 9 }, C(240, 212, 92));
        foreach (Vector2 p in new[] { V(8, 3), V(9, 4), V(8, 5), V(9, 6), V(8, 7), V(8, 10), V(9, 11) }) d.Set(p.x, p.y, C(200, 40, 40));
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconeEscamaDragao()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Poly(new float[] { 8, 1, 14, 6, 12, 13, 8, 15, 4, 13, 2, 6 }, Dragao10);
        d.Poly(new float[] { 8, 3, 12, 6, 11, 11, 8, 13 }, Lt(Dragao10, 1.2f));
        d.LinM(8, 2, 8, 14, C(80, 200, 235));
        d.Set(6, 5, C(230, 245, 255));
        d.Contorno();
        d.Brilho(8, 8, 8, C(180, 210, 255), 50);
        return d.ParaTela();
    }
}
#endif
