#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Quinta faixa da masmorra (andares 41-50, bioma de obsidiana), com os
// desenhos aprovados pelo Pedro em Docs/Bestiario (sprites/ e gerador/mobs.js):
//  - Salamandra de Lava: andar (2), boca acesa (1), corrida (2), a bola de
//    fogo e a brasa que fica no chão;
//  - Rato de Brasa: correr (2), salto da mordida (1) e piscando (1, antes de
//    estourar ao morrer);
//  - Taotie, a Fera Devoradora (chefe do andar 50): andar (4), mordida (1),
//    inspirar (1), a bola de lava, a poça de lava e a rocha de obsidiana que
//    ele devora na fúria;
//  - materiais: Escama de Salamandra, Cauda de Brasa e Chifre do Taotie.
// Usa a mesma tela com y para baixo (Desenho) do ArteInimigosFaixa3.
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static readonly Color32 Lava5 = C(255, 140, 40), Lava5b = C(255, 220, 110);

    private static void CriarFaixa5(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, Dictionary<string, ItemData> materiais)
    {
        // Salamandra de Lava (sozinha, andares 41-49).
        var ds = SalamandraTela(PoseSal.Andar, 0);
        float psX = (19f + SalOX) / ds.W, psY = (ds.H - (21f + SalOY)) / ds.H;
        var sal = Montar("Salamandra", camada, material, ordem, 0.4f, 0.2f, 3f, 170, out SpriteRenderer srS, Vector3.zero);
        CaixaDeAcerto(srS, new Vector2(2.3f, 0.9f), new Vector2(0.2f, 0.45f));
        var cs = sal.AddComponent<InimigoSalamandra>();
        cs.visual = srS;
        cs.andando = Quadros("Salamandra", "andar", 2, f => SalamandraTela(PoseSal.Andar, f).ParaTela(), psX, psY);
        cs.bocaAcesa = Quadros("Salamandra", "boca", 1, f => SalamandraTela(PoseSal.Boca, f).ParaTela(), psX, psY);
        cs.correndo = Quadros("Salamandra", "corrida", 2, f => SalamandraTela(PoseSal.Corrida, f).ParaTela(), psX, psY);
        cs.bolaFogo = Salvar("Salamandra", "bola_fogo", BolaDeFogo().ParaTela(), 0.5f, 0.5f);
        cs.brasa = Salvar("Salamandra", "brasa", BrasaNoChao().ParaTela(), 0.5f, 0.5f);
        cs.dano = 15; cs.raioDeteccao = 8f; cs.resistenciaRecuo = 0.4f;
        cs.nucleo = nucleo; cs.chanceNucleo = 0.3f; cs.cristal = cristal; cs.chanceCristal = 0.01f;
        cs.extra = materiais["Salamandra"]; cs.chanceExtra = 0.55f;
        srS.sprite = cs.andando[0];
        SalvarPrefab(sal);

        // Rato de Brasa (bando, andares 41-49).
        var dr = RatoTela(PoseRato.Correr, 0);
        float prX = (11f + RatoOX) / dr.W, prY = (dr.H - (16f + RatoOY)) / dr.H;
        var rato = Montar("RatoBrasa", camada, material, ordem, 0.25f, 0.15f, 0.6f, 50, out SpriteRenderer srR, Vector3.zero);
        CaixaDeAcerto(srR, new Vector2(1.3f, 0.7f), new Vector2(0.1f, 0.4f));
        var cr = rato.AddComponent<InimigoRatoBrasa>();
        cr.visual = srR;
        cr.correndo = Quadros("RatoBrasa", "correr", 2, f => RatoTela(PoseRato.Correr, f).ParaTela(), prX, prY);
        cr.saltando = Quadros("RatoBrasa", "salto", 1, f => RatoTela(PoseRato.Salto, f).ParaTela(), prX, prY);
        cr.piscando = Quadros("RatoBrasa", "piscando", 1, f => RatoTela(PoseRato.Piscando, f).ParaTela(), prX, prY);
        cr.brasa = cs.brasa;
        cr.faisca = Salvar("RatoBrasa", "faisca", Faisca().ParaTela(), 0.5f, 0.5f);
        cr.dano = 7; cr.raioDeteccao = 7.5f;
        cr.nucleo = nucleo; cr.chanceNucleo = 0.1f; cr.cristal = cristal; cr.chanceCristal = 0.004f;
        cr.extra = materiais["RatoBrasa"]; cr.chanceExtra = 0.45f;
        srR.sprite = cr.correndo[0];
        SalvarPrefab(rato);

        // Taotie, a Fera Devoradora (chefe do andar 50).
        var dt = TaotieTela(PoseTaotie.Andar, 0);
        float ptX = (34f + TaoOX) / dt.W, ptY = (dt.H - (52f + TaoOY)) / dt.H;
        var tao = Montar("Taotie", camada, material, ordem, 1.2f, 0.6f, 40f, 1300, out SpriteRenderer srT, Vector3.zero);
        CaixaDeAcerto(srT, new Vector2(4f, 2.6f), new Vector2(0.2f, 1.4f));
        var ct = tao.AddComponent<InimigoTaotie>();
        ct.visual = srT;
        ct.andando = Quadros("Taotie", "andar", 4, f => TaotieTela(PoseTaotie.Andar, f).ParaTela(), ptX, ptY);
        ct.mordendo = Quadros("Taotie", "mordida", 1, f => TaotieTela(PoseTaotie.Mordida, f).ParaTela(), ptX, ptY);
        ct.inspirando = Quadros("Taotie", "inspirar", 1, f => TaotieTela(PoseTaotie.Inspirar, f).ParaTela(), ptX, ptY);
        ct.bolaLava = Salvar("Taotie", "bola_lava", BolaDeLava().ParaTela(), 0.5f, 0.5f);
        ct.pocaLava = Salvar("Taotie", "poca_lava", PocaDeLava().ParaTela(), 0.5f, 0.5f);
        ct.rocha = Salvar("Taotie", "rocha", RochaObsidiana().ParaTela(), 0.5f, 1f / 16f);
        ct.dano = 18; ct.raioDeteccao = 11f; ct.resistenciaRecuo = 0.97f;
        ct.nucleo = nucleoMaior; ct.chanceNucleo = 1f; ct.cristal = cristalMaior; ct.chanceCristal = 0.08f;
        ct.extra = materiais["Taotie"]; ct.chanceExtra = 1f;
        srT.sprite = ct.andando[0];
        SalvarPrefab(tao);
    }

    // ------------------------------------------------------------------
    // Salamandra de Lava (40x24 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseSal { Andar, Boca, Corrida }

    private const int SalOX = 4, SalOY = 4;

    private static Desenho SalamandraTela(PoseSal pose, int f)
    {
        var d = new Desenho(48, 30, SalOX, SalOY);
        Color32 B = C(64, 44, 46);
        bool corre = pose == PoseSal.Corrida;
        // Passo: par A = frente de longe + trás de perto; par B = o contrário.
        float pA = pose == PoseSal.Boca ? 0f : (f == 0 ? 1.5f : -1.5f) * (corre ? 1.6f : 1f), pB = -pA;
        int bob = corre ? 1 : 0;           // correndo, fica rente ao chão
        int cab = pose == PoseSal.Boca ? -1 : bob;   // de boca acesa ergue a cabeça
        float rabo = pose == PoseSal.Andar ? f : corre ? 2 : 0;

        // Patas do lado de longe.
        d.Lin(13, 17 + bob, 10 + pB, 21, Dk(B, 0.8f), 2);
        d.Lin(25, 17 + bob, 27 + pA, 21, Dk(B, 0.8f), 2);
        // Cauda, corpo e cabeça.
        if (corre) d.Tubo(new float[] { 9, 15 + bob, 4, 15 + bob, -1, 14 + bob }, 3f, 1f, B);
        else d.Tubo(new float[] { 9, 15, 4, 14 + rabo * 0.5f, 1, 10 + rabo }, 3f, 1f, B);
        d.Ell(19, 14 + bob, 11, 4.5f, B);
        d.Ell(32, 13 + cab, 5.5f, 4, B);
        // Patas de perto.
        d.Lin(16, 17 + bob, 14 + pA, 21, B, 2);
        d.Lin(27, 17 + bob, 30 + pB, 21, B, 2);

        // Manchas de lava nas costas (mais acesas quando ela corre ou cospe).
        Color32 m1 = pose == PoseSal.Andar ? Lava5 : Lava5b;
        foreach (Vector2 p in new[] { V(12, 12), V(16, 11), V(20, 12), V(24, 11), V(28, 12), V(7, 13), V(4, 12) })
        {
            float y = p.y + (corre || p.x > 8 ? bob : 0);
            d.Set(p.x, y, m1); d.Set(p.x + 1, y, Lava5b);
        }

        // Olho e boca.
        d.Set(34, 11 + cab, C(255, 230, 60));
        if (pose == PoseSal.Boca)
        {
            // Boca aberta com fogo dentro e a garganta acesa.
            d.Poly(new float[] { 33, 14 + cab, 38, 13 + cab, 38.5f, 16.5f + cab, 34, 16 + cab }, C(90, 20, 16));
            d.Ell(36.5f, 15 + cab, 1.6f, 1.1f, Lava5b, true);
            d.Ell(29.5f, 15.5f + cab, 2.5f, 1.4f, Lava5, true);
        }
        else d.Lin(34, 15 + cab, 37, 14 + cab, C(255, 120, 40));

        d.Contorno();
        d.Sombra(19, 21, 14, 2);
        foreach (float x in new[] { 14f, 22f, 30f }) d.Brilho(x, 11 + bob, 5, Lava5, corre ? 70 : 45);
        if (pose == PoseSal.Boca)
        {
            d.Brilho(37, 15 + cab, 6, Lava5, 110);
            d.Brilho(30, 16 + cab, 4, Lava5, 80);
        }
        if (corre)
        {
            // Fagulhas que ficam para trás.
            d.Set(-2, 12 + f, Lava5b); d.Set(1, 9 + f, Lava5); d.Set(-3, 16 - f, Lava5);
        }
        return d;
    }

    // Bola de fogo que a salamandra cospe.
    private static Desenho BolaDeFogo()
    {
        var d = new Desenho(14, 14, 0, 0);
        d.Ell(7, 7, 4, 4, Lava5);
        d.Ell(6, 6, 2, 2, Lava5b, true);
        d.Set(5.5f, 5.5f, C(255, 250, 220));
        d.Contorno();
        d.Brilho(7, 7, 7, Lava5, 100);
        return d;
    }

    // Brasa que fica no chão (bola de fogo, rastro da corrida, estouro do rato).
    private static Desenho BrasaNoChao()
    {
        var d = new Desenho(20, 12, 0, 0);
        d.Ell(10, 6, 9, 4.5f, C(80, 26, 20, 220), true);
        d.Ell(10, 6, 6.5f, 3f, C(150, 46, 22, 235), true);
        foreach (Vector2 p in new[] { V(6, 5), V(9, 7), V(12, 4), V(14, 6), V(8, 3), V(11, 8), V(5, 7) })
            d.Set(p.x, p.y, Lava5);
        foreach (Vector2 p in new[] { V(10, 6), V(13, 5), V(7, 6) }) d.Set(p.x, p.y, Lava5b);
        d.Brilho(10, 6, 10, Lava5, 40);
        return d;
    }

    // ------------------------------------------------------------------
    // Rato de Brasa (24x18 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseRato { Correr, Salto, Piscando }

    private const int RatoOX = 6, RatoOY = 3;

    private static Desenho RatoTela(PoseRato pose, int f)
    {
        var d = new Desenho(34, 22, RatoOX, RatoOY);
        Color32 B = pose == PoseRato.Piscando ? C(200, 120, 90) : C(92, 72, 68);
        bool salto = pose == PoseRato.Salto;
        int bob = pose == PoseRato.Correr && f == 1 ? -1 : salto ? -2 : 0;

        d.OY += bob;
        // Cauda (esticada para trás no salto).
        if (salto) d.Tubo(new float[] { 4, 12, 0, 11, -3, 9 }, 1.2f, 1f, C(150, 90, 70));
        else d.Tubo(new float[] { 4, 12, 1, 9 + f, 1, 5 + f }, 1.2f, 1f, C(150, 90, 70));
        // Corpo (mais comprido no salto), cabeça, focinho e orelha.
        d.Ell(salto ? 11 : 10, 11, salto ? 8 : 7, salto ? 4 : 4.5f, B);
        d.Ell(17 + (salto ? 1 : 0), 11, 4, 3.4f, B);
        float fx = salto ? 1 : 0;
        if (salto)
        {
            // Boca aberta na mordida.
            d.Poly(new float[] { 20, 9.5f, 24, 10, 20, 11.5f }, B);
            d.Poly(new float[] { 20, 12, 23.5f, 13.5f, 20, 13.5f }, Dk(B, 0.85f));
            d.Set(22, 11.5f, C(242, 236, 214));
        }
        else d.Poly(new float[] { 19, 10, 23, 12, 19, 13 }, B);
        d.Ell(14 + fx, 7, 2, 2, C(205, 120, 110));
        // Patas: correndo alternam; no salto esticam para frente e para trás.
        if (salto)
        {
            d.Lin(7, 14, 4, 16, Dk(B, 0.7f)); d.Lin(16, 14, 19, 16, Dk(B, 0.7f));
        }
        else
        {
            float a = f == 0 ? 1 : -1;
            d.Lin(8, 15, 8 - a, 16, Dk(B, 0.7f)); d.Lin(14, 15, 15 + a, 16, Dk(B, 0.7f));
        }
        // Brasas nas costas e na ponta da cauda, olho vermelho.
        Color32 brasa = pose == PoseRato.Piscando ? Lava5b : Lava5;
        foreach (Vector2 p in new[] { V(7, 7), V(10, 7), V(12, 8) }) d.Set(p.x, p.y, brasa);
        Vector2 ponta = salto ? V(-4, 9) : V(1, 4 + f);
        d.Set(ponta.x, ponta.y, Lava5b); d.Set(ponta.x - 1, ponta.y + 1, Lava5);
        d.Set(19 + fx, 10, C(255, 60, 40));
        d.OY -= bob;

        d.Contorno();
        d.Sombra(11, 16, salto ? 6 : 8, 1.5f);
        d.OY += bob;
        d.Brilho(ponta.x, ponta.y, 4, Lava5, 70);
        if (pose == PoseRato.Piscando) d.Brilho(11, 10, 11, Lava5, 90);
        d.OY -= bob;
        return d;
    }

    // Faísca do estouro do rato.
    private static Desenho Faisca()
    {
        var d = new Desenho(8, 8, 0, 0);
        d.Lin(1, 4, 6, 4, Lava5);
        d.Set(5, 4, Lava5b); d.Set(6, 4, C(255, 250, 220));
        d.Brilho(5, 4.5f, 4, Lava5, 90);
        return d;
    }

    // ------------------------------------------------------------------
    // Taotie, a Fera Devoradora (72x58 no desenho aprovado): fera de
    // obsidiana dos vasos de bronze. Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseTaotie { Andar, Mordida, Inspirar }

    private const int TaoOX = 6, TaoOY = 6;

    private static Desenho TaotieTela(PoseTaotie pose, int f)
    {
        var d = new Desenho(88, 66, TaoOX, TaoOY);
        Color32 O = C(62, 56, 80), OE = Dk(O, 0.76f), BR = C(186, 142, 76), BRE = Dk(BR, 0.7f);
        Color32 LAVA = C(255, 130, 45), LAVA2 = C(255, 215, 110), DENTE = C(242, 236, 214);
        bool morde = pose == PoseTaotie.Mordida, inspira = pose == PoseTaotie.Inspirar;

        // Passo: par A = frente de perto + trás de longe; par B = o contrário.
        int bob = 0;
        float aX = 0, aY = 0, bX = 0, bY = 0;
        if (pose == PoseTaotie.Andar)
        {
            bob = f % 2 == 1 ? -1 : 0;
            if (f == 0) { aX = 2; bX = -2; }
            if (f == 1) { aY = -2; }
            if (f == 2) { aX = -2; bX = 2; }
            if (f == 3) { bY = -2; }
        }
        if (morde) { aX = 2; bX = -1.5f; }

        // Patas do lado de longe.
        d.Poly(PernaQueAnda(new float[] { 15, 37, 22, 37, 23, 44, 21, 50, 14, 50 }, 37, 50, 0, bob, aX, aY), OE);
        d.Poly(PernaQueAnda(new float[] { 40, 39, 47, 39, 47, 50, 40, 50 }, 39, 50, 0, bob, bX, bY), OE);

        d.OY += bob;
        // Cauda grossa com tufo de fogo (o fogo muda a cada passo).
        d.Tubo(new float[] { 12, 31, 6, 28, 4, 22 }, 3f, 2f, O);
        float chama = f % 2 == 1 ? -1 : 0;
        d.Poly(new float[] { 1, 22, 3, 13 + chama, 5, 18, 7, 12 - chama, 8, 22 }, LAVA);
        d.Poly(new float[] { 3, 22, 5, 16 + chama, 7, 22 }, LAVA2);

        // Corpo pesado e corcunda (o peito estufa ao inspirar).
        float peito = inspira ? 1.5f : 0f;
        d.Ell(28, 33, 17, 11 + peito * 0.5f, O);
        d.Ell(37, 27 - peito * 0.5f, 10 + peito, 8.5f + peito, O);
        foreach (Vector2 p in new[] { V(22, 22), V(27, 20), V(32, 19), V(37, 18.5f), V(42, 19.5f) })
        {
            // Cravos de bronze.
            float y = p.y - (inspira && p.x > 30 ? peito : 0);
            d.Ell(p.x, y, 1.8f, 1.8f, BR);
            d.Set(p.x - 0.5f, y - 0.5f, Lt(BR, 1.3f));
        }
        d.Peca(() => d.Ell(18, 30, 6.5f, 6, BRE), 0.6f); Espiral(d, 15, 27, Lt(BR, 1.15f));   // placa da anca
        d.Peca(() => d.Ell(33, 30, 6.5f, 6, BRE), 0.6f); Espiral(d, 30, 27, Lt(BR, 1.15f));   // placa do flanco
        Color32 racha = inspira ? LAVA2 : LAVA;
        float[][] rachas = { new float[] { 14, 40, 20, 42 }, new float[] { 20, 42, 27, 41 }, new float[] { 27, 41, 33, 43 },
                             new float[] { 33, 43, 40, 41 }, new float[] { 24, 37, 27, 41 } };
        foreach (float[] l in rachas) d.LinM(l[0], l[1], l[2], l[3], racha);
        d.OY -= bob;

        // Patas do lado de perto, com garras de bronze.
        float[] tras = PernaQueAnda(new float[] { 19, 38, 27, 38, 28, 44, 26, 51, 18, 51 }, 38, 51, 0, bob, bX, bY);
        float[] frente = PernaQueAnda(new float[] { 44, 38, 51, 38, 52, 51, 44, 51 }, 38, 51, 0, bob, aX, aY);
        d.Peca(() => { d.Poly(tras, O); d.Poly(frente, O); });
        float[] garras = { 18 + bX, 51 + bY, 44 + aX, 51 + aY };
        for (int g = 0; g < 2; g++)
            for (int k = 0; k < 3; k++)
            {
                d.Set(garras[g * 2] + 1 + k * 3, garras[g * 2 + 1], BR);
                d.Set(garras[g * 2] + 1 + k * 3, garras[g * 2 + 1] + 1, BRE);
            }

        // A cabeça: na mordida avança e desce; ao inspirar sobe um pouco.
        int hx = morde ? 3 : 0, hy = morde ? 2 : inspira ? -2 : 0;
        d.OX += hx; d.OY += bob + hy;
        // Chifre de longe.
        d.Tubo(new float[] { 52, 17, 49, 11, 51, 6, 56, 6, 57, 10 }, 2.6f, 1.5f, BRE);
        // Cabeçorra e focinho.
        d.Peca(() => { d.Ell(55, 27, 11, 10, O); d.Ell(63, 29, 5.5f, 4.5f, Lt(O, 1.12f)); }, 0.55f);
        d.Set(66, 27, C(25, 20, 30)); d.Set(64, 27, C(25, 20, 30));
        // Olhos saltados com aro de bronze.
        d.Ell(52, 22, 3.6f, 3.4f, BR); d.Ell(52, 22, 2.6f, 2.4f, LAVA2, true); d.Lin(52, 20.5f, 52, 23.5f, C(110, 20, 10));
        d.Ell(59, 22.5f, 3.2f, 3, BRE); d.Ell(59, 22.5f, 2.2f, 2, LAVA2, true); d.Lin(59, 21.5f, 59, 23.5f, C(110, 20, 10));
        d.Lin(47, 18, 55, 17, Dk(O, 0.45f), 2); d.Lin(57, 18, 62, 19, Dk(O, 0.45f));   // sobrancelha pesada

        // Bocarra: a mandíbula de baixo abre mais na mordida e ao inspirar.
        float abre = morde ? 3f : inspira ? 4f : 0f;
        d.Poly(new float[] { 50, 33, 68, 32, 67, 43 + abre, 52, 39 + abre }, C(64, 12, 18));
        d.Ell(54, 35 + abre * 0.4f, 3.2f, 2.2f, LAVA, true); d.Ell(53.5f, 35 + abre * 0.4f, 1.6f, 1.1f, LAVA2, true);
        d.Ell(60, 41 + abre, 5.5f, 1.8f, C(168, 58, 70)); d.Lin(57, 41 + abre, 63, 41 + abre, C(130, 40, 52));
        d.Peca(() => d.Poly(new float[] { 49, 37 + abre, 53, 40 + abre, 68, 43 + abre, 68, 47.5f + abre, 53, 47.5f + abre, 48, 41 + abre }, Lt(O, 1.06f)), 0.55f);
        d.Lin(53, 46.5f + abre, 66, 46 + abre, Dk(O, 0.6f));
        for (float x = 53; x <= 66; x += 3.3f) d.Poly(new float[] { x, 32.4f, x + 1.2f, x > 62 ? 37.5f : 35.5f, x + 2.4f, 32.4f }, DENTE);
        for (float x = 58; x <= 62; x += 3) d.Poly(new float[] { x, 43.4f + abre, x + 1.2f, 41 + abre, x + 2.4f, 43.4f + abre }, DENTE);
        d.Poly(new float[] { 53.2f, 43 + abre, 55, 35 + abre, 56.8f, 43 + abre }, DENTE);       // presas para cima
        d.Poly(new float[] { 64.2f, 44.5f + abre, 66, 35.5f + abre, 67.8f, 44.5f + abre }, DENTE);
        d.Set(54, 37 + abre, Lt(DENTE, 1.1f)); d.Set(65, 37.5f + abre, Lt(DENTE, 1.1f));
        if (!inspira) { d.Lin(69, 44 + abre, 69, 48 + abre, LAVA); d.Set(69, 49 + abre, LAVA2); }   // baba de lava
        // Chifre de perto (carneiro, com anéis).
        d.Peca(() => d.Tubo(new float[] { 48, 20, 42, 16, 41, 10, 45, 6, 49, 8, 48, 12 }, 3f, 1.6f, BR), 0.55f);
        foreach (Vector2 p in new[] { V(44, 17), V(41, 12), V(43, 7), V(48, 9) }) d.Set(p.x, p.y, BRE);
        d.OX -= hx; d.OY -= bob + hy;

        d.Contorno();
        d.Sombra(34, 52, 28, 3);
        d.OX += hx; d.OY += bob + hy;
        d.Brilho(55, 35 + abre * 0.4f, morde || inspira ? 9 : 7, LAVA, morde || inspira ? 90 : 60);
        if (!inspira) d.Brilho(69, 49 + abre, 3, LAVA, 70);
        d.Brilho(55, 22, 8, C(255, 170, 60), 45);
        d.OX -= hx; d.OY -= hy;
        d.Brilho(27, 41, 12, C(255, 110, 40), inspira ? 55 : 35);
        d.Brilho(4, 16, 6, LAVA, 60);
        d.OY -= bob;
        if (inspira)
        {
            // Riscos de ar entrando na boca.
            Color32 ar = C(255, 255, 255, 120);
            d.Lin(80, 24, 73, 33, ar); d.Lin(82, 36, 74, 38, ar); d.Lin(80, 48, 73, 43, ar);
        }
        return d;
    }

    // Espiral quadrada 7x7 (padrão de nuvem-trovão dos vasos de bronze).
    private static void Espiral(Desenho d, float x, float y, Color32 c)
    {
        int[][] l = { new[] { 0, 6, 6, 6 }, new[] { 6, 6, 6, 0 }, new[] { 6, 0, 0, 0 }, new[] { 0, 0, 0, 4 },
                      new[] { 0, 4, 4, 4 }, new[] { 4, 4, 4, 2 }, new[] { 4, 2, 2, 2 } };
        foreach (int[] s in l) d.LinM(x + s[0], y + s[1], x + s[2], y + s[3], c);
    }

    // Bola de lava do Cuspe de Lava.
    private static Desenho BolaDeLava()
    {
        var d = new Desenho(18, 18, 0, 0);
        d.Ell(9, 9, 5.5f, 5.5f, C(255, 130, 45));
        d.Ell(7.5f, 7.5f, 2.5f, 2.5f, C(255, 215, 110), true);
        d.LinM(10, 11, 13, 10, C(150, 50, 25)); d.LinM(8, 12, 10, 14, C(150, 50, 25));
        d.Set(6.5f, 6.5f, C(255, 250, 220));
        d.Contorno();
        d.Brilho(9, 9, 9, C(255, 130, 45), 90);
        return d;
    }

    // Poça de lava que fica onde a bola cai (área de 0,9 x 0,45 unidade).
    private static Desenho PocaDeLava()
    {
        var d = new Desenho(34, 18, 0, 0);
        d.Ell(17, 9, 15, 7.5f, C(120, 34, 16, 230), true);
        d.Ell(17, 9, 12, 5.5f, C(255, 130, 45), true);
        d.Ell(15, 8, 7, 3, C(255, 215, 110), true);
        d.Ell(23, 10, 2, 1, C(110, 34, 20), true);
        d.Ell(9, 10.5f, 1.6f, 0.9f, C(110, 34, 20), true);
        d.Set(13, 7, C(255, 250, 220)); d.Set(19, 9, C(255, 250, 220));
        d.Brilho(17, 9, 17, C(255, 130, 45), 50);
        return d;
    }

    // Rocha de obsidiana que brota na arena e o Taotie devora na fúria.
    private static Desenho RochaObsidiana()
    {
        var d = new Desenho(14, 16, 1, 1);
        Color32 OB = C(52, 46, 66);
        d.Poly(new float[] { 0, 14, 2, 5, 6, 0, 10, 4, 12, 14 }, OB);
        d.Lin(3, 12, 6, 2, Lt(OB, 1.5f));
        d.LinM(7, 6, 9, 10, C(255, 130, 45)); d.LinM(9, 10, 8, 13, C(255, 130, 45));
        d.Contorno();
        d.Brilho(8, 10, 5, C(255, 130, 45), 45);
        return d;
    }

    // ------------------------------------------------------------------
    // Ícones dos materiais (16x16)
    // ------------------------------------------------------------------

    private static Tela IconeEscamaSalamandra()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 B = C(64, 44, 46);
        d.Poly(new float[] { 8, 1, 14, 6, 12, 14, 4, 14, 2, 6 }, Lt(B, 1.2f));
        d.LinM(8, 3, 8, 13, Dk(B, 0.7f));
        d.Set(6, 7, Lava5); d.Set(7, 7, Lava5b); d.Set(10, 10, Lava5); d.Set(11, 10, Lava5b);
        d.Contorno();
        d.Brilho(8, 8, 8, Lava5, 35);
        return d.ParaTela();
    }

    private static Tela IconeCaudaBrasa()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Tubo(new float[] { 3, 13, 6, 10, 9, 8, 11, 5, 12, 2 }, 1.6f, 0.9f, C(150, 90, 70));
        d.Set(12, 2, Lava5b); d.Set(13, 1, Lava5); d.Set(11, 1, Lava5);
        d.Contorno();
        d.Brilho(12.5f, 2, 4, Lava5, 90);
        return d.ParaTela();
    }

    private static Tela IconeChifreTaotie()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 BR = C(186, 142, 76);
        d.Tubo(new float[] { 12, 14, 7, 12, 4, 8, 5, 4, 9, 2, 11, 4, 10, 7 }, 2.4f, 1.1f, BR);
        foreach (Vector2 p in new[] { V(8, 12), V(4, 9), V(5, 4), V(9, 2.5f) }) d.Set(p.x, p.y, Dk(BR, 0.7f));
        d.Set(11, 13, C(255, 130, 45));
        d.Contorno();
        return d.ParaTela();
    }
}
#endif
