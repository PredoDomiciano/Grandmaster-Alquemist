#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Sétima faixa da masmorra (andares 61-70, bioma do pântano tóxico), com os
// desenhos aprovados pelo Pedro em Docs/Bestiario (sprites/ e gerador/mobs.js):
//  - Sapo Venenoso: parado (1), pulo (1), garganta inchada (1, antes de
//    cuspir ou lançar a língua), boca aberta (1) e a bola tóxica do cuspe;
//  - Aranha do Pântano: andar (2), erguida mirando a teia (1), agachada (1)
//    e no salto (1);
//  - Centopeia Gigante (chefe do andar 70): andar (2, a onda corre pelo
//    corpo), mandíbulas abertas (1) e o gomo solto do Anel que Aperta;
//  - materiais: Pele de Sapo Venenoso, Seda do Pântano e Mandíbula de Centopeia.
// Usa a mesma tela com y para baixo (Desenho) do ArteInimigosFaixa3.
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static readonly Color32 Tox7 = C(150, 230, 70);
    private static readonly Color32 Sapo7 = C(96, 52, 142);
    private static readonly Color32 Aranha7 = C(52, 74, 42);

    private static void CriarFaixa7(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, Dictionary<string, ItemData> materiais)
    {
        // Sapo Venenoso (sozinho, andares 61-69).
        var ds = SapoTela(PoseSapo.Parado);
        float psX = (15f + SapoOX) / ds.W, psY = (ds.H - (23f + SapoOY)) / ds.H;
        var sapo = Montar("Sapo", camada, material, ordem, 0.4f, 0.2f, 2f, 200, out SpriteRenderer srS, Vector3.zero);
        CaixaDeAcerto(srS, new Vector2(1.8f, 1.1f), new Vector2(0.1f, 0.55f));
        var cs = sapo.AddComponent<InimigoSapo>();
        cs.visual = srS;
        cs.parado = Quadros("Sapo", "parado", 1, f => SapoTela(PoseSapo.Parado).ParaTela(), psX, psY);
        cs.pulando = Quadros("Sapo", "pulo", 1, f => SapoTela(PoseSapo.Pulo).ParaTela(), psX, psY);
        cs.garganta = Quadros("Sapo", "garganta", 1, f => SapoTela(PoseSapo.Garganta).ParaTela(), psX, psY);
        cs.lingua = Quadros("Sapo", "lingua", 1, f => SapoTela(PoseSapo.Lingua).ParaTela(), psX, psY);
        cs.bolaToxica = Salvar("Sapo", "bola_toxica", BolaToxica().ParaTela(), 0.5f, 0.5f);
        cs.dano = 15; cs.raioDeteccao = 8.5f; cs.resistenciaRecuo = 0.3f;
        cs.nucleo = nucleo; cs.chanceNucleo = 0.3f; cs.cristal = cristal; cs.chanceCristal = 0.01f;
        cs.extra = materiais["Sapo"]; cs.chanceExtra = 0.55f;
        srS.sprite = cs.parado[0];
        SalvarPrefab(sapo);

        // Aranha do Pântano (bando, andares 61-69).
        var da = AranhaTela(PoseAranha.Andar, 0);
        float paX = (14f + AranhaOX) / da.W, paY = (da.H - (20f + AranhaOY)) / da.H;
        var ara = Montar("Aranha", camada, material, ordem, 0.3f, 0.15f, 0.6f, 60, out SpriteRenderer srA, Vector3.zero);
        CaixaDeAcerto(srA, new Vector2(1.5f, 0.8f), new Vector2(0f, 0.45f));
        var ca = ara.AddComponent<InimigoAranha>();
        ca.visual = srA;
        ca.andando = Quadros("Aranha", "andar", 2, f => AranhaTela(PoseAranha.Andar, f).ParaTela(), paX, paY);
        ca.erguida = Quadros("Aranha", "erguida", 1, f => AranhaTela(PoseAranha.Ergue, f).ParaTela(), paX, paY);
        ca.agachada = Quadros("Aranha", "agachada", 1, f => AranhaTela(PoseAranha.Agacha, f).ParaTela(), paX, paY);
        ca.saltando = Quadros("Aranha", "salto", 1, f => AranhaTela(PoseAranha.Salto, f).ParaTela(), paX, paY);
        ca.dano = 8; ca.raioDeteccao = 8f;
        ca.nucleo = nucleo; ca.chanceNucleo = 0.1f; ca.cristal = cristal; ca.chanceCristal = 0.004f;
        ca.extra = materiais["Aranha"]; ca.chanceExtra = 0.45f;
        srA.sprite = ca.andando[0];
        SalvarPrefab(ara);

        // Centopeia Gigante (chefe do andar 70).
        var dc = CentopeiaTela(PoseCentopeia.Andar, 0);
        float pcX = (35f + CentOX) / dc.W, pcY = (dc.H - (32f + CentOY)) / dc.H;
        var cen = Montar("Centopeia", camada, material, ordem, 1f, 0.45f, 30f, 1700, out SpriteRenderer srC, Vector3.zero);
        CaixaDeAcerto(srC, new Vector2(4f, 1.6f), new Vector2(0.1f, 0.9f));
        var cc = cen.AddComponent<InimigoCentopeia>();
        cc.visual = srC;
        cc.andando = Quadros("Centopeia", "andar", 2, f => CentopeiaTela(PoseCentopeia.Andar, f).ParaTela(), pcX, pcY);
        cc.mandibula = Quadros("Centopeia", "mandibula", 1, f => CentopeiaTela(PoseCentopeia.Mandibula, f).ParaTela(), pcX, pcY);
        cc.gomo = Salvar("Centopeia", "gomo", GomoCentopeia().ParaTela(), 0.5f, 3f / 16f);
        cc.dano = 20; cc.raioDeteccao = 12f; cc.resistenciaRecuo = 0.95f;
        cc.nucleo = nucleoMaior; cc.chanceNucleo = 1f; cc.cristal = cristalMaior; cc.chanceCristal = 0.08f;
        cc.extra = materiais["Centopeia"]; cc.chanceExtra = 1f;
        srC.sprite = cc.andando[0];
        SalvarPrefab(cen);
    }

    // ------------------------------------------------------------------
    // Sapo Venenoso (32x26 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseSapo { Parado, Pulo, Garganta, Lingua }

    private const int SapoOX = 4, SapoOY = 6;

    private static Desenho SapoTela(PoseSapo pose)
    {
        var d = new Desenho(40, 34, SapoOX, SapoOY);
        Color32 R = Sapo7, PAPO = C(205, 230, 95), BOCA = C(40, 20, 60);
        bool pulo = pose == PoseSapo.Pulo;
        int sobe = pulo ? 4 : 0;

        // Perna de trás: dobrada parada, esticada no pulo.
        if (pulo) { d.Lin(9, 15, 2, 22, Dk(R, 0.85f), 2); d.Ell(2, 22, 2.5f, 1.4f, Dk(R, 0.85f)); }
        else d.Ell(9, 19, 5.5f, 3.8f, Dk(R, 0.85f));

        d.OY -= sobe;
        d.Ell(14, 15, 10, 7, R);
        d.Ell(22, 12, 6, 5, R);
        // Papo: inchado antes do ataque.
        if (pose == PoseSapo.Garganta) d.Ell(24, 18, 5.5f, 4.2f, Lt(PAPO, 1.08f));
        else d.Ell(24, 17, 3.5f, 2.5f, PAPO);
        d.Ell(20, 7, 2.8f, 2.8f, C(235, 220, 70));
        d.Set(21, 7, C(20, 10, 10));
        foreach (Vector2 p in new[] { V(9, 12), V(13, 10), V(16, 15), V(10, 16), V(18, 11) })
        {
            d.Set(p.x, p.y, Tox7); d.Set(p.x + 1, p.y, Lt(Tox7, 1.2f));
        }
        // Boca: fechada ou aberta (com a língua rosa saindo).
        if (pose == PoseSapo.Lingua)
        {
            d.Poly(new float[] { 22, 13, 28, 11, 28, 16 }, BOCA);
            d.Lin(23, 14, 29, 14, C(235, 110, 140), 2);
        }
        else d.Lin(23, 14, 27, 14, BOCA);
        d.OY += sobe;

        // Perna da frente.
        if (pulo) d.Lin(21, 18 - sobe, 26, 22 - sobe, R, 2);
        else d.Lin(21, 18, 24, 23, R, 2);

        d.Contorno();
        d.Sombra(15, 23, pulo ? 8 : 11, 2);
        return d;
    }

    // Bola do cuspe tóxico.
    private static Desenho BolaToxica()
    {
        var d = new Desenho(12, 12, 0, 0);
        d.Ell(6, 6, 4.5f, 4.5f, C(110, 190, 50), true);
        d.Ell(5, 5, 2.6f, 2.6f, Tox7, true);
        d.Set(4, 4, C(230, 255, 170));
        d.Contorno();
        d.Brilho(6, 6, 6, Tox7, 70);
        return d;
    }

    // ------------------------------------------------------------------
    // Aranha do Pântano (30x22 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseAranha { Andar, Ergue, Agacha, Salto }

    private const int AranhaOX = 3, AranhaOY = 6;

    private static Desenho AranhaTela(PoseAranha pose, int f)
    {
        var d = new Desenho(40, 30, AranhaOX, AranhaOY);
        Color32 B = Aranha7, OLHO = C(255, 60, 50);
        // Erguida: a frente sobe (mira a teia). Agachada: o corpo desce.
        int corpo = pose == PoseAranha.Agacha ? 3 : pose == PoseAranha.Salto ? -3 : 0;
        float ergue = pose == PoseAranha.Ergue ? 3 : 0;

        foreach (var (lado, k) in new[] { (-1, 0.65f), (1, 0.85f) })
        {
            for (int i = 0; i < 4; i++)
            {
                float bx = 13 + lado, jx = 13 + lado * (4 + i * 2.5f), px = 13 + lado * (7 + i * 3.4f) + (lado > 0 ? 2 : 0);
                float jy = 4 + i + corpo, py = 19;
                // Andando, as pernas alternam um pouco para frente e para trás.
                if (pose == PoseAranha.Andar) px += ((i + f + (lado > 0 ? 1 : 0)) % 2 == 0 ? 1.2f : -1.2f);
                if (pose == PoseAranha.Salto) { py = 16; px += lado * 1.5f; }
                if (pose == PoseAranha.Agacha) { jy = 7 + i * 0.6f; px += lado * 1f; }
                // As duas da frente sobem quando ela mira.
                if (ergue > 0 && lado > 0 && i < 2) { jy -= 4; py = 8 + i * 3; px -= 1; }
                Color32 c = Dk(B, k + i * 0.05f);
                d.Lin(bx, 11 + corpo - (lado > 0 ? ergue * 0.5f : 0), jx, jy, c);
                d.Lin(jx, jy, px, py, c);
            }
        }

        d.OY += corpo;
        d.Ell(8, 11 + ergue * 0.3f, 6.5f, 5, B);
        d.Ell(16, 12 - ergue, 4, 3.5f, Lt(B, 1.1f));
        foreach (Vector2 p in new[] { V(6, 9), V(8, 8), V(9, 11), V(7, 12) }) d.Set(p.x, p.y + ergue * 0.3f, Tox7);
        d.Set(18, 11 - ergue, OLHO); d.Set(19, 12 - ergue, OLHO); d.Set(18, 13 - ergue, OLHO);
        if (pose == PoseAranha.Ergue)
        {
            // Fio de seda brilhando na boca.
            d.Set(20, 12 - ergue, C(235, 235, 255)); d.Set(21, 12 - ergue, C(200, 200, 230));
        }
        d.OY -= corpo;

        d.Contorno();
        d.Sombra(14, 20, pose == PoseAranha.Salto ? 8 : 11, 1.8f);
        return d;
    }

    // ------------------------------------------------------------------
    // Centopeia Gigante (68x36 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PoseCentopeia { Andar, Mandibula }

    private const int CentOX = 4, CentOY = 6;
    private static readonly Color32 CentA = C(122, 42, 32), CentB = C(155, 64, 36), CentPe = C(225, 155, 60);

    private static Desenho CentopeiaTela(PoseCentopeia pose, int f)
    {
        var d = new Desenho(76, 44, CentOX, CentOY);
        bool boca = pose == PoseCentopeia.Mandibula;
        // A onda do corpo anda um pouco a cada quadro.
        var seg = new List<Vector2>();
        for (int i = 0; i < 9; i++) seg.Add(V(7 + i * 6, 20 + Mathf.Sin(i * 0.9f + f * 1.4f) * 3));

        // Pernas de trás, gomos e pernas da frente (alternando no passo).
        for (int i = 0; i < seg.Count; i++)
        {
            float passo = (i + f) % 2 == 0 ? 1.5f : -1.5f;
            d.Lin(seg[i].x, seg[i].y + 2, seg[i].x - 3 - passo, seg[i].y + 10, Dk(CentPe, 0.7f));
        }
        for (int i = 0; i < seg.Count; i++) d.Ell(seg[i].x, seg[i].y, 4.6f, 4.4f, i % 2 == 1 ? CentB : CentA);
        for (int i = 0; i < seg.Count; i++)
        {
            float passo = (i + f) % 2 == 0 ? -1.5f : 1.5f;
            d.Lin(seg[i].x, seg[i].y + 3, seg[i].x + 2 + passo, seg[i].y + 11, CentPe);
        }

        // Cabeça: erguida e com as mandíbulas abertas no ataque.
        int hy = boca ? -3 : 0;
        d.Ell(61, 16 + hy, 6, 5, C(185, 52, 32));
        Color32 mand = C(240, 200, 120);
        if (boca)
        {
            d.Lin(64, 17 + hy, 69, 13 + hy, mand); d.Lin(69, 13 + hy, 70, 15 + hy, mand);
            d.Lin(63, 20 + hy, 69, 24 + hy, mand); d.Lin(69, 24 + hy, 70, 22 + hy, mand);
        }
        else
        {
            d.Lin(64, 20, 67, 23, mand); d.Lin(62, 21, 63, 25, mand);
        }
        d.Lin(62, 12 + hy, 66, 2 + hy, C(150, 60, 40)); d.Lin(59, 12 + hy, 58, 2 + hy, C(150, 60, 40));
        d.Set(63, 14 + hy, C(255, 230, 60)); d.Set(60, 14 + hy, C(255, 230, 60));
        foreach (Vector2 p in seg) d.Set(p.x - 1, p.y - 3, C(230, 120, 80));

        d.Contorno();
        d.Sombra(35, 32, 30, 2.5f);
        return d;
    }

    // Gomo solto (o anel do Anel que Aperta é feito de vários).
    private static Desenho GomoCentopeia()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Lin(6, 9, 3, 14, Dk(CentPe, 0.7f));
        d.Ell(8, 8, 4.6f, 4.4f, CentA);
        d.Lin(9, 10, 11, 15, CentPe);
        d.Set(7, 5, C(230, 120, 80));
        d.Contorno();
        d.Sombra(8, 13, 5, 1.5f);
        return d;
    }

    // ------------------------------------------------------------------
    // Ícones dos materiais (16x16)
    // ------------------------------------------------------------------

    private static Tela IconePeleSapo()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Poly(new float[] { 2, 4, 13, 2, 14, 11, 8, 14, 1, 11 }, Sapo7);
        d.Lin(2, 5, 12, 3, Lt(Sapo7, 1.25f));
        foreach (Vector2 p in new[] { V(5, 7), V(9, 5), V(11, 9), V(6, 11), V(8, 8) }) d.Set(p.x, p.y, Tox7);
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconeSedaPantano()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 seda = C(225, 230, 210);
        d.Ell(8, 9, 5, 4.5f, seda);
        d.Lin(4, 7, 12, 11, C(185, 195, 170)); d.Lin(4, 11, 12, 7, C(185, 195, 170));
        d.Lin(12, 6, 15, 1, seda);
        d.Set(6, 7, C(250, 250, 245)); d.Set(9, 10, Tox7);
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconeMandibulaCentopeia()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 mand = C(240, 200, 120);
        d.Tubo(new float[] { 3, 13, 5, 6, 11, 2 }, 2f, 1f, mand);
        d.Tubo(new float[] { 6, 14, 11, 10, 14, 4 }, 1.8f, 0.8f, Dk(mand, 0.85f));
        d.Ell(4, 13, 2.2f, 2f, CentA);
        d.Set(5, 7, C(255, 240, 200));
        d.Contorno();
        return d.ParaTela();
    }
}
#endif
