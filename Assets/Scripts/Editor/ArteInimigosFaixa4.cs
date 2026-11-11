#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Quarta faixa da masmorra (andares 31-40), com os desenhos aprovados pelo
// Pedro em Docs/Bestiario (sprites/ e gerador/mobs.js):
//  - Louva-a-deus de Jade: andar (2), foices recolhidas (1), corte (2),
//    salto (1), os olhos que brilham quando ele some, o corte em X do bote e
//    o risco do Corte Duplo;
//  - Vespa Esmeralda: voo (2, bater de asas) e mergulho (1);
//  - Tartaruga Negra da Montanha (guardiã do andar 40): andar (4), casco
//    fechado (1), erguer a frente (1), bote da serpente para trás e para a
//    frente (1 cada), pião (3), a pedra de jade do pisão e a lasca do pião;
//  - materiais: Foice de Louva-a-deus, Asa de Vespa Esmeralda e Placa do
//    Casco Negro.
// Usa a mesma tela com y para baixo (Desenho) do ArteInimigosFaixa3.
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static void CriarFaixa4(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, Dictionary<string, ItemData> materiais)
    {
        // Louva-a-deus de Jade (sozinho, andares 31-39).
        var dl = LouvaTela(PoseLouva.Andar, 0);
        float plX = (15f + LouvaOX) / dl.W, plY = (dl.H - (38f + LouvaOY)) / dl.H;
        var louva = Montar("LouvaDeus", camada, material, ordem, 0.4f, 0.3f, 4f, 180, out SpriteRenderer srL, Vector3.zero);
        CaixaDeAcerto(srL, new Vector2(1.7f, 1.9f), new Vector2(0.1f, 1f));
        var cl = louva.AddComponent<InimigoLouvaDeus>();
        cl.visual = srL;
        cl.andando = Quadros("LouvaDeus", "andar", 2, f => LouvaTela(PoseLouva.Andar, f).ParaTela(), plX, plY);
        cl.recolhido = Quadros("LouvaDeus", "recolher", 1, f => LouvaTela(PoseLouva.Recolher, f).ParaTela(), plX, plY);
        cl.cortando = Quadros("LouvaDeus", "corte", 2, f => LouvaTela(PoseLouva.Corte, f).ParaTela(), plX, plY);
        cl.saltando = Quadros("LouvaDeus", "salto", 1, f => LouvaTela(PoseLouva.Salto, f).ParaTela(), plX, plY);
        cl.olhos = Salvar("LouvaDeus", "olhos", OlhosLouva().ParaTela(), plX, plY);
        cl.corteX = Salvar("LouvaDeus", "corte_x", CorteEmX().ParaTela(), 0.5f, 0.1f);
        cl.risco = Salvar("LouvaDeus", "risco", RiscoFoice().ParaTela(), 0.5f, 0.5f);
        cl.dano = 14; cl.raioDeteccao = 7.5f; cl.resistenciaRecuo = 0.5f;
        cl.nucleo = nucleo; cl.chanceNucleo = 0.3f; cl.cristal = cristal; cl.chanceCristal = 0.01f;
        cl.extra = materiais["LouvaDeus"]; cl.chanceExtra = 0.55f;
        srL.sprite = cl.andando[0];
        SalvarPrefab(louva);

        // Vespa Esmeralda (bando, andares 31-39).
        var dv = VespaTela(false, 0);
        float pvX = (10f + VespaOX) / dv.W, pvY = (dv.H - (20f + VespaOY)) / dv.H;
        var vespa = Montar("Vespa", camada, material, ordem, 0.3f, 0.25f, 0.8f, 55, out SpriteRenderer srV, Vector3.zero);
        CaixaDeAcerto(srV, new Vector2(1.2f, 1f), new Vector2(0.1f, 0.75f));
        var cv = vespa.AddComponent<InimigoVespa>();
        cv.visual = srV;
        cv.voando = Quadros("Vespa", "voo", 2, f => VespaTela(false, f).ParaTela(), pvX, pvY);
        cv.mergulhando = Quadros("Vespa", "mergulho", 1, f => VespaTela(true, f).ParaTela(), pvX, pvY);
        cv.dano = 7; cv.raioDeteccao = 7f;
        cv.nucleo = nucleo; cv.chanceNucleo = 0.1f; cv.cristal = cristal; cv.chanceCristal = 0.004f;
        cv.extra = materiais["Vespa"]; cv.chanceExtra = 0.45f;
        srV.sprite = cv.voando[0];
        SalvarPrefab(vespa);

        // Tartaruga Negra da Montanha (guardiã do andar 40).
        var dt = TartarugaTela(PoseTartaruga.Andar, 0, 0);
        float ptX = (32f + TartOX) / dt.W, ptY = (dt.H - (52f + TartOY)) / dt.H;
        var tart = Montar("Tartaruga", camada, material, ordem, 1.2f, 0.6f, 40f, 1300, out SpriteRenderer srT, Vector3.zero);
        CaixaDeAcerto(srT, new Vector2(3.4f, 2.4f), new Vector2(0f, 1.2f));
        var ct = tart.AddComponent<InimigoTartaruga>();
        ct.visual = srT;
        ct.andando = Quadros("Tartaruga", "andar", 4, f => TartarugaTela(PoseTartaruga.Andar, f, 0).ParaTela(), ptX, ptY);
        ct.fechada = Quadros("Tartaruga", "casco", 1, f => TartarugaTela(PoseTartaruga.Casco, f, 0).ParaTela(), ptX, ptY);
        ct.erguida = Quadros("Tartaruga", "erguer", 1, f => TartarugaTela(PoseTartaruga.Erguer, f, 0).ParaTela(), ptX, ptY);
        ct.boteTras = Quadros("Tartaruga", "bote_tras", 1, f => TartarugaTela(PoseTartaruga.BoteTras, f, 0).ParaTela(), ptX, ptY);
        ct.boteFrente = Quadros("Tartaruga", "bote_frente", 1, f => TartarugaTela(PoseTartaruga.BoteFrente, f, 0).ParaTela(), ptX, ptY);
        ct.piao = Quadros("Tartaruga", "piao", 3, f => TartarugaTela(PoseTartaruga.Piao, f, (f - 1) * 5).ParaTela(), ptX, ptY);
        ct.pedraJade = Salvar("Tartaruga", "pedra_jade", PedraJade().ParaTela(), 0.5f, 1f / 16f);
        ct.lascaJade = Salvar("Tartaruga", "lasca_jade", LascaJade().ParaTela(), 0.5f, 0.5f);
        ct.dano = 17; ct.raioDeteccao = 11f; ct.resistenciaRecuo = 0.97f;
        ct.nucleo = nucleoMaior; ct.chanceNucleo = 1f; ct.cristal = cristalMaior; ct.chanceCristal = 0.08f;
        ct.extra = materiais["Tartaruga"]; ct.chanceExtra = 1f;
        srT.sprite = ct.andando[0];
        SalvarPrefab(tart);
    }

    // ------------------------------------------------------------------
    // Louva-a-deus de Jade (34x40 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseLouva { Andar, Recolher, Corte, Salto }

    private const int LouvaOX = 4, LouvaOY = 4;
    private static readonly Color32 OlhoLouva = C(255, 240, 120);

    private static Desenho LouvaTela(PoseLouva pose, int f)
    {
        var d = new Desenho(44, 46, LouvaOX, LouvaOY);
        Color32 VD = C(96, 200, 112), E = Dk(VD, 0.7f), ASA = C(180, 238, 196), DENTE = C(235, 255, 235);
        int bob = pose == PoseLouva.Andar && f == 1 ? -1 : pose == PoseLouva.Recolher ? 1 : 0;

        // Pernas finas com o joelho para cima (as 4 do desenho).
        int[][] pernas = { new[] { 12, 27, 8, 37 }, new[] { 14, 27, 13, 37 }, new[] { 16, 26, 19, 37 }, new[] { 17, 26, 25, 37 } };
        for (int i = 0; i < 4; i++)
        {
            float a = pernas[i][0], b = pernas[i][1] + bob, pc = pernas[i][2], e = pernas[i][3];
            float dx = 0f, dy = 0f;
            if (pose == PoseLouva.Andar) { bool levanta = i % 2 == f; dx = levanta ? 1.5f : -1f; dy = levanta ? -1.5f : 0f; }
            if (pose == PoseLouva.Salto) { dx = (16f - pc) * 0.45f; dy = -5f; }
            if (pose == PoseLouva.Corte) { dx = i >= 2 ? 1.5f : -0.5f; }
            float jx = (a + pc + dx) / 2f + (i < 2 ? -1f : 1f), jy = b - 3f + dy * 0.5f;
            d.Lin(a, b, jx, jy, E);
            d.Lin(jx, jy, pc + dx, e + dy, E);
        }

        d.OY += bob;
        // Abdômen comprido e a asa dobrada por cima (aberta no salto).
        if (pose == PoseLouva.Salto)
        {
            d.Tubo(new float[] { 16, 26, 9, 27, 2, 25 }, 3.6f, 2f, VD);
            d.Poly(new float[] { 16, 23, 6, 13, 2, 16, 15, 26 }, ASA);
        }
        else
        {
            d.Tubo(new float[] { 16, 26, 9, 29, 2, 31 }, 3.6f, 2f, VD);
            d.Poly(new float[] { 16, 23, 3, 27, 2, 30, 15, 27 }, ASA);
        }
        // Tórax em pé, cabeça triangular, olhos e antenas.
        d.Tubo(new float[] { 16, 26, 18, 18, 19, 12 }, 1.8f, 1.6f, VD);
        d.Peca(() => d.Poly(new float[] { 15, 8, 25, 9, 20, 14 }, VD), 0.7f);
        d.Set(15, 8, OlhoLouva); d.Set(24, 9, OlhoLouva); d.Set(16, 9, C(60, 40, 10));
        d.Lin(18, 8, 14, 1, Lt(VD, 1.2f)); d.Lin(21, 8, 26, 1, Lt(VD, 1.2f));

        // Foice: braço do ombro ao cotovelo e a lâmina dentada.
        Vector2 ombro = V(19, 14), cot, ponta;
        switch (pose)
        {
            case PoseLouva.Recolher: cot = V(22, 6); ponta = V(15, 1); break;            // dobrada para trás (o aviso)
            case PoseLouva.Corte: cot = f == 0 ? V(27, 14) : V(28, 17); ponta = f == 0 ? V(34, 20) : V(33, 26); break;
            case PoseLouva.Salto: cot = V(27, 12); ponta = V(34, 15); break;
            default: cot = V(25, 20); ponta = V(23, 11); break;                           // rezando (o desenho aprovado)
        }
        d.Peca(() =>
        {
            d.Lin(ombro.x, ombro.y, cot.x, cot.y, Lt(VD, 1.15f), 2);
            d.Lin(cot.x, cot.y, ponta.x, ponta.y, Lt(VD, 1.15f), 2);
        }, 0.7f);
        Vector2 dir = (ponta - cot).normalized, lado = new Vector2(dir.y, -dir.x);
        foreach (float t in new[] { 0.22f, 0.56f, 0.89f })
        {
            Vector2 p = cot + (ponta - cot) * t + lado;
            d.Set(p.x, p.y, DENTE);
        }
        d.OY -= bob;

        d.Contorno();
        d.Sombra(15, 38, pose == PoseLouva.Salto ? 7 : 10, 2);
        if (pose == PoseLouva.Corte && f == 1)
        {
            // Rastro da foice à frente.
            d.Lin(30, 9, 37, 17, C(220, 255, 225, 170));
            d.Lin(31, 11, 37, 21, C(220, 255, 225, 120));
        }
        return d;
    }

    // Só os olhos acesos, na mesma tela e pivô do corpo: aparecem quando ele
    // fica quase invisível (Bote das Foices).
    private static Desenho OlhosLouva()
    {
        var d = new Desenho(44, 46, LouvaOX, LouvaOY);
        d.Set(15, 8, C(255, 250, 200)); d.Set(24, 9, C(255, 250, 200));
        d.Set(14, 8, OlhoLouva); d.Set(25, 9, OlhoLouva);
        d.Brilho(15.5f, 8.5f, 3.5f, OlhoLouva, 150);
        d.Brilho(24.5f, 9.5f, 3.5f, OlhoLouva, 150);
        return d;
    }

    // Corte em X que fica no chão onde o bote cai.
    private static Desenho CorteEmX()
    {
        var d = new Desenho(22, 22, 0, 0);
        Color32 claro = C(225, 255, 230, 235), branco = C(255, 255, 255, 250);
        d.Lin(3, 3, 18, 18, claro, 2); d.Lin(18, 3, 3, 18, claro, 2);
        d.Lin(4, 4, 17, 17, branco); d.Lin(17, 4, 4, 17, branco);
        d.Brilho(10.5f, 10.5f, 10, C(150, 255, 170), 60);
        return d;
    }

    // Risco curvo de cada golpe do Corte Duplo.
    private static Desenho RiscoFoice()
    {
        var d = new Desenho(20, 12, 0, 0);
        d.Ell(10, 6, 9, 5, C(225, 255, 230, 230), true);
        d.Apagar(10, 8.5f, 8, 4.2f);
        d.Ell(10, 3.2f, 5, 1.2f, C(255, 255, 255, 240), true);
        d.Brilho(10, 5, 9, C(150, 255, 170), 50);
        return d;
    }

    // ------------------------------------------------------------------
    // Vespa Esmeralda (24x22 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private const int VespaOX = 2, VespaOY = 2;

    private static Desenho VespaTela(bool mergulho, int f)
    {
        var d = new Desenho(28, 26, VespaOX, VespaOY);
        Color32 VD = C(45, 170, 112), PR = C(22, 50, 38);

        // Asas atrás do corpo (baixas no 2º quadro do bater de asas).
        if (!mergulho && f == 1)
        {
            d.Ell(11, 6.5f, 4.5f, 1.6f, C(215, 245, 238)); d.Ell(15, 7, 3.5f, 1.4f, C(195, 235, 225));
        }
        else
        {
            d.Ell(11, 4, 4.5f, 2.5f, C(215, 245, 238)); d.Ell(15, 5, 3.5f, 2f, C(195, 235, 225));
        }
        if (mergulho)
        {
            // Abdômen dobrado para baixo, com o ferrão apontado à frente.
            d.Tubo(new float[] { 8, 10, 7, 14, 10, 17 }, 3.4f, 1.2f, VD);
            d.LinM(5, 12, 10, 12, PR); d.LinM(6, 14.5f, 10, 15, PR);
            d.Set(11, 18, C(240, 230, 120));
        }
        else
        {
            d.Tubo(new float[] { 8, 10, 4, 12, 1, 14 }, 3.4f, 1.2f, VD);
            foreach (float x in new[] { 3f, 5f }) d.LinM(x, 9, x - 1, 15, PR);
            d.Set(0, 15, C(240, 230, 120));
        }
        d.Ell(11, 10, 3.6f, 3.2f, Lt(VD, 1.05f));
        d.Ell(16, 10, 2.8f, 2.8f, VD);
        d.Set(17, 9, C(255, 70, 60));
        if (mergulho) { d.Lin(10, 13, 11, 15, PR); d.Lin(12, 13, 14, 15, PR); }
        else { d.Lin(10, 13, 9, 16, PR); d.Lin(12, 13, 13, 16, PR); }
        d.Lin(16, 7, 19, 4, PR);

        d.Contorno();
        d.Sombra(10, 20, 6, 1.5f);
        return d;
    }

    // ------------------------------------------------------------------
    // Tartaruga Negra da Montanha (68x56 no desenho aprovado), com a serpente
    // da cauda. Olha para a direita. "giro" desloca os veios do casco nos
    // quadros do pião (parece que gira).
    // ------------------------------------------------------------------

    private enum PoseTartaruga { Andar, Casco, Erguer, BoteTras, BoteFrente, Piao }

    private const int TartOX = 16, TartOY = 4;

    private static Desenho TartarugaTela(PoseTartaruga pose, int f, int giro)
    {
        var d = new Desenho(96, 62, TartOX, TartOY);
        Color32 CASCO = C(48, 54, 66), PELE = C(78, 86, 92), JAD = C(90, 225, 185);
        Color32 COBRA = C(45, 100, 78), CCOBRA = C(55, 115, 88);
        bool fechada = pose == PoseTartaruga.Casco || pose == PoseTartaruga.Piao;

        // Passo: par A = frente de perto + trás de longe, par B = trás de perto + frente de longe.
        int bob = 0, cascoY = 0, cabecaY = 0;
        float aX = 0, aY = 0, bX = 0, bY = 0, frenteY = 0;
        switch (pose)
        {
            case PoseTartaruga.Andar:
                bob = f % 2 == 1 ? -1 : 0;
                if (f == 0) { aX = 2; bX = -2; }
                if (f == 1) { aY = -2; }
                if (f == 2) { aX = -2; bX = 2; }
                if (f == 3) { bY = -2; }
                break;
            case PoseTartaruga.Erguer:
                frenteY = -2;   // o resto é a inclinação do corpo inteiro (InclinarFrente)
                break;
            case PoseTartaruga.Casco:
            case PoseTartaruga.Piao:
                cascoY = 5;   // sem as patas, o casco assenta no chão
                break;
        }

        if (!fechada)
        {
            // Patas do lado de longe (mais escuras).
            d.Poly(PernaQueAnda(new float[] { 16, 36, 23, 36, 24, 50, 15, 50 }, 36, 50, 0, bob, aX, aY), Dk(PELE, 0.75f));
            d.Poly(PernaQueAnda(new float[] { 44, 36, 51, 36, 52, 50, 43, 50 }, 36, 50, 0, bob + frenteY * 0.4f, bX, bY + frenteY), Dk(PELE, 0.75f));
            // Pescoço e cabeça.
            d.OY += bob + cabecaY;
            d.Tubo(new float[] { 48, 33, 54, 31, 58, 31 }, 4f, 4f, PELE);
            d.Ell(60, 32, 6, 5, PELE);
            d.OY -= bob + cabecaY;
        }

        // Casco: aba de baixo, a cúpula e os veios de jade.
        d.OY += bob + cascoY;
        d.Ell(32, 37, 23, 7, Dk(CASCO, 1.25f));
        d.Ell(32, 28, 22, 14, CASCO);
        Color32 veio = fechada ? Lt(JAD, 1.15f) : JAD;
        float[][] veios =
        {
            new float[] { 20, 20, 28, 16 }, new float[] { 28, 16, 36, 20 }, new float[] { 36, 20, 44, 17 },
            new float[] { 28, 16, 28, 26 }, new float[] { 20, 20, 18, 30 }, new float[] { 36, 20, 38, 30 },
            new float[] { 28, 26, 38, 30 }, new float[] { 18, 30, 28, 26 }, new float[] { 44, 17, 48, 28 },
        };
        foreach (float[] l in veios) d.LinM(l[0] + giro, l[1], l[2] + giro, l[3], veio);
        d.OY -= bob + cascoY;

        if (!fechada)
        {
            // Patas de perto.
            float[] tras = PernaQueAnda(new float[] { 22, 37, 29, 37, 30, 51, 21, 51 }, 37, 51, 0, bob, bX, bY);
            float[] frente = PernaQueAnda(new float[] { 40, 37, 47, 37, 48, 51, 39, 51 }, 37, 51, 0, bob + frenteY * 0.4f, aX, aY + frenteY);
            d.Peca(() => d.Poly(tras, PELE), 0.6f);
            d.Peca(() => d.Poly(frente, PELE), 0.6f);
            // Olho e boca.
            d.OY += bob + cabecaY;
            d.Set(63, 30, C(255, 220, 80));
            d.Lin(62, 34, 65, 34, Dk(PELE, 0.5f));
            d.OY -= bob + cabecaY;
        }

        // A serpente da cauda: enrolada no casco, ou dando o bote.
        float[] cobra;
        Vector2 cabeca, olho, linguaDe = Vector2.zero, linguaAte = Vector2.zero;
        bool lingua = true;
        switch (pose)
        {
            case PoseTartaruga.BoteTras:
                cobra = new float[] { 10, 36, 6, 30, 1, 26, -5, 25, -9, 27 };
                cabeca = V(-11, 27); olho = V(-13, 26); linguaDe = V(-14, 28); linguaAte = V(-16, 29);
                break;
            case PoseTartaruga.BoteFrente:
                cobra = new float[] { 10, 36, 6, 28, 9, 18, 22, 7, 40, 4, 56, 8, 66, 18, 70, 26 };
                cabeca = V(72, 28); olho = V(74, 27); linguaDe = V(76, 30); linguaAte = V(79, 31);
                break;
            case PoseTartaruga.Casco:
            case PoseTartaruga.Piao:
                cobra = new float[] { 12, 37, 8, 30, 12, 22, 20, 17, 27, 17, 31, 19 };
                cabeca = V(33, 19); olho = V(35, 18); lingua = false;
                break;
            default:
                cobra = new float[] { 10, 36, 6, 28, 9, 18, 18, 11, 28, 10, 34, 14 };
                cabeca = V(36, 15); olho = V(38, 14); linguaDe = V(40, 16); linguaAte = V(43, 17);
                break;
        }
        int dyCobra = bob + (fechada ? cascoY : 0);
        d.OY += dyCobra;
        d.Peca(() => { d.Tubo(cobra, 3f, 2.6f, COBRA); d.Ell(cabeca.x, cabeca.y, 4.5f, 3.2f, CCOBRA); }, 0.6f);
        d.Set(olho.x, olho.y, C(255, 70, 50));
        if (lingua) d.Lin(linguaDe.x, linguaDe.y, linguaAte.x, linguaAte.y, C(220, 60, 60));
        d.OY -= dyCobra;

        if (pose == PoseTartaruga.Erguer) InclinarFrente(d, 18f, 0.15f);
        d.Contorno();
        d.Sombra(32, 52, fechada ? 25 : 27, 3);
        d.OY += bob + cascoY;
        d.Brilho(30, 22, fechada ? 17 : 14, JAD, fechada ? 55 : 28);
        d.OY -= bob + cascoY;
        if (pose == PoseTartaruga.Piao)
        {
            // Riscos de giro dos dois lados do casco.
            Color32 vento = C(200, 255, 235, 150);
            float y0 = 24 + cascoY + f * 3;
            d.Lin(5, y0, 9, y0 + 4, vento); d.Lin(56, y0 + 6, 60, y0 + 2, vento);
            d.Lin(4, y0 + 10, 8, y0 + 12, vento); d.Lin(57, y0 + 13, 61, y0 + 10, vento);
        }
        return d;
    }

    // Ergue a frente do bicho: cada coluna à direita de xBase sobe em
    // proporção à distância (as patas de trás ficam no chão). Antes do contorno.
    private static void InclinarFrente(Desenho d, float xBase, float fator)
    {
        var novo = new Color32[d.W * d.H];
        for (int y = 0; y < d.H; y++)
            for (int x = 0; x < d.W; x++)
            {
                Color32 c = d.P[y * d.W + x];
                if (c.a == 0) continue;
                int sobe = Mathf.Max(0, Mathf.RoundToInt((x - (xBase + d.OX)) * fator));
                if (y - sobe >= 0) novo[(y - sobe) * d.W + x] = c;
            }
        d.P = novo;
    }

    // Pedra de jade que brota em volta do Pisão da Montanha.
    private static Desenho PedraJade()
    {
        var d = new Desenho(12, 16, 1, 1);
        Color32 J = C(70, 200, 160);
        d.Poly(new float[] { 0, 14, 3, 4, 5, 0, 7, 4, 10, 14 }, J);
        d.Lin(3, 12, 5, 2, C(200, 255, 235));
        d.Contorno();
        d.Brilho(5, 8, 6, C(120, 255, 210), 55);
        return d;
    }

    // Lasca de jade que o Casco Pião espalha.
    private static Desenho LascaJade()
    {
        var d = new Desenho(14, 8, 2, 1);
        d.Poly(new float[] { 0, 3, 6, 0.5f, 10, 3, 6, 5.5f }, C(80, 215, 170));
        d.Lin(1, 3, 9, 3, C(200, 255, 235));
        d.Contorno();
        return d;
    }

    // ------------------------------------------------------------------
    // Ícones dos materiais (16x16)
    // ------------------------------------------------------------------

    private static Tela IconeFoiceLouva()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 VD = C(96, 200, 112);
        d.Tubo(new float[] { 3, 13, 5, 8, 9, 4, 13, 3 }, 2.2f, 0.7f, Lt(VD, 1.1f));
        foreach (Vector2 p in new[] { V(6, 9), V(8, 6.5f), V(11, 5) }) d.Set(p.x, p.y + 1, C(235, 255, 235));
        d.Peca(() => d.Ell(3, 13.5f, 1.8f, 1.6f, Dk(VD, 0.7f)), 0.7f);
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconeAsaVespa()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 VD = C(45, 170, 112);
        d.Poly(new float[] { 2, 12, 5, 5, 11, 2, 14, 4, 9, 10 }, C(205, 240, 230));
        d.LinM(3, 11, 12, 3, Dk(C(205, 240, 230), 0.75f));
        d.LinM(6, 8, 10, 8, Dk(C(205, 240, 230), 0.8f));
        d.Peca(() => d.Ell(3, 12, 1.8f, 1.8f, VD), 0.7f);
        d.Set(10, 4, C(255, 255, 255));
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconePlacaCasco()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 J = C(90, 225, 185);
        d.Poly(new float[] { 4, 2, 12, 2, 15, 8, 12, 14, 4, 14, 1, 8 }, Lt(C(48, 54, 66), 1.15f));
        d.LinM(3, 6, 8, 8, J); d.LinM(8, 8, 13, 6, J); d.LinM(8, 8, 8, 13, J);
        d.Set(8, 8, C(200, 255, 235));
        d.Contorno();
        return d.ParaTela();
    }
}
#endif
