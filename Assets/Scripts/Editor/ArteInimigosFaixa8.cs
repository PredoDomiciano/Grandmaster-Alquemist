#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Oitava faixa da masmorra (andares 71-80, fundo do pântano tóxico), com os
// desenhos aprovados pelo Pedro em Docs/Bestiario (sprites/ e gerador/mobs.js):
//  - Afogado do Pântano: andar (2), meio afundado na lama (1) e garra (1);
//  - Fogo-fátuo: flutuar (3) e brilhando depois de sugar Qi (1);
//  - Serpente de Nove Cabeças (guardiã do andar 80): parada (2, as cabeças
//    balançam), bote (1, duas cabeças da frente esticadas) e sopro (1, bocas
//    abertas);
//  - materiais: Alga do Afogado, Essência de Fogo-fátuo e Presa da Serpente.
// Usa a mesma tela com y para baixo (Desenho) do ArteInimigosFaixa3.
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static readonly Color32 Lama8 = C(62, 72, 46);
    private static readonly Color32 Serpe8 = C(62, 96, 62);

    private static void CriarFaixa8(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, Dictionary<string, ItemData> materiais)
    {
        // Afogado do Pântano (sozinho, andares 71-79).
        var dA = AfogadoTela(PoseAfogado.Andar, 0);
        float paX = (16f + AfoOX) / dA.W, paY = (dA.H - (36f + AfoOY)) / dA.H;
        var afo = Montar("Afogado", camada, material, ordem, 0.4f, 0.2f, 2.5f, 220, out SpriteRenderer srA, Vector3.zero);
        CaixaDeAcerto(srA, new Vector2(1.4f, 1.9f), new Vector2(0.1f, 1f));
        var ca = afo.AddComponent<InimigoAfogado>();
        ca.visual = srA;
        ca.andando = Quadros("Afogado", "andar", 2, f => AfogadoTela(PoseAfogado.Andar, f).ParaTela(), paX, paY);
        ca.afundado = Quadros("Afogado", "afundar", 1, f => AfogadoTela(PoseAfogado.Afundar, f).ParaTela(), paX, paY);
        ca.garra = Quadros("Afogado", "garra", 1, f => AfogadoTela(PoseAfogado.Garra, f).ParaTela(), paX, paY);
        ca.dano = 16; ca.raioDeteccao = 8.5f; ca.resistenciaRecuo = 0.4f;
        ca.nucleo = nucleo; ca.chanceNucleo = 0.3f; ca.cristal = cristal; ca.chanceCristal = 0.01f;
        ca.extra = materiais["Afogado"]; ca.chanceExtra = 0.55f;
        srA.sprite = ca.andando[0];
        SalvarPrefab(afo);

        // Fogo-fátuo (bando, andares 71-79). Flutua: o desenho fica no alto
        // e a sombra no chão, como o Espírito de Chama.
        var dF = FatuoTela(false, 0);
        float pfX = (9f + FatOX) / dF.W, pfY = (dF.H - (18f + FatOY)) / dF.H;
        var fat = Montar("FogoFatuo", camada, material, ordem, 0.22f, 0.2f, 0.3f, 45, out SpriteRenderer srF, new Vector3(0f, 0.7f, 0f));
        CaixaDeAcerto(srF, new Vector2(0.9f, 1.1f), new Vector2(0f, 0.5f));
        var cf = fat.AddComponent<InimigoFogoFatuo>();
        cf.visual = srF;
        cf.flutuando = Quadros("FogoFatuo", "flutuar", 3, f => FatuoTela(false, f).ParaTela(), pfX, pfY);
        cf.brilhando = Quadros("FogoFatuo", "brilhando", 1, f => FatuoTela(true, f).ParaTela(), pfX, pfY);
        cf.dano = 8; cf.raioDeteccao = 8.5f;
        cf.nucleo = nucleo; cf.chanceNucleo = 0.1f; cf.cristal = cristal; cf.chanceCristal = 0.004f;
        cf.extra = materiais["FogoFatuo"]; cf.chanceExtra = 0.45f;
        srF.sprite = cf.flutuando[0];
        SombraNoChao(fat, "FogoFatuo", 10, 4, ordem, material);
        SalvarPrefab(fat);

        // Serpente de Nove Cabeças (guardiã do andar 80).
        var dS = SerpenteTela(PoseSerpente.Parada, 0);
        float psX = (39f + SerOX) / dS.W, psY = (dS.H - (62f + SerOY)) / dS.H;
        var ser = Montar("Serpente", camada, material, ordem, 1.1f, 0.5f, 30f, 1800, out SpriteRenderer srS, Vector3.zero);
        CaixaDeAcerto(srS, new Vector2(4f, 2.6f), new Vector2(0f, 1.4f));
        var cs = ser.AddComponent<InimigoSerpente>();
        cs.visual = srS;
        cs.parada = Quadros("Serpente", "parada", 2, f => SerpenteTela(PoseSerpente.Parada, f).ParaTela(), psX, psY);
        cs.bote = Quadros("Serpente", "bote", 1, f => SerpenteTela(PoseSerpente.Bote, f).ParaTela(), psX, psY);
        cs.sopro = Quadros("Serpente", "sopro", 1, f => SerpenteTela(PoseSerpente.Sopro, f).ParaTela(), psX, psY);
        cs.bolaToxica = Salvar("Serpente", "bola_toxica", BolaToxica().ParaTela(), 0.5f, 0.5f);
        cs.dano = 20; cs.raioDeteccao = 12f; cs.resistenciaRecuo = 0.95f;
        cs.nucleo = nucleoMaior; cs.chanceNucleo = 1f; cs.cristal = cristalMaior; cs.chanceCristal = 0.08f;
        cs.extra = materiais["Serpente"]; cs.chanceExtra = 1f;
        srS.sprite = cs.parada[0];
        SalvarPrefab(ser);
    }

    // ------------------------------------------------------------------
    // Afogado do Pântano (34x40 no desenho aprovado). Sai da lama curvado,
    // cabelo cobrindo o rosto e o braço comprido esticado para a direita.
    // ------------------------------------------------------------------

    private enum PoseAfogado { Andar, Afundar, Garra }

    private const int AfoOX = 4, AfoOY = 6;

    private static Desenho AfogadoTela(PoseAfogado pose, int f)
    {
        var d = new Desenho(42, 48, AfoOX, AfoOY);
        Color32 P = C(128, 158, 148), R = C(64, 84, 76), ALG = C(46, 96, 52), CAB = C(30, 46, 36);
        bool afunda = pose == PoseAfogado.Afundar;
        int desce = afunda ? 11 : 0;
        int balanca = pose == PoseAfogado.Andar && f == 1 ? 1 : 0;

        d.Ell(16, 34, 13, 3, Dk(Lama8, 0.85f));   // lama de trás

        d.OY += desce; d.OX += balanca;
        // Braço de trás, pendurado.
        d.Lin(11, 20, 7, 27 - balanca, Dk(P, 0.75f), 2); d.Lin(7, 27 - balanca, 8, 33, Dk(P, 0.75f), 2);
        // Corpo encharcado, com algas escorrendo.
        d.Poly(new float[] { 8, 17, 20, 14, 23, 24, 21, 35, 10, 35, 7, 27 }, R);
        foreach (Vector2 p in new[] { V(10, 18), V(14, 16), V(19, 15) }) d.LinM(p.x, p.y, p.x - 1, p.y + 9, ALG, 2);
        // Cabeça e cabelo caindo na cara.
        d.Peca(() => { d.Ell(22, 13, 5, 5, P); d.Ell(23, 17, 3, 1.6f, Dk(P, 0.9f)); });
        d.Peca(() => d.Ell(21, 9.5f, 5.6f, 3.4f, CAB));
        foreach (Vector2 p in new[] { V(17, 20), V(19, 18), V(21, 16), V(26, 15) }) d.Lin(p.x + 1, 10, p.x, p.y, CAB);
        d.Set(24, 13, C(200, 255, 220)); d.Set(22, 13, C(90, 130, 110)); d.Lin(22, 17, 24, 17, C(40, 30, 30));
        // Braço da frente: esticado ou erguido com as unhas abertas.
        if (pose == PoseAfogado.Garra)
        {
            d.Peca(() => d.Tubo(new float[] { 20, 18, 26, 15, 31, 11 }, 1.9f, 1.6f, P));
            d.Lin(31, 11, 34, 7, P); d.Lin(31, 11, 36, 10, P); d.Lin(31, 11, 35, 14, P);
            d.Set(34, 6, C(220, 240, 230)); d.Set(36, 9, C(220, 240, 230)); d.Set(35, 15, C(220, 240, 230));
        }
        else
        {
            d.Peca(() => d.Tubo(new float[] { 20, 18, 25, 21 + balanca, 30, 20 + balanca }, 1.9f, 1.6f, P));
            float my = 20 + balanca;
            d.Lin(30, my, 32, my - 2, P); d.Lin(30, my, 33, my, P); d.Lin(30, my, 32, my + 2, P);
        }
        if (!afunda) foreach (Vector2 p in new[] { V(32, 24), V(31, 26) }) d.Set(p.x, p.y + balanca, C(120, 180, 170));
        d.OY -= desce; d.OX -= balanca;

        // Meio afundado: some tudo que ficou abaixo da lama.
        if (afunda)
            for (int y = 34 + AfoOY; y < d.H; y++)
                for (int x = 0; x < d.W; x++) d.P[y * d.W + x] = new Color32(0, 0, 0, 0);

        // Lama da frente, com bolhas.
        d.Peca(() =>
        {
            d.Ell(16, 36, 15, 2.6f, Lama8);
            foreach (int x in new[] { 6, 13, 22, 27 }) d.Set(x + (f == 1 ? 1 : 0), 35, Lt(Lama8, 1.3f));
            if (afunda) foreach (int x in new[] { 9, 19, 25 }) d.Ell(x, 34.5f, 1.2f, 1f, Lt(Lama8, 1.5f));
        }, 0.7f);
        d.Set(8, 36, C(120, 180, 170));

        d.Contorno();
        d.Brilho(24 + balanca, 13 + desce, 4, C(170, 255, 210), 70);
        return d;
    }

    // ------------------------------------------------------------------
    // Fogo-fátuo (18x22 no desenho aprovado): chama fria verde-água com
    // dois olhinhos e uma cauda que tremula.
    // ------------------------------------------------------------------

    private const int FatOX = 3, FatOY = 3;

    private static Desenho FatuoTela(bool brilhando, int f)
    {
        var d = new Desenho(24, 28, FatOX, FatOY);
        Color32 corpo = brilhando ? C(175, 255, 240) : C(140, 250, 215), miolo = C(235, 255, 250), cauda = C(120, 220, 190);
        float r = brilhando ? 5.3f : 4.5f + (f == 1 ? 0.3f : 0f);
        d.Ell(9, 9, r, r + 0.5f, corpo, true);
        d.Ell(9, 9, 2.5f + (f == 2 ? 0.4f : 0f), 3, miolo, true);
        float[] ponta = { 6, 7.5f, 5 };
        int q = brilhando ? 1 : f;
        d.Lin(8, 14, ponta[q], 17, cauda); d.Set(ponta[q] - 1, 18, cauda);
        if (f == 2 && !brilhando) d.Set(11, 15, cauda);
        d.Set(8, 9, C(30, 90, 80)); d.Set(10, 9, C(30, 90, 80));
        d.Contorno();
        d.Brilho(9, 9, 9, C(140, 255, 210), brilhando ? 130 : 90);
        return d;
    }

    // ------------------------------------------------------------------
    // Serpente de Nove Cabeças (78x66 no desenho aprovado): corpo enrolado
    // no chão e nove pescoços em leque, as cabeças olhando para fora.
    // ------------------------------------------------------------------

    private enum PoseSerpente { Parada, Bote, Sopro }

    private const int SerOX = 4, SerOY = 4;

    private static Desenho SerpenteTela(PoseSerpente pose, int f)
    {
        var d = new Desenho(86, 76, SerOX, SerOY);
        Color32 S = Serpe8, BAR = C(150, 110, 170), PE = C(90, 130, 80), BOCA = C(70, 20, 40);
        d.Ell(39, 55, 25, 8, Dk(S, 0.9f)); d.Ell(39, 50, 19, 7, S);
        d.Lin(22, 56, 56, 56, BAR);
        const int n = 9;
        for (int i = 0; i < n; i++)
        {
            float ang = Mathf.PI * (1.08f + 0.84f * i / (n - 1));
            float bx = 39 + Mathf.Cos(ang) * 10, by = 46;
            float alcance = pose == PoseSerpente.Sopro ? 30f : 32f;
            bool estica = pose == PoseSerpente.Bote && (i == 6 || i == 7);
            if (estica) alcance = 36f;
            float balanco = pose == PoseSerpente.Parada ? Mathf.Sin(i * 1.7f + f * Mathf.PI) * 1.5f : 0f;
            float hx = 39 + Mathf.Cos(ang) * alcance + balanco, hy = 40 + Mathf.Sin(ang) * alcance * 0.95f;
            if (estica) { hx += 4; hy += 9; }
            float mx = (bx + hx) / 2 + Mathf.Cos(ang + 1.3f) * 4, my = (by + hy) / 2 + 2;
            d.Tubo(new float[] { bx, by, mx, my, hx, hy }, 3, 2.2f, i % 2 == 1 ? S : PE);
            int dir = hx >= 39 ? 1 : -1;
            d.Ell(hx + dir * 1.5f, hy, 4, 3, i % 2 == 1 ? Lt(S, 1.1f) : PE);
            d.Set(hx + dir * 2, hy - 1, C(255, 60, 50));
            d.Set(hx + dir * 5, hy + 1, C(240, 240, 220));
            if (pose == PoseSerpente.Parada) d.Set(hx + dir * 4, hy + 3, Tox7);
            else
            {
                // Boca aberta: a mandíbula de baixo cai e mostra o veneno.
                d.Ell(hx + dir * 4, hy + 2.2f, 2f, 1.3f, BOCA, true);
                d.Set(hx + dir * 4, hy + 2.5f, Tox7);
                d.Set(hx + dir * 5.5f, hy + 2f, C(240, 240, 220));
            }
        }
        d.Contorno();
        d.Sombra(39, 62, 28, 3);
        for (int i = 0; i < 6; i++) d.Brilho(20 + i * 8, 63, 3, Tox7, 40);
        if (pose == PoseSerpente.Sopro)
            for (int i = 0; i < n; i++)
            {
                float ang = Mathf.PI * (1.08f + 0.84f * i / (n - 1));
                float hx = 39 + Mathf.Cos(ang) * 30, hy = 40 + Mathf.Sin(ang) * 30 * 0.95f;
                d.Brilho(hx + (hx >= 39 ? 6 : -6), hy + 3, 3.5f, Tox7, 80);
            }
        return d;
    }

    // ------------------------------------------------------------------
    // Ícones dos materiais (16x16)
    // ------------------------------------------------------------------

    private static Tela IconeAlgaAfogado()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 alga = C(46, 110, 58);
        d.Tubo(new float[] { 4, 14, 3, 9, 5, 5, 4, 1 }, 1.6f, 1f, alga);
        d.Tubo(new float[] { 8, 14, 9, 9, 7, 5, 9, 2 }, 1.7f, 1f, Lt(alga, 1.15f));
        d.Tubo(new float[] { 12, 14, 13, 10, 11, 6 }, 1.5f, 1f, Dk(alga, 0.85f));
        d.Ell(8, 14, 6, 1.6f, Lama8);
        d.Set(8, 6, C(170, 230, 170)); d.Set(4, 8, C(170, 230, 170));
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconeEssenciaFatuo()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 vidro = C(190, 225, 230);
        d.Ell(8, 10, 4.5f, 4.5f, vidro, true);
        d.Ell(8, 10.5f, 3.2f, 3.2f, C(140, 250, 215), true);
        d.Ell(7.5f, 10, 1.4f, 1.6f, C(235, 255, 250), true);
        d.Poly(new float[] { 6, 3, 10, 3, 10, 6, 6, 6 }, vidro);
        d.Poly(new float[] { 5.5f, 1, 10.5f, 1, 10.5f, 3, 5.5f, 3 }, C(150, 110, 70));
        d.Set(6, 8, C(255, 255, 255));
        d.Contorno();
        d.Brilho(8, 10, 7, C(140, 255, 210), 60);
        return d.ParaTela();
    }

    private static Tela IconePresaSerpente()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 osso = C(236, 232, 210);
        d.Tubo(new float[] { 4, 2, 7, 7, 9, 11, 12, 14 }, 2.4f, 0.7f, osso);
        d.Ell(4, 2.5f, 2.6f, 2f, Serpe8);
        d.Set(12, 14, Tox7); d.Set(11, 13, Tox7);
        d.Set(6, 5, C(255, 255, 245));
        d.Contorno();
        d.Brilho(12, 14, 3, Tox7, 80);
        return d.ParaTela();
    }
}
#endif
