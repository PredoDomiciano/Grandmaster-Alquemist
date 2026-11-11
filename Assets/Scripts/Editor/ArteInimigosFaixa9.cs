#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Nona faixa da masmorra (andares 81-90, céu estrelado), com os desenhos
// aprovados pelo Pedro em Docs/Bestiario (sprites/ e gerador/mobs.js):
//  - Raposa Ilusória: andar (2), conjurando (1), as mesmas poses com o olho
//    apagado para as cópias (só a verdadeira tem o olho brilhando) e a chama
//    roxa do Fogo-de-Raposa;
//  - Pardal do Trovão: voar (2) e mergulho (1);
//  - Qilin do Trovão (chefe do andar 90): andar (2), coice (1, patas da
//    frente erguidas), chifre (1, chifres acesos) e galope (1);
//  - materiais: Cauda da Raposa Ilusória, Pena do Trovão e Chifre do Qilin.
// Usa a mesma tela com y para baixo (Desenho) do ArteInimigosFaixa3.
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static readonly Color32 Raio9 = C(255, 240, 120);
    private static readonly Color32 Azul9 = C(70, 110, 200);
    private static readonly Color32 Roxo9 = C(200, 120, 255);
    private static readonly Color32 Qilin9 = C(66, 128, 192);

    private static void CriarFaixa9(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, Dictionary<string, ItemData> materiais)
    {
        // Raposa Ilusória (sozinha, andares 81-89).
        var dR = RaposaTela(PoseRaposa.Andar, 0, true);
        float prX = (22f + RapOX) / dR.W, prY = (dR.H - (29f + RapOY)) / dR.H;
        var rap = Montar("Raposa", camada, material, ordem, 0.4f, 0.2f, 1.5f, 200, out SpriteRenderer srR, Vector3.zero);
        CaixaDeAcerto(srR, new Vector2(2f, 1.2f), new Vector2(0f, 0.6f));
        var cr = rap.AddComponent<InimigoRaposa>();
        cr.visual = srR;
        cr.andando = Quadros("Raposa", "andar", 2, f => RaposaTela(PoseRaposa.Andar, f, true).ParaTela(), prX, prY);
        cr.conjurando = Quadros("Raposa", "conjurar", 1, f => RaposaTela(PoseRaposa.Conjurar, f, true).ParaTela(), prX, prY);
        cr.copiaAndando = Quadros("Raposa", "copia_andar", 2, f => RaposaTela(PoseRaposa.Andar, f, false).ParaTela(), prX, prY);
        cr.copiaConjurando = Quadros("Raposa", "copia_conjurar", 1, f => RaposaTela(PoseRaposa.Conjurar, f, false).ParaTela(), prX, prY);
        cr.chamaRoxa = Salvar("Raposa", "chama_roxa", ChamaRoxa().ParaTela(), 0.5f, 0.4f);
        cr.dano = 16; cr.raioDeteccao = 9f; cr.resistenciaRecuo = 0.3f;
        cr.nucleo = nucleo; cr.chanceNucleo = 0.3f; cr.cristal = cristal; cr.chanceCristal = 0.01f;
        cr.extra = materiais["Raposa"]; cr.chanceExtra = 0.55f;
        srR.sprite = cr.andando[0];
        SalvarPrefab(rap);

        // Pardal do Trovão (bando, andares 81-89). Voa: sombra no chão.
        var dP = PardalTela(PosePardal.Voar, 0);
        float ppX = (9f + ParOX) / dP.W, ppY = (dP.H - (17f + ParOY)) / dP.H;
        var par = Montar("Pardal", camada, material, ordem, 0.22f, 0.2f, 0.3f, 50, out SpriteRenderer srP, new Vector3(0f, 0.8f, 0f));
        CaixaDeAcerto(srP, new Vector2(1.1f, 0.9f), new Vector2(0f, 0.45f));
        var cp = par.AddComponent<InimigoPardal>();
        cp.visual = srP;
        cp.voando = Quadros("Pardal", "voar", 2, f => PardalTela(PosePardal.Voar, f).ParaTela(), ppX, ppY);
        cp.mergulhando = Quadros("Pardal", "mergulho", 1, f => PardalTela(PosePardal.Mergulho, f).ParaTela(), ppX, ppY);
        cp.dano = 8; cp.raioDeteccao = 9f;
        cp.nucleo = nucleo; cp.chanceNucleo = 0.1f; cp.cristal = cristal; cp.chanceCristal = 0.004f;
        cp.extra = materiais["Pardal"]; cp.chanceExtra = 0.45f;
        srP.sprite = cp.voando[0];
        SombraNoChao(par, "Pardal", 10, 4, ordem, material);
        SalvarPrefab(par);

        // Qilin do Trovão (chefe do andar 90).
        var dQ = QilinTela(PoseQilin.Andar, 0);
        float pqX = (33f + QilOX) / dQ.W, pqY = (dQ.H - (50f + QilOY)) / dQ.H;
        var qil = Montar("Qilin", camada, material, ordem, 1f, 0.45f, 30f, 1900, out SpriteRenderer srQ, Vector3.zero);
        CaixaDeAcerto(srQ, new Vector2(3.4f, 2.6f), new Vector2(0.2f, 1.5f));
        var cq = qil.AddComponent<InimigoQilin>();
        cq.visual = srQ;
        cq.andando = Quadros("Qilin", "andar", 2, f => QilinTela(PoseQilin.Andar, f).ParaTela(), pqX, pqY);
        cq.coice = Quadros("Qilin", "coice", 1, f => QilinTela(PoseQilin.Coice, f).ParaTela(), pqX, pqY);
        cq.chifre = Quadros("Qilin", "chifre", 1, f => QilinTela(PoseQilin.Chifre, f).ParaTela(), pqX, pqY);
        cq.galope = Quadros("Qilin", "galope", 1, f => QilinTela(PoseQilin.Galope, f).ParaTela(), pqX, pqY);
        cq.dano = 20; cq.raioDeteccao = 12f; cq.resistenciaRecuo = 0.95f;
        cq.nucleo = nucleoMaior; cq.chanceNucleo = 1f; cq.cristal = cristalMaior; cq.chanceCristal = 0.08f;
        cq.extra = materiais["Qilin"]; cq.chanceExtra = 1f;
        srQ.sprite = cq.andando[0];
        SalvarPrefab(qil);
    }

    // ------------------------------------------------------------------
    // Raposa Ilusória (42x32 no desenho aprovado): três caudas de pontas
    // brancas e o olho roxo que brilha (as cópias têm o olho apagado).
    // ------------------------------------------------------------------

    private enum PoseRaposa { Andar, Conjurar }

    private const int RapOX = 4, RapOY = 5;

    private static Desenho RaposaTela(PoseRaposa pose, int f, bool verdadeira)
    {
        var d = new Desenho(50, 40, RapOX, RapOY);
        Color32 F = C(200, 190, 232), PONTA = C(250, 250, 255);
        bool conj = pose == PoseRaposa.Conjurar;
        float sobe = conj ? -2f : 0f, mexe = f == 1 ? 1f : 0f;

        // Caudas (as pontas sobem quando ela conjura).
        float[][] caudas =
        {
            new float[] { 12, 17, 4, 12 + sobe, 2 - mexe, 4 + sobe, 6 - mexe, 1 + sobe },
            new float[] { 12, 17, 7, 10 + sobe, 9, 3 + sobe, 13 + mexe, 1 + sobe },
            new float[] { 12, 17, 3, 18 + sobe * 0.5f, 1 + mexe, 11 + sobe },
        };
        float[] tons = { 0.85f, 0.95f, 0.8f };
        for (int i = 0; i < caudas.Length; i++)
        {
            float[] pts = caudas[i];
            d.Tubo(pts, 3, 2.4f, Dk(F, tons[i]));
            d.Ell(pts[pts.Length - 2], pts[pts.Length - 1], 2.4f, 2.4f, PONTA);
        }

        // Patas de longe, corpo, patas de perto.
        float passo = f == 1 ? 1f : 0f;
        d.Lin(15, 21, 14 + passo * 2, 28, Dk(F, 0.8f), 2); d.Lin(27, 21, 28 - passo * 2, 28, Dk(F, 0.8f), 2);
        d.Ell(21, 18, 9.5f, 5.5f, F);
        d.Lin(19, 22, 18 + passo * 2, 28, F, 2); d.Lin(25, 22, 26 - passo * 2, 28, F, 2);

        // Cabeça, focinho e orelhas.
        d.Ell(32, 13, 5.5f, 4.5f, F);
        if (conj)
        {
            d.Poly(new float[] { 35, 11, 41, 12, 35, 14 }, F);
            d.Poly(new float[] { 35, 15, 40, 17, 35, 16.5f }, Dk(F, 0.9f));
            d.Set(37, 14, C(90, 40, 80)); d.Set(38, 14.5f, C(90, 40, 80));
        }
        else d.Poly(new float[] { 35, 12, 41, 14, 35, 16 }, F);
        d.Poly(new float[] { 28, 10, 29, 4, 32, 9 }, F);
        d.Poly(new float[] { 32, 9, 35, 3, 36, 10 }, F);
        d.Set(34, 12, verdadeira ? Roxo9 : C(120, 112, 140));
        d.Set(conj ? 41 : 41, conj ? 12 : 14, C(40, 30, 50));

        d.Contorno();
        d.Sombra(22, 29, 13, 2);
        if (verdadeira) d.Brilho(34, 12, conj ? 7 : 5, Roxo9, conj ? 90 : 60);
        if (conj)
            foreach (int i in new[] { 0, 1, 2 })
            {
                float[] pts = caudas[i];
                d.Brilho(pts[pts.Length - 2], pts[pts.Length - 1], 4, Roxo9, 70);
            }
        return d;
    }

    // Chama roxa do Fogo-de-Raposa.
    private static Desenho ChamaRoxa()
    {
        var d = new Desenho(12, 14, 1, 1);
        d.Poly(new float[] { 2, 7, 5, 0, 8, 7 }, Roxo9);
        d.Ell(5, 8, 3.2f, 3.5f, Roxo9, true);
        d.Ell(5, 8.5f, 1.6f, 2f, C(240, 215, 255), true);
        d.Contorno();
        d.Brilho(5, 8, 6, Roxo9, 80);
        return d;
    }

    // ------------------------------------------------------------------
    // Pardal do Trovão (22x20 no desenho aprovado): passarinho azul com
    // faíscas soltando das asas.
    // ------------------------------------------------------------------

    private enum PosePardal { Voar, Mergulho }

    private const int ParOX = 2, ParOY = 3;

    private static Desenho PardalTela(PosePardal pose, int f)
    {
        var d = new Desenho(26, 25, ParOX, ParOY);
        Color32 BICO = C(250, 200, 80), PATA = C(60, 60, 80);
        if (pose == PosePardal.Mergulho)
        {
            // Asas fechadas, bico para baixo, faíscas ficando para trás.
            d.Lin(5, 7, 2, 4, Dk(Azul9, 0.8f), 2);
            d.Ell(10, 10, 5.5f, 3.5f, Azul9);
            d.Ell(15, 12, 3.6f, 3.4f, Lt(Azul9, 1.1f));
            d.Ell(9, 9.5f, 4f, 1.8f, Lt(Azul9, 1.25f));
            d.Poly(new float[] { 17, 13, 20, 17, 16, 15 }, BICO);
            d.Set(16, 11, C(255, 255, 255));
            foreach (Vector2 p in new[] { V(1, 2), V(3, 3), V(2, 6), V(4, 1) }) d.Set(p.x, p.y, Raio9);
        }
        else
        {
            d.Lin(5, 11, 1, 13, Dk(Azul9, 0.8f), 2);
            d.Ell(9, 10, 5.5f, 4, Azul9);
            d.Ell(14, 7, 3.8f, 3.6f, Lt(Azul9, 1.1f));
            if (f == 1) { d.Ell(8, 6, 4.2f, 2.2f, Lt(Azul9, 1.25f)); d.Lin(6, 6, 3, 2, Lt(Azul9, 1.25f), 2); }
            else d.Ell(8, 9, 4, 2.5f, Lt(Azul9, 1.25f));
            d.Poly(new float[] { 17, 6, 21, 7, 17, 8 }, BICO);
            d.Set(15, 6, C(255, 255, 255));
            d.Lin(8, 14, 8, 16, PATA); d.Lin(11, 14, 11, 16, PATA);
            foreach (Vector2 p in new[] { V(3, 4 - f * 2), V(4, 5 - f * 2), V(3, 6 - f * 2), V(19, 12), V(20, 13) }) d.Set(p.x, p.y, Raio9);
        }
        d.Contorno();
        d.Brilho(pose == PosePardal.Mergulho ? 3 : 4, 4, 3, Raio9, 60);
        return d;
    }

    // ------------------------------------------------------------------
    // Qilin do Trovão (70x58 no desenho aprovado): corpo de cervo coberto de
    // escamas, cabeça de dragão com chifres, crina de chamas e cascos
    // fendidos sobre nuvens.
    // ------------------------------------------------------------------

    private enum PoseQilin { Andar, Coice, Chifre, Galope }

    private const int QilOX = 4, QilOY = 3;

    private static void Escamas9(Desenho d, float x0, float y0, float x1, float y1, Color32 c)
    {
        for (float y = y0; y <= y1; y += 3)
            for (float x = x0 + ((int)y % 2) * 2; x <= x1; x += 4)
            {
                d.LinM(x, y, x + 1, y + 1, c);
                d.LinM(x + 1, y + 1, x + 2, y, c);
            }
    }

    private static Desenho QilinTela(PoseQilin pose, int f)
    {
        var d = new Desenho(80, 64, QilOX, QilOY);
        Color32 Q = Qilin9, QE = Dk(Q, 0.78f), OURO = C(240, 200, 100), CR = C(165, 236, 255), CASCO = C(44, 40, 60),
            NUV = C(220, 232, 250);
        bool galope = pose == PoseQilin.Galope, coice = pose == PoseQilin.Coice;
        // Deslocamento dos cascos de perto: anda alternando, galopa esticado.
        float tras = galope ? -6f : f == 1 ? 2f : 0f, frente = galope ? 7f : f == 1 ? -2f : 0f;
        float trasLonge = galope ? -4f : f == 1 ? -1f : 1f;

        foreach (Vector3 n in new[] { new Vector3(16, 52, 5), new Vector3(24, 53, 4), new Vector3(40, 53, 5), new Vector3(48, 52, 4) })
            d.Ell(n.x, n.y, n.z, n.z * 0.5f, NUV);
        if (galope) d.OY -= 2;   // galopa no ar, por cima das nuvens

        // Pata traseira de longe.
        d.Poly(new float[] { 22, 31, 26, 31, 25 + trasLonge * 0.5f, 38, 27 + trasLonge, 47, 23 + trasLonge, 47, 21 + trasLonge * 0.5f, 38 }, QE);
        d.Poly(new float[] { 22 + trasLonge, 46, 28 + trasLonge, 46, 28 + trasLonge, 49, 22 + trasLonge, 49 }, CASCO);
        // Pata dianteira de longe (erguida; mais alta no coice, esticada no galope).
        if (coice)
        {
            d.Tubo(new float[] { 46, 30, 52, 28, 56, 23 }, 2.4f, 2f, QE);
            d.Poly(new float[] { 54, 20, 59, 20, 59, 24, 54, 24 }, CASCO);
        }
        else if (galope)
        {
            d.Tubo(new float[] { 46, 30, 53, 33, 58, 33 }, 2.4f, 2f, QE);
            d.Poly(new float[] { 57, 31, 62, 31, 62, 35, 57, 35 }, CASCO);
        }
        else
        {
            d.Tubo(new float[] { 46, 30, 51, 35, 49, 40 }, 2.4f, 2f, QE);
            d.Poly(new float[] { 47, 39, 52, 39, 52, 42, 47, 42 }, CASCO);
        }
        // Cauda de boi com tufo de chamas.
        d.Tubo(new float[] { 14, 27, 9, 26, 6, 21 }, 1.6f, 1.3f, Q);
        foreach (Vector2 p in new[] { V(5, 19), V(3, 16), V(7, 16), V(5, 13) }) d.Ell(p.x - (galope ? 2 : 0), p.y + (galope ? 3 : 0), 2.2f, 2.2f, CR);

        // Corpo, barriga de placas douradas e escamas.
        d.Ell(19, 28, 7.5f, 7.5f, Q); d.Ell(31, 29, 14, 7, Q); d.Ell(43, 26, 7, 8.5f, Q);
        d.Ell(31, 34, 11, 2.4f, OURO);
        for (int x = 22; x <= 40; x += 3) d.LinM(x, 33, x, 36, Dk(OURO, 0.7f));
        Escamas9(d, 14, 22, 48, 31, Lt(Q, 1.3f));
        // Crina nas costas e crina de chamas no pescoço.
        for (int i = 0; i < 6; i++) { float x = 16 + i * 5; d.Lin(x, 21, x - 2, 17, CR); d.Set(x - 2, 16, OURO); }
        for (int i = 0; i < 5; i++)
        {
            float x = 43 + i * 1.8f, y = 22 - i * 2.8f;
            d.Lin(x, y, x - 7, y - 2, CR); d.Lin(x - 7, y - 2, x - 9, y, OURO);
        }
        // Pescoço e cabeça de dragão.
        d.Peca(() => d.Tubo(new float[] { 44, 22, 48, 15, 51, 10 }, 4.2f, 3.6f, Q));
        Escamas9(d, 44, 12, 52, 22, Lt(Q, 1.3f));
        d.Peca(() => { d.Ell(53, 9, 5.5f, 4.8f, Q); d.Poly(new float[] { 55, 6, 64, 8, 64, 12, 55, 13 }, Lt(Q, 1.12f)); });
        d.Set(63, 9, C(30, 40, 70)); d.Lin(57, 12, 64, 12, C(30, 40, 70));
        d.Set(58, 13, C(240, 240, 230)); d.Set(62, 13, C(240, 240, 230));
        // Chifres galhados (acesos no golpe do chifre).
        Color32 chifre = pose == PoseQilin.Chifre ? Raio9 : OURO;
        d.Lin(52, 5, 48, 0, chifre); d.Lin(49, 2, 46, 2, chifre); d.Lin(54, 5, 52, 0, chifre); d.Lin(53, 2, 55, 0, chifre);
        d.Lin(63, 11, 69, 7, OURO); d.Lin(63, 12, 69, 16, OURO);   // bigodes
        d.Lin(56, 13, 55, 18, CR); d.Lin(58, 13, 58, 17, CR);       // barba
        d.Set(56, 8, Raio9); d.Set(57, 8, C(255, 255, 230));

        // Patas de perto.
        if (coice)
        {
            d.Peca(() =>
            {
                d.Poly(new float[] { 17, 31, 23, 31, 22, 38, 24, 46, 19, 46, 17, 38 }, Q);
                d.Tubo(new float[] { 41, 31, 47, 33, 51, 29 }, 2.8f, 2.3f, Q);
            });
            d.Poly(new float[] { 18, 45, 24, 45, 24, 48, 18, 48 }, CASCO);
            d.Poly(new float[] { 49, 25, 54, 25, 54, 29, 49, 29 }, CASCO);
        }
        else
        {
            d.Peca(() =>
            {
                d.Poly(new float[] { 17, 31, 23, 31, 22 + tras * 0.5f, 38, 24 + tras, 46, 19 + tras, 46, 17 + tras * 0.5f, 38 }, Q);
                d.Poly(new float[] { 38, 31, 44, 31, 43 + frente, 46, 39 + frente, 46 }, Q);
            });
            foreach (float x in new[] { 18 + tras, 38 + frente })
            {
                d.Poly(new float[] { x, 45, x + 6, 45, x + 6, 48, x, 48 }, CASCO);
                d.Set(x + 3, 46, Dk(CASCO, 0.5f)); d.Set(x + 3, 47, Dk(CASCO, 0.5f));
            }
        }
        // Chamas nas juntas e faíscas soltas.
        foreach (Vector2 p in new[] { V(16, 36), V(37, 36), V(45, 34) }) { d.Lin(p.x, p.y, p.x - 4, p.y - 2, CR); d.Set(p.x - 5, p.y - 2, OURO); }
        foreach (Vector2 p in new[] { V(8, 40), V(9, 41), V(8, 42), V(9, 43), V(60, 30), V(61, 31), V(60, 32), V(61, 33) }) d.Set(p.x, p.y, Raio9);
        if (galope) d.OY += 2;

        d.Contorno();
        d.Brilho(51, 3 - (galope ? 2 : 0), pose == PoseQilin.Chifre ? 9 : 6, Raio9, pose == PoseQilin.Chifre ? 110 : 60);
        d.Brilho(57, 8 - (galope ? 2 : 0), 4, Raio9, 70);
        return d;
    }

    // ------------------------------------------------------------------
    // Ícones dos materiais (16x16)
    // ------------------------------------------------------------------

    private static Tela IconeCaudaRaposa()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 F = C(200, 190, 232);
        d.Tubo(new float[] { 13, 14, 9, 11, 5, 8, 3, 3 }, 2.8f, 2.2f, F);
        d.Ell(3, 3, 2.4f, 2.4f, C(250, 250, 255));
        d.Set(10, 11, Lt(F, 1.3f)); d.Set(6, 8, Lt(F, 1.3f));
        d.Contorno();
        d.Brilho(3, 3, 4, Roxo9, 60);
        return d.ParaTela();
    }

    private static Tela IconePenaTrovao()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Poly(new float[] { 3, 14, 6, 7, 11, 2, 13, 3, 10, 9 }, Azul9);
        d.Lin(4, 13, 12, 3, Lt(Azul9, 1.35f));
        d.Lin(3, 14, 1, 15, C(60, 60, 80));
        foreach (Vector2 p in new[] { V(13, 6), V(14, 7), V(12, 9) }) d.Set(p.x, p.y, Raio9);
        d.Contorno();
        d.Brilho(12, 5, 4, Raio9, 70);
        return d.ParaTela();
    }

    private static Tela IconeChifreQilin()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 OURO = C(240, 200, 100);
        d.Tubo(new float[] { 4, 14, 6, 9, 9, 5, 11, 1 }, 1.8f, 0.8f, OURO);
        d.Tubo(new float[] { 7, 8, 11, 7, 13, 5 }, 1.2f, 0.7f, OURO);
        d.Tubo(new float[] { 5, 11, 2, 9 }, 1f, 0.7f, Dk(OURO, 0.85f));
        d.Set(8, 6, C(255, 245, 200));
        d.Contorno();
        d.Brilho(11, 2, 4, Raio9, 80);
        return d.ParaTela();
    }
}
#endif
