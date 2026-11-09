#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

// Segunda faixa da masmorra (andares 11-20), no mesmo estilo dos primeiros
// (3/4, luz de cima/esquerda, contorno escuro, sombra de contato):
//  - Lobo da Névoa: andar (4), agachar (2), bote (2), uivar (2);
//  - Slime de Sangue: pular (4), mirar (2), no ar (1), pousar (2), sombra;
//  - Escorpião Rei de Jade: andar (4), pinças (2), ferrão (preparo 2, golpe 1),
//    cavar (2), monte de terra (2), emergir (2) e o espinho de jade;
//  - Essência de Sangue (drop do slime).
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static void CriarFaixa2(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, System.Collections.Generic.Dictionary<string, ItemData> materiais)
    {
        ItemData essencia = ItemSimples("Essencia de Sangue", "Essência de Sangue", "essencia_sangue",
            Salvar("Icones", "Essencia_Sangue", IconeEssencia(), 0.5f, 0.5f));

        // Lobo da Névoa.
        float plY = 4.5f / 38f;
        var lobo = Montar("Lobo", camada, material, ordem, 0.4f, 0.4f, 2f, 130, out SpriteRenderer srL, Vector3.zero);
        CaixaDeAcerto(srL, new Vector2(2.2f, 1.5f), new Vector2(0.1f, 0.85f));
        var cl = lobo.AddComponent<InimigoLobo>();
        cl.visual = srL;
        cl.andando = Quadros("Lobo", "andar", 4, f => Lobo(PoseLobo.Andar, f), 0.5f, plY);
        cl.agachando = Quadros("Lobo", "agachar", 2, f => Lobo(PoseLobo.Agachar, f), 0.5f, plY);
        cl.bote = Quadros("Lobo", "bote", 2, f => Lobo(PoseLobo.Bote, f), 0.5f, plY);
        cl.uivando = Quadros("Lobo", "uivar", 2, f => Lobo(PoseLobo.Uivar, f), 0.5f, plY);
        cl.dano = 12; cl.raioDeteccao = 7f;
        cl.nucleo = nucleo; cl.chanceNucleo = 0.22f; cl.cristal = cristal; cl.chanceCristal = 0.006f;
        cl.extra = materiais["Lobo"]; cl.chanceExtra = 0.55f;
        srL.sprite = cl.andando[0];
        SalvarPrefab(lobo);

        // Slime de Sangue (o desenho pula; a sombra fica no chão).
        float psY = 3f / 24f;
        var slime = Montar("Slime", camada, material, ordem, 0.42f, 0.35f, 2.5f, 160, out SpriteRenderer srS, Vector3.zero);
        CaixaDeAcerto(srS, new Vector2(1.3f, 1f), new Vector2(0f, 0.55f));
        var cs = slime.AddComponent<InimigoSlime>();
        cs.visual = srS;
        cs.pulando = new[]
        {
            Salvar("Slime", "pular_0", Slime(8f, 4.5f, 0), 0.5f, psY),
            Salvar("Slime", "pular_1", Slime(5.2f, 7.4f, 1), 0.5f, psY),
            Salvar("Slime", "pular_2", Slime(6f, 6.2f, 2), 0.5f, psY),
            Salvar("Slime", "pular_3", Slime(8.6f, 4f, 3), 0.5f, psY),
        };
        cs.mirando = new[]
        {
            Salvar("Slime", "mirar_0", Slime(8.6f, 4f, 0), 0.5f, psY),
            Salvar("Slime", "mirar_1", Slime(9.2f, 3.6f, 1), 0.5f, psY),
        };
        cs.noAr = new[] { Salvar("Slime", "ar_0", Slime(5f, 7.8f, 2), 0.5f, psY) };
        cs.pousando = new[]
        {
            Salvar("Slime", "pousar_0", Slime(10f, 3.2f, 3), 0.5f, psY),
            Salvar("Slime", "pousar_1", Slime(7.2f, 5.2f, 0), 0.5f, psY),
        };
        cs.dano = 11; cs.raioDeteccao = 6.5f;
        cs.nucleo = nucleo; cs.chanceNucleo = 0.12f; cs.cristal = cristal; cs.chanceCristal = 0.004f;
        cs.extra = essencia; cs.chanceExtra = 0.5f;
        srS.sprite = cs.pulando[0];
        var sombra = new GameObject("Sombra");
        sombra.transform.SetParent(slime.transform, false);
        sombra.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        var srSombra = sombra.AddComponent<SpriteRenderer>();
        srSombra.sprite = Salvar("Slime", "sombra", SombraPequena(16, 5), 0.5f, 0.5f);
        srSombra.sortingOrder = ordem - 1;
        if (material != null) srSombra.sharedMaterial = material;
        cs.sombra = sombra.transform;
        SalvarPrefab(slime);

        // Escorpião Rei de Jade (guardião do andar 20).
        float peY = 5.5f / 48f;
        var esc = Montar("Escorpiao", camada, material, ordem, 1f, 0.9f, 20f, 900, out SpriteRenderer srE, Vector3.zero);
        CaixaDeAcerto(srE, new Vector2(3f, 1.8f), new Vector2(0.2f, 1f));
        var ce = esc.AddComponent<InimigoEscorpiao>();
        ce.visual = srE;
        ce.andando = Quadros("Escorpiao", "andar", 4, f => Escorpiao(PoseEscorpiao.Andar, f), 0.5f, peY);
        ce.pincas = Quadros("Escorpiao", "pincas", 2, f => Escorpiao(PoseEscorpiao.Pincas, f), 0.5f, peY);
        ce.ferraoPreparo = Quadros("Escorpiao", "ferrao_preparo", 2, f => Escorpiao(PoseEscorpiao.FerraoPreparo, f), 0.5f, peY);
        ce.ferraoGolpe = Quadros("Escorpiao", "ferrao_golpe", 1, f => Escorpiao(PoseEscorpiao.FerraoGolpe, f), 0.5f, peY);
        ce.cavando = Quadros("Escorpiao", "cavar", 2, f => Escorpiao(PoseEscorpiao.Cavar, f), 0.5f, peY);
        ce.monte = Quadros("Escorpiao", "monte", 2, f => Escorpiao(PoseEscorpiao.Monte, f), 0.5f, peY);
        ce.emergindo = Quadros("Escorpiao", "emergir", 2, f => Escorpiao(PoseEscorpiao.Emergir, f), 0.5f, peY);
        ce.espinho = Salvar("Escorpiao", "espinho", EspinhoJade(), 0.5f, 3f / 24f);
        ce.dano = 18; ce.raioDeteccao = 10f; ce.resistenciaRecuo = 0.92f;
        ce.nucleo = nucleoMaior; ce.chanceNucleo = 1f; ce.cristal = cristalMaior; ce.chanceCristal = 0.06f;
        ce.extra = materiais["Escorpiao"]; ce.chanceExtra = 1f;
        srE.sprite = ce.andando[0];
        SalvarPrefab(esc);
    }

    // Item comum (material), sem efeito ao usar.
    private static ItemData ItemSimples(string arquivo, string nome, string id, Sprite icone)
    {
        string caminho = $"{PastaItens}/{arquivo}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(caminho);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, caminho);
        }
        item.id = id;
        item.itemName = nome;
        item.icon = icone;
        item.isStackable = true;
        item.maxStack = 99;
        EditorUtility.SetDirty(item);
        return item;
    }

    // Gota de sangue espiritual brilhando (16x16).
    private static Tela IconeEssencia()
    {
        var t = new Tela(16, 16);
        t.Volume(8f, 6.5f, 4.5f, 4.5f, C(240, 80, 90), C(190, 30, 50), C(120, 12, 30));
        t.Triangulo(new Vector2(4.2f, 8.5f), new Vector2(11.8f, 8.5f), new Vector2(8f, 15f), C(200, 40, 58));
        t.Triangulo(new Vector2(4.2f, 8.5f), new Vector2(8f, 8.5f), new Vector2(8f, 15f), C(236, 76, 88));
        t.P(6, 8, C(255, 200, 200)); t.P(6, 9, C(255, 200, 200)); t.P(7, 10, C(255, 230, 230));
        t.P(9, 5, C(150, 14, 34)); t.P(10, 4, C(150, 14, 34));
        t.Contorno(C(70, 6, 16));
        return t;
    }

    // ------------------------------------------------------------------
    // Lobo da Névoa (40x38, olhando para a direita, pés em y = 4).
    // O que faz ler como lobo: focinho comprido, orelhas altas, juba no
    // pescoço, peito fundo e barriga fina, pernas compridas, rabo peludo
    // caído e a "sela" escura no lombo.
    // ------------------------------------------------------------------

    private enum PoseLobo { Andar, Agachar, Bote, Uivar }

    private static Tela Lobo(PoseLobo pose, int fase)
    {
        var t = new Tela(40, 38);
        Color32 claro = C(206, 212, 226), medio = C(150, 158, 182), escuro = C(96, 102, 130);
        Color32 sela = C(98, 104, 130), selaClara = C(122, 128, 154);
        Color32 longe = C(78, 84, 110), creme = C(234, 236, 242), pata = C(52, 54, 72), nariz = C(28, 28, 38);
        Color32 olho = C(150, 240, 255), presa = C(250, 250, 240), boca = C(90, 30, 40);

        bool agacha = pose == PoseLobo.Agachar, bote = pose == PoseLobo.Bote, uiva = pose == PoseLobo.Uivar;
        int bob = pose == PoseLobo.Andar ? fase % 2 : 0;
        int sobe = (bote ? 2 : 0) - (agacha ? 3 : 0) + bob;
        int a = pose == PoseLobo.Andar ? new[] { 0, 2, 0, -2 }[fase % 4] : 0;

        // Perna com joelho: coxa até o joelho e canela até a pata (2 px de largura).
        void Perna(int x0, int y0, int xj, int yj, int xp, Color32 cor)
        {
            t.Linha(x0, y0, xj, yj, cor); t.Linha(x0 + 1, y0, xj + 1, yj, cor);
            t.Linha(xj, yj, xp, 4, cor); t.Linha(xj + 1, yj, xp + 1, 4, cor);
            t.Ret(xp - 1, 4, xp + 1, 4, pata);
        }

        int corpo = 15 + sobe;   // altura do meio do corpo

        // Pernas de longe (mais escuras).
        if (bote)
        {
            Perna(11, corpo - 2, 7, 8, 4, longe);
            Perna(27, corpo - 3, 31, 9, 33, longe);
        }
        else if (agacha)
        {
            Perna(11, corpo - 2, 14, 7, 10, longe);
            Perna(27, corpo - 3, 29, 8, 28, longe);
        }
        else
        {
            Perna(11, corpo - 2, 10 - a, 9, 11 - a, longe);
            Perna(27, corpo - 3, 27 + a, 9, 27 + a, longe);
        }

        // Rabo peludo, caído (de lobo), mais baixo agachado e esticado no bote.
        Vector2[] rabo = bote ? new[] { V(9, corpo + 1), V(5, corpo + 1), V(2, corpo) }
            : agacha ? new[] { V(9, corpo), V(6, corpo - 3), V(5, corpo - 6) }
            : uiva ? new[] { V(9, corpo + 1), V(5, corpo - 1), V(4, corpo - 5) }
            : new[] { V(9, corpo + 1), V(6, corpo - 1 + fase % 2), V(4, corpo - 5 + fase % 2) };
        for (int i = 0; i < rabo.Length - 1; i++)
            for (float k = 0f; k <= 1f; k += 0.25f)
            {
                Vector2 p = Vector2.Lerp(rabo[i], rabo[i + 1], k);
                float r = Mathf.Lerp(1.8f, 2.6f, (i + k) / (rabo.Length - 1));
                t.Volume(p.x, p.y, r, r, claro, medio, escuro);
            }
        Vector2 ponta = rabo[rabo.Length - 1];
        t.Elipse(ponta.x, ponta.y - 1f, 1.6f, 1.4f, sela);   // ponta escura

        // Quadril, barriga fina e peito fundo.
        t.Volume(12f, corpo + 0.5f, 4.6f, 4.2f, claro, medio, escuro);
        t.Volume(19f, corpo + 1f, 7f, 3.4f, claro, medio, escuro);
        t.Volume(26f, corpo, 5f, 5.2f, claro, medio, escuro);

        // Sela escura no lombo (as duas fileiras de cima do corpo).
        for (int x = 9; x <= 27; x++)
        {
            int topo = -1;
            for (int y = t.A - 1; y >= 0; y--) if (t.Opaco(x, y)) { topo = y; break; }
            if (topo < corpo) continue;
            t.P(x, topo, x % 3 == 0 ? selaClara : sela);
            t.P(x, topo - 1, sela);
        }

        // Juba no pescoço (tufos para baixo e para a frente).
        int jx = 29, jy = corpo + 3;
        if (agacha) { jx = 30; jy = corpo + 1; }
        if (bote) { jx = 30; jy = corpo + 2; }
        t.Volume(jx, jy, 3.6f, 4.6f, claro, medio, escuro);
        t.P(jx + 3, jy - 3, creme); t.P(jx + 3, jy - 2, creme);

        // Pernas de perto.
        if (bote)
        {
            Perna(13, corpo - 2, 9, 8, 6, medio);
            Perna(28, corpo - 3, 33, 10, 35, medio);
        }
        else if (agacha)
        {
            Perna(13, corpo - 2, 16, 6, 12, medio);
            Perna(28, corpo - 3, 31, 7, 30, medio);
        }
        else
        {
            Perna(13, corpo - 2, 12 + a, 9, 13 + a, medio);
            Perna(28, corpo - 3, 28 - a, 9, 28 - a, medio);
        }

        // Cabeça e focinho comprido. Direção do focinho: à frente, mais baixa
        // agachado (rosnando), para o alto no uivo.
        int hx = 32, hy = corpo + 6;
        Vector2 dir = new Vector2(1f, -0.15f);
        if (agacha) { hx = 33; hy = corpo + 3; dir = new Vector2(1f, -0.3f); }
        if (bote) { hx = 33; hy = corpo + 4; dir = new Vector2(1f, -0.05f); }
        if (uiva) { hx = 31; hy = corpo + 7; dir = new Vector2(0.8f, 1f); }
        dir.Normalize();

        // Orelhas altas (a de longe atrás, mais escura); deitadas no agachar.
        Vector2 orelhaBase = new Vector2(hx - 1.5f, hy + 2f);
        Vector2 orelhaPonta = agacha ? orelhaBase + new Vector2(-4f, 1.5f) : uiva ? orelhaBase + new Vector2(-1.5f, 4.5f) : orelhaBase + new Vector2(-0.5f, 5f);
        t.Triangulo(orelhaBase + new Vector2(-1.5f, 0f), orelhaPonta + new Vector2(-1f, -0.5f), orelhaBase + new Vector2(0.5f, 0f), longe);
        t.Volume(hx, hy, 4.2f, 3.6f, claro, medio, escuro);
        t.Triangulo(orelhaBase, orelhaPonta, orelhaBase + new Vector2(2.2f, 0f), medio);
        t.Linha(Mathf.RoundToInt(orelhaBase.x + 1f), Mathf.RoundToInt(orelhaBase.y + 1f),
            Mathf.RoundToInt((orelhaBase.x + orelhaPonta.x) * 0.5f + 0.5f), Mathf.RoundToInt((orelhaBase.y + orelhaPonta.y) * 0.5f), escuro);

        // Focinho: bolinhas que afinam até o nariz.
        Vector2 inicio = new Vector2(hx + 1.5f, hy - 0.5f) + dir * 0.5f;
        float comprimento = uiva ? 4.5f : 5.5f;
        for (float d = 0f; d <= comprimento; d += 0.5f)
        {
            Vector2 p = inicio + dir * d;
            float r = Mathf.Lerp(2.2f, 1.3f, d / comprimento);
            t.Volume(p.x, p.y, r, r * 0.9f, claro, medio, medio);
        }
        Vector2 fim = inicio + dir * comprimento;
        Vector2 baixo = new Vector2(dir.y, -dir.x);   // perpendicular, lado da boca
        t.P(Mathf.RoundToInt(fim.x + dir.x), Mathf.RoundToInt(fim.y + dir.y), nariz);
        t.P(Mathf.RoundToInt(fim.x), Mathf.RoundToInt(fim.y + 0.6f), nariz);

        bool abreBoca = bote || agacha;
        if (abreBoca)
        {
            // Mandíbula aberta: um vão escuro e as presas.
            for (float d = 1.5f; d <= 5f; d += 0.5f)
            {
                Vector2 p = inicio + dir * d + baixo * 1.3f;
                t.P(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), boca);
            }
            for (float d = 1.5f; d <= 4.5f; d += 0.5f)
            {
                Vector2 p = inicio + dir * d + baixo * (2.6f + (uiva ? 0.6f : 0.3f));
                t.P(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), creme);
            }
            Vector2 presa1 = inicio + dir * 4.2f + baixo * 1.6f;
            t.P(Mathf.RoundToInt(presa1.x), Mathf.RoundToInt(presa1.y), presa);
            Vector2 presa2 = inicio + dir * 2.4f + baixo * 1.6f;
            t.P(Mathf.RoundToInt(presa2.x), Mathf.RoundToInt(presa2.y), presa);
        }
        else if (uiva)
        {
            // Uivo: boca entreaberta (uma linha escura) e o queixo claro embaixo.
            for (float d = 1.5f; d <= 4f; d += 0.5f)
            {
                Vector2 p = inicio + dir * d + baixo * 0.9f;
                t.P(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), boca);
            }
        }
        else
        {
            // Queixo claro e linha da boca.
            for (float d = 1f; d <= 4.5f; d += 0.5f)
            {
                Vector2 p = inicio + dir * d + baixo * 1.2f;
                t.P(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), creme);
            }
        }

        // Olho com sobrancelha escura (olhar de predador) e máscara clara na bochecha.
        int ox = hx + 1, oy = hy + 1;
        t.P(ox, oy, olho);
        if (pose != PoseLobo.Andar) t.P(ox + 1, oy, C(230, 255, 255));
        t.P(ox - 1, oy + 1, escuro); t.P(ox, oy + 1, escuro); t.P(ox + 1, oy + 1, escuro);
        t.P(hx - 1, hy - 1, creme); t.P(hx, hy - 2, creme);

        t.Contorno(C(36, 40, 60));

        // Névoa em volta das patas e do rabo (translúcida, sem contorno).
        for (int i = 0; i < 8; i++)
        {
            int x = 3 + i * 4 + (fase + i) % 2;
            int y = 4 + (i + fase) % 3;
            for (int dx = 0; dx <= 2; dx++)
                if (!t.Opaco(x + dx, y)) t.P(x + dx, y, C(190, 220, 240, 100));
        }
        for (int dx = -2; dx <= 1; dx++)
            if (!t.Opaco(Mathf.RoundToInt(ponta.x) + dx, Mathf.RoundToInt(ponta.y) - 3))
                t.P(Mathf.RoundToInt(ponta.x) + dx, Mathf.RoundToInt(ponta.y) - 3, C(200, 228, 246, 110));

        t.Sombra(20f, 4.5f, 13f, 2.2f);
        return t;
    }

    // ------------------------------------------------------------------
    // Slime de Sangue (24x24, base em y = 3; a sombra é outro sprite)
    // ------------------------------------------------------------------

    private static Tela Slime(float rx, float ry, int fase)
    {
        var t = new Tela(24, 24);
        float cy = 3f + ry;
        Color32 claro = C(236, 72, 84, 235), medio = C(186, 30, 50, 235), escuro = C(122, 14, 32, 240);

        t.Volume(12f, cy, rx, ry, claro, medio, escuro);
        // Base achatada (gruda no chão).
        t.Ret(Mathf.RoundToInt(12f - rx * 0.8f), 3, Mathf.RoundToInt(12f + rx * 0.8f) - 1, 3, escuro);

        // Coração de sangue lá dentro e bolhas subindo.
        t.Volume(12.5f, cy - 0.5f, Mathf.Max(1.5f, rx * 0.38f), Mathf.Max(1.5f, ry * 0.38f),
            C(150, 10, 28), C(112, 6, 20), C(80, 4, 14));
        t.P(9, Mathf.RoundToInt(cy) + (fase % 2), C(255, 150, 160, 240));
        t.P(15, Mathf.RoundToInt(cy - 1) + (fase + 1) % 2, C(255, 150, 160, 240));

        // Brilho molhado em cima à esquerda.
        int topo = Mathf.RoundToInt(cy + ry) - 2;
        t.P(9, topo, C(255, 230, 230)); t.P(10, topo + 1, C(255, 230, 230)); t.P(8, topo - 1, C(255, 190, 190));

        // Olhos.
        int ey = Mathf.RoundToInt(cy + ry * 0.25f);
        t.Ret(10, ey, 10, ey + 1, C(50, 0, 10)); t.Ret(14, ey, 14, ey + 1, C(50, 0, 10));
        t.P(10, ey + 1, C(255, 120, 120));

        t.Contorno(C(66, 6, 16));

        // Pingos no chão quando está amassado.
        if (rx >= 8f)
        {
            t.P(Mathf.RoundToInt(12f - rx) - 1, 3, C(150, 16, 34, 220));
            t.P(Mathf.RoundToInt(12f + rx) + 1, 3, C(150, 16, 34, 220));
        }
        return t;
    }

    // ------------------------------------------------------------------
    // Escorpião Rei de Jade (48x48, olhando para a direita, pés em y = 5)
    // ------------------------------------------------------------------

    private enum PoseEscorpiao { Andar, Pincas, FerraoPreparo, FerraoGolpe, Cavar, Monte, Emergir }

    private static readonly Color32 JadeClaro = C(150, 236, 188), JadeMedio = C(64, 176, 124), JadeEscuro = C(26, 104, 74),
        JadeLonge = C(20, 76, 56), Ouro = C(236, 200, 92), OuroClaro = C(255, 244, 190), Terra = C(150, 112, 76),
        TerraClara = C(186, 146, 100), TerraEscura = C(98, 70, 46);

    private static Tela Escorpiao(PoseEscorpiao pose, int fase)
    {
        var t = new Tela(48, 48);
        if (pose == PoseEscorpiao.Monte)
        {
            MonteDeTerra(t, fase);
            t.Contorno(C(60, 40, 24));
            t.Sombra(24f, 5f, 13f, 2.4f);
            return t;
        }

        int baixa = pose == PoseEscorpiao.Cavar ? 2 + fase : pose == PoseEscorpiao.Emergir ? (fase == 0 ? 3 : 1) : 0;
        int by = 12 - baixa;
        int[] passo = { 0, 1, 0, -1 };

        // Patas de longe (4).
        for (int i = 0; i < 4; i++)
        {
            int lx = 15 + i * 5;
            int dx = pose == PoseEscorpiao.Andar ? passo[(fase + i) % 4] * 2 : 0;
            t.Linha(lx, by, lx + 2 + dx, by + 2, JadeLonge);
            t.Linha(lx + 2 + dx, by + 2, lx + 3 + dx, 5, JadeLonge);
        }

        // Cauda em arco por cima do corpo, terminando no ferrão dourado.
        Vector2[] cauda;
        Vector2 ponta;
        switch (pose)
        {
            case PoseEscorpiao.FerraoPreparo:
                cauda = new[] { V(12, by + 1), V(6, by + 6), V(4, by + 13), V(7, by + 20), V(13, by + 24 + fase), V(18, by + 24 + fase) };
                ponta = V(21, by + 20 + fase);
                break;
            case PoseEscorpiao.FerraoGolpe:
                cauda = new[] { V(12, by + 1), V(8, by + 7), V(12, by + 14), V(20, by + 18), V(28, by + 17), V(34, by + 13) };
                ponta = V(38, by + 8);
                break;
            case PoseEscorpiao.Cavar:
            case PoseEscorpiao.Emergir:
                cauda = new[] { V(12, by + 1), V(7, by + 4), V(7, by + 9), V(11, by + 12), V(16, by + 12) };
                ponta = V(18, by + 9);
                break;
            default:
                int s = pose == PoseEscorpiao.Andar ? fase % 2 : 0;
                cauda = new[] { V(12, by + 1), V(7, by + 5), V(6, by + 11), V(9, by + 17), V(15, by + 20 + s), V(21, by + 19 + s) };
                ponta = V(24, by + 15 + s);
                break;
        }
        Cauda(t, cauda, ponta);

        // Abdômen em placas e cefalotórax.
        t.Volume(13f, by + 0.5f, 4.5f, 3.8f, JadeClaro, JadeMedio, JadeEscuro);
        t.Volume(19.5f, by, 5.5f, 4.3f, JadeClaro, JadeMedio, JadeEscuro);
        t.Volume(28f, by + 0.5f, 7f, 4.6f, JadeClaro, JadeMedio, JadeEscuro);
        foreach (int x in new[] { 16, 22 })
            for (int y = by - 3; y <= by + 3; y++)
                if (t.Opaco(x, y)) t.P(x, y, JadeEscuro);

        // Coroa dourada do Rei e olhos.
        t.Triangulo(V(24, by + 4), V(25.5f, by + 8), V(27, by + 4), Ouro);
        t.Triangulo(V(27, by + 4.5f), V(28.5f, by + 9.5f), V(30, by + 4.5f), Ouro);
        t.Triangulo(V(30, by + 4), V(31.5f, by + 7.5f), V(33, by + 4), Ouro);
        t.P(28, by + 6, C(255, 90, 90)); t.P(25, by + 6, OuroClaro); t.P(31, by + 6, OuroClaro);
        t.P(32, by + 2, C(210, 255, 220)); t.P(34, by + 1, C(210, 255, 220));

        // Pinças: a de longe atrás, a de perto na frente. Abertas, ou fechando
        // e avançando no 2º quadro do ataque.
        bool avanca = pose == PoseEscorpiao.Pincas && fase == 1;
        bool aberta = !avanca;
        int px = avanca ? 39 : 36;
        // Braço de longe (mais alto e escuro) e braço de perto, com cotovelo.
        for (int i = 0; i <= 5; i++) t.Volume(32f + i, by + 3f + i * 0.5f, 1.6f, 1.6f, JadeMedio, JadeEscuro, JadeLonge);
        Pinca(t, px - 1, by + 6, JadeMedio, JadeEscuro, JadeLonge, aberta);
        for (int i = 0; i <= 6; i++) t.Volume(33f + i, by - 1f + (i < 3 ? i : 6 - i) * 0.6f, 1.8f, 1.8f, JadeClaro, JadeMedio, JadeEscuro);
        Pinca(t, px + 1, by + 1, JadeClaro, JadeMedio, JadeEscuro, aberta);

        // Patas de perto.
        for (int i = 0; i < 4; i++)
        {
            int lx = 14 + i * 5;
            int dx = pose == PoseEscorpiao.Andar ? -passo[(fase + i) % 4] * 2 : 0;
            t.Linha(lx, by - 2, lx - 1 + dx, by - 4, JadeMedio);
            t.Linha(lx - 1 + dx, by - 4, lx - 2 + dx, 5, JadeMedio);
        }

        t.Contorno(C(10, 42, 30));

        // Terra voando ao cavar/emergir (sem contorno).
        if (pose == PoseEscorpiao.Cavar || pose == PoseEscorpiao.Emergir)
        {
            int sobe = pose == PoseEscorpiao.Emergir && fase == 0 ? 4 : 0;
            for (int i = 0; i < 9; i++)
            {
                int x = 8 + i * 4 + fase;
                int y = 5 + (i * 3 + fase) % 4 + sobe * (i % 2);
                t.Ret(x, y, x + 1, y + 1, i % 2 == 0 ? Terra : TerraClara);
            }
            t.Ret(6, 4, 41, 5, TerraEscura);
        }

        t.Sombra(26f, 5.5f, 16f, 2.6f);
        return t;
    }

    private static Vector2 V(float x, float y) => new Vector2(x, y);

    // Segmentos da cauda: bolas cada vez mais finas seguindo os pontos.
    private static void Cauda(Tela t, Vector2[] pontos, Vector2 ponta)
    {
        float total = 0f;
        for (int i = 1; i < pontos.Length; i++) total += Vector2.Distance(pontos[i - 1], pontos[i]);
        float andado = 0f;
        for (int i = 1; i < pontos.Length; i++)
        {
            float trecho = Vector2.Distance(pontos[i - 1], pontos[i]);
            for (float d = 0f; d < trecho; d += 1f)
            {
                Vector2 p = Vector2.Lerp(pontos[i - 1], pontos[i], d / trecho);
                float r = Mathf.Lerp(2.7f, 1.7f, (andado + d) / total);
                t.Volume(p.x, p.y, r, r, JadeClaro, JadeMedio, JadeEscuro);
            }
            andado += trecho;
            // Junta entre segmentos.
            t.P(Mathf.RoundToInt(pontos[i].x), Mathf.RoundToInt(pontos[i].y), JadeEscuro);
        }

        // Ferrão: bulbo dourado e agulha.
        Vector2 ultimo = pontos[pontos.Length - 1];
        t.Volume(ultimo.x, ultimo.y, 2.4f, 2.2f, OuroClaro, Ouro, C(170, 130, 50));
        Vector2 dir = (ponta - ultimo).normalized;
        Vector2 lado = new Vector2(-dir.y, dir.x) * 1.4f;
        t.Triangulo(ultimo + lado, ultimo - lado, ponta, Ouro);
        t.Linha(Mathf.RoundToInt(ultimo.x), Mathf.RoundToInt(ultimo.y), Mathf.RoundToInt(ponta.x), Mathf.RoundToInt(ponta.y), OuroClaro);
    }

    private static void Pinca(Tela t, int px, int py, Color32 claro, Color32 medio, Color32 escuro, bool aberta)
    {
        // Palma grossa e duas garras compridas (a de cima maior).
        t.Volume(px, py, 4f, 3f, claro, medio, escuro);
        int abre = aberta ? 2 : 0;
        t.Triangulo(V(px + 1, py + 0.5f), V(px + 1, py + 3f), V(px + 7, py + 1.5f + abre), claro);
        t.Triangulo(V(px + 1, py - 2.5f), V(px + 1, py), V(px + 6, py - 1f - abre), escuro);
        t.P(px - 1, py + 1, OuroClaro);   // brilho de jade polido
    }

    // Monte de terra andando por baixo do chão, com a ponta do ferrão de fora.
    private static void MonteDeTerra(Tela t, int fase)
    {
        t.Volume(24f, 7f + fase * 0.5f, 11f, 4f, TerraClara, Terra, TerraEscura);
        t.Volume(18f, 6f, 5f, 2.4f, TerraClara, Terra, TerraEscura);
        t.Volume(31f, 6f, 4.5f, 2.2f, TerraClara, Terra, TerraEscura);
        t.Linha(20, 8, 23, 10, TerraEscura);
        t.Linha(26, 9, 29, 7, TerraEscura);
        t.P(22, 9, JadeClaro); t.P(28, 8, JadeClaro);   // lascas de jade na terra
        int x = 27 + fase;
        t.Ret(x, 11, x + 1, 13, Ouro);
        t.P(x, 14, OuroClaro);
        // Pedrinhas pulando.
        t.P(12 + fase * 2, 9 + fase, Terra); t.P(36 - fase * 2, 10 - fase, Terra);
    }

    // Espinho de jade que brota do chão (16x24, base em y = 3).
    private static Tela EspinhoJade()
    {
        var t = new Tela(16, 24);
        t.Triangulo(V(8, 22), V(3, 4), V(8, 3), JadeClaro);
        t.Triangulo(V(8, 22), V(13, 4), V(8, 3), JadeEscuro);
        t.Linha(8, 4, 8, 20, JadeMedio);
        t.Triangulo(V(4, 13), V(1, 4), V(5, 4), JadeMedio);
        t.Triangulo(V(12, 11), V(11, 4), V(15, 4), JadeEscuro);
        t.P(6, 15, C(230, 255, 240)); t.P(6, 16, C(230, 255, 240));
        t.Contorno(C(10, 42, 30));
        t.Sombra(8f, 3.5f, 7f, 1.6f);
        return t;
    }
}
#endif
