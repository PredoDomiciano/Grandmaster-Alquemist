#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

// Sexta faixa da masmorra (andares 51-60, fundo do bioma de obsidiana), com
// os desenhos aprovados pelo Pedro em Docs/Bestiario (sprites/ e gerador/mobs.js):
//  - Caranguejo de Obsidiana: andar de lado (2), pinça erguida (1) e pinça
//    esmagando (1). A pinça grande fica do lado da frente (a carapaça);
//  - Espírito de Chama: flutuar (3, a chama tremula) e inchado (1, antes de
//    explodir);
//  - Pássaro Vermelhão (guardião do andar 60): voar (2), bicada (1),
//    rasante (1), monte de cinzas (1, no Renascer) e a pena de fogo;
//  - materiais: Pinça de Obsidiana, Centelha de Chama e Pena do Vermelhão.
// Usa a mesma tela com y para baixo (Desenho) do ArteInimigosFaixa3.
// Chamado pelo menu Ferramentas/Masmorra/Criar Inimigos.
public static partial class ArteInimigos
{
    private static readonly Color32 Obsid6 = C(56, 50, 72);

    private static void CriarFaixa6(int camada, Material material, int ordem, ItemData nucleo, ItemData nucleoMaior,
        ItemData cristal, ItemData cristalMaior, Dictionary<string, ItemData> materiais)
    {
        // Caranguejo de Obsidiana (sozinho, andares 51-59).
        var dc = CaranguejoTela(PoseCaranguejo.Andar, 0);
        float pcX = (20f + CarOX) / dc.W, pcY = (dc.H - (25f + CarOY)) / dc.H;
        var car = Montar("Caranguejo", camada, material, ordem, 0.5f, 0.25f, 4f, 200, out SpriteRenderer srC, Vector3.zero);
        CaixaDeAcerto(srC, new Vector2(2.4f, 1.3f), new Vector2(0.1f, 0.6f));
        var cc = car.AddComponent<InimigoCaranguejo>();
        cc.visual = srC;
        cc.andando = Quadros("Caranguejo", "andar", 2, f => CaranguejoTela(PoseCaranguejo.Andar, f).ParaTela(), pcX, pcY);
        cc.erguendo = Quadros("Caranguejo", "erguer", 1, f => CaranguejoTela(PoseCaranguejo.Ergue, f).ParaTela(), pcX, pcY);
        cc.esmagando = Quadros("Caranguejo", "esmagar", 1, f => CaranguejoTela(PoseCaranguejo.Esmaga, f).ParaTela(), pcX, pcY);
        cc.dano = 16; cc.raioDeteccao = 7.5f; cc.resistenciaRecuo = 0.7f;
        cc.nucleo = nucleo; cc.chanceNucleo = 0.3f; cc.cristal = cristal; cc.chanceCristal = 0.01f;
        cc.extra = materiais["Caranguejo"]; cc.chanceExtra = 0.55f;
        srC.sprite = cc.andando[0];
        SalvarPrefab(car);

        // Espírito de Chama (bando, andares 51-59). Flutua: o desenho fica no
        // alto e a sombra no chão, como o morcego.
        var de = EspiritoTela(false, 0);
        float peX = (11f + EspOX) / de.W, peY = (de.H - (24f + EspOY)) / de.H;
        var esp = Montar("EspiritoChama", camada, material, ordem, 0.25f, 0.2f, 0.4f, 55, out SpriteRenderer srE, new Vector3(0f, 0.6f, 0f));
        CaixaDeAcerto(srE, new Vector2(1f, 1.2f), new Vector2(0f, 0.5f));
        var ce = esp.AddComponent<InimigoEspiritoChama>();
        ce.visual = srE;
        ce.flutuando = Quadros("EspiritoChama", "flutuar", 3, f => EspiritoTela(false, f).ParaTela(), peX, peY);
        ce.inchado = Quadros("EspiritoChama", "inchado", 1, f => EspiritoTela(true, f).ParaTela(), peX, peY);
        ce.brasa = Salvar("EspiritoChama", "brasa", BrasaNoChao().ParaTela(), 0.5f, 0.5f);
        ce.dano = 7; ce.raioDeteccao = 8f;
        ce.nucleo = nucleo; ce.chanceNucleo = 0.1f; ce.cristal = cristal; ce.chanceCristal = 0.004f;
        ce.extra = materiais["EspiritoChama"]; ce.chanceExtra = 0.45f;
        srE.sprite = ce.flutuando[0];
        SombraNoChao(esp, "EspiritoChama", 12, 5, ordem, material);
        SalvarPrefab(esp);

        // Pássaro Vermelhão (guardião do andar 60). Voa: sombra separada.
        var dp = PassaroTela(PosePassaro.Voar, 0);
        float ppX = (34f + PasOX) / dp.W, ppY = (dp.H - (56f + PasOY)) / dp.H;
        var pas = Montar("PassaroVermelhao", camada, material, ordem, 1f, 0.5f, 30f, 1500, out SpriteRenderer srP, Vector3.zero);
        CaixaDeAcerto(srP, new Vector2(3.2f, 3f), new Vector2(0f, 1.9f));
        var cp = pas.AddComponent<InimigoPassaroVermelhao>();
        cp.visual = srP;
        cp.voando = Quadros("PassaroVermelhao", "voar", 2, f => PassaroTela(PosePassaro.Voar, f).ParaTela(), ppX, ppY);
        cp.bicando = Quadros("PassaroVermelhao", "bicada", 1, f => PassaroTela(PosePassaro.Bicada, f).ParaTela(), ppX, ppY);
        cp.rasante = Quadros("PassaroVermelhao", "rasante", 1, f => PassaroTela(PosePassaro.Rasante, f).ParaTela(), ppX, ppY);
        cp.cinzas = Quadros("PassaroVermelhao", "cinzas", 1, f => PassaroTela(PosePassaro.Cinzas, f).ParaTela(), ppX, ppY);
        cp.pena = Salvar("PassaroVermelhao", "pena_fogo", PenaDeFogo().ParaTela(), 0.5f, 0.2f);
        cp.brasa = Salvar("PassaroVermelhao", "brasa", BrasaNoChao().ParaTela(), 0.5f, 0.5f);
        cp.dano = 19; cp.raioDeteccao = 12f; cp.resistenciaRecuo = 0.95f;
        cp.nucleo = nucleoMaior; cp.chanceNucleo = 1f; cp.cristal = cristalMaior; cp.chanceCristal = 0.08f;
        cp.extra = materiais["PassaroVermelhao"]; cp.chanceExtra = 1f;
        srP.sprite = cp.voando[0];
        SombraNoChao(pas, "PassaroVermelhao", 40, 9, ordem, material);
        SalvarPrefab(pas);
    }

    // Sombra no chão para bicho que voa (o desenho sobe, a sombra fica).
    private static void SombraNoChao(GameObject raiz, string bicho, int l, int a, int ordem, Material material)
    {
        var sombra = new GameObject("Sombra");
        sombra.transform.SetParent(raiz.transform, false);
        var sr = sombra.AddComponent<SpriteRenderer>();
        sr.sprite = Salvar(bicho, "sombra", SombraPequena(l, a), 0.5f, 0.5f);
        sr.sortingOrder = ordem - 1;
        if (material != null) sr.sharedMaterial = material;
    }

    // ------------------------------------------------------------------
    // Caranguejo de Obsidiana (40x28 no desenho aprovado). A pinça grande
    // (do lado direito) é a frente: a carapaça segura o golpe de lá.
    // ------------------------------------------------------------------

    private enum PoseCaranguejo { Andar, Ergue, Esmaga }

    private const int CarOX = 4, CarOY = 9;

    private static Desenho CaranguejoTela(PoseCaranguejo pose, int f)
    {
        var d = new Desenho(52, 38, CarOX, CarOY);
        Color32 B = Obsid6, OLHO = C(255, 220, 80), PONTO = C(230, 70, 60), PINCA = C(30, 25, 40);
        int bob = pose == PoseCaranguejo.Andar && f == 1 ? -1 : pose == PoseCaranguejo.Esmaga ? 1 : 0;

        // Pernas: 3 de cada lado; andando de lado, as pontas alternam.
        for (int i = 0; i < 3; i++)
        {
            float a = pose == PoseCaranguejo.Andar ? ((i + f) % 2 == 0 ? 1.2f : -1.2f) : 0f;
            d.Lin(12 + i * 3, 18 + bob, 8 + i * 2 + a, 25, Dk(B, 0.8f));
            d.Lin(26 - i * 3, 18 + bob, 31 - i * 2 - a, 25, Dk(B, 0.8f));
        }

        d.OY += bob;
        // Pinça de trás (pequena).
        d.Lin(12, 15, 7, 12, B, 2);
        d.Ell(5, 11, 3.8f, 3.2f, Lt(B, 1.1f));
        d.Lin(2, 9.5f, 5, 11, PINCA);

        // Carapaça e olhos (virados para a frente).
        d.Ell(19.5f, 15, 11, 7, B);
        d.Lin(18, 9, 19, 6, B); d.Lin(24, 9, 25, 6, B);
        d.Set(19, 5, OLHO); d.Set(25, 5, OLHO); d.Set(20, 5, C(40, 20, 10)); d.Set(26, 5, C(40, 20, 10));
        foreach (Vector2 p in new[] { V(14, 13), V(19, 11), V(24, 13), V(21, 16) }) d.Set(p.x, p.y, PONTO);
        d.LinM(13, 12, 17, 10, C(170, 160, 200));
        d.Lin(26, 19, 29, 18.5f, C(30, 22, 36));   // boca

        // Pinça da frente (grande): parada, erguida ou esmagando o chão.
        if (pose == PoseCaranguejo.Ergue)
        {
            d.Peca(() => { d.Lin(27, 13, 33, 3, B, 2); d.Ell(36, 1, 6, 5, Lt(B, 1.1f)); });
            d.Poly(new float[] { 38, -3, 43, -1, 39, 1 }, Lt(B, 1.1f));         // ponta de cima aberta
            d.Lin(37, 1, 42, 3, PINCA);
            d.Set(34, -1, C(200, 190, 230));
        }
        else if (pose == PoseCaranguejo.Esmaga)
        {
            d.Peca(() => { d.Lin(27, 15, 35, 18, B, 2); d.Ell(39, 20, 6, 4, Lt(B, 1.1f)); });
            d.Lin(35, 21, 44, 21, PINCA);
        }
        else
        {
            d.Peca(() => { d.Lin(27, 15, 32, 12, B, 2); d.Ell(35.5f, 10, 6, 4.8f, Lt(B, 1.1f)); });
            d.Lin(40, 7.5f, 36, 10, PINCA);
            d.Set(33, 8, C(200, 190, 230));
        }
        d.OY -= bob;

        d.Contorno();
        d.Sombra(20, 25, 14, 2.5f);
        if (pose == PoseCaranguejo.Esmaga)
        {
            // Pó e lascas onde a pinça bateu.
            Color32 po = C(150, 140, 160, 170);
            d.Set(33, 23, po); d.Set(45, 22, po); d.Set(47, 20, po); d.Set(31, 21, po); d.Set(44, 24, po);
        }
        return d;
    }

    // ------------------------------------------------------------------
    // Espírito de Chama (22x28 no desenho aprovado).
    // ------------------------------------------------------------------

    private const int EspOX = 4, EspOY = 6;

    private static Desenho EspiritoTela(bool inchado, int f)
    {
        var d = new Desenho(30, 36, EspOX, EspOY);
        Color32 olho = C(90, 30, 20);
        if (inchado)
        {
            // Inchado e quase branco por dentro: vai explodir.
            d.Ell(11, 15, 9, 9, Lava5, true);
            d.Poly(new float[] { 2.5f, 13, 9, -4, 12, 4, 15, -2, 19.5f, 13 }, Lava5);
            d.Ell(11, 16, 6.5f, 6.5f, Lava5b, true);
            d.Ell(11, 17, 3.5f, 3.5f, C(255, 250, 220), true);
            d.Lin(8, 15, 10, 15, olho); d.Lin(12, 15, 14, 15, olho);   // olhos apertados
            d.Ell(11, 19, 1.4f, 1.2f, C(160, 60, 30), true);           // boca aberta
            d.Contorno();
            d.Brilho(11, 14, 13, Lava5, 90);
            return d;
        }
        // A chama tremula: as pontas sobem e descem a cada quadro.
        float p1 = f == 1 ? 2 : 0, p2 = f == 2 ? 2 : 0, ladoX = f == 2 ? -1 : f == 1 ? 1 : 0;
        d.Ell(11, 17, 6.5f, 6.5f, Lava5, true);
        d.Poly(new float[] { 4.5f, 16, 10 + ladoX, 1 + p1, 12, 8, 14 + ladoX, 3 + p2, 17.5f, 16 }, Lava5);
        d.Ell(11, 18, 4, 4.5f, Lava5b, true);
        d.Poly(new float[] { 8, 17, 11 - ladoX, 7 + p2, 14, 17 }, Lava5b);
        d.Set(9, 17, olho); d.Set(13, 17, olho);
        d.Lin(10, 20, 12, 20, C(160, 60, 30));
        d.Contorno();
        d.Brilho(11, 15, 10, Lava5, 60);
        return d;
    }

    // ------------------------------------------------------------------
    // Pássaro Vermelhão (68x60 no desenho aprovado). Olha para a direita.
    // ------------------------------------------------------------------

    private enum PosePassaro { Voar, Bicada, Rasante, Cinzas }

    private const int PasOX = 4, PasOY = 4;

    private static Desenho PassaroTela(PosePassaro pose, int f)
    {
        var d = new Desenho(76, 66, PasOX, PasOY);
        Color32 VE = C(212, 52, 42), OURO = C(240, 190, 80), FOGO = C(255, 150, 50);

        if (pose == PosePassaro.Cinzas)
        {
            // Monte de cinzas com brasas acesas por dentro.
            Color32 cinza = C(96, 88, 88);
            d.Ell(34, 52, 15, 5, cinza);
            d.Ell(32, 48.5f, 10, 4, Lt(cinza, 1.15f));
            d.Ell(36, 46, 5, 2.5f, Lt(cinza, 1.3f));
            foreach (Vector2 p in new[] { V(26, 51), V(30, 49), V(35, 52), V(40, 50), V(33, 47), V(44, 53), V(23, 53) })
            {
                d.Set(p.x, p.y, FOGO); d.Set(p.x + 1, p.y, Lava5b);
            }
            foreach (Vector2 p in new[] { V(30, 44), V(38, 43), V(34, 41) }) d.Set(p.x, p.y, C(140, 130, 125, 200));   // fumaça
            d.Contorno();
            d.Brilho(34, 50, 14, FOGO, 50);
            return d;
        }

        bool rasante = pose == PosePassaro.Rasante, bica = pose == PosePassaro.Bicada;
        bool asaBaixa = pose == PosePassaro.Voar && f == 1;

        // Asa de trás.
        if (rasante) d.Poly(new float[] { 36, 27, 14, 18, 20, 23, 10, 24, 38, 32 }, Dk(VE, 0.72f));
        else if (asaBaixa) d.Poly(new float[] { 34, 29, 54, 46, 52, 40, 60, 42, 50, 34, 56, 31, 40, 33 }, Dk(VE, 0.72f));
        else d.Poly(new float[] { 34, 28, 56, 6, 54, 16, 62, 14, 52, 26, 58, 28, 40, 34 }, Dk(VE, 0.72f));

        // Cauda de três penas com a ponta em fogo (no rasante esticada para trás).
        float[][] pontas = rasante
            ? new[] { new float[] { 2, 26 }, new float[] { 0, 32 }, new float[] { 3, 38 } }
            : new[] { new float[] { 10, 50 + (asaBaixa ? -1 : 0) }, new float[] { 16, 55 }, new float[] { 23, 57 } };
        float rx = rasante ? 24 : 28, ry = rasante ? 32 : 38;
        foreach (float[] p in pontas)
        {
            d.Tubo(new float[] { rx, ry, (rx + p[0]) / 2f, rasante ? (ry + p[1]) / 2f : 44, p[0], p[1] }, 2.2f, 1.2f, VE);
            d.Ell(p[0], p[1], 2.5f, 2.5f, FOGO, true);
        }

        // Pernas (no rasante, recolhidas).
        if (rasante) { d.Lin(32, 36, 28, 38, OURO); d.Lin(35, 36, 31, 39, OURO); }
        else { d.Lin(34, 40, 33, 48, OURO); d.Lin(37, 40, 37, 48, OURO); }

        // Corpo, pescoço e cabeça.
        if (rasante)
        {
            d.Ell(33, 30, 10, 6, VE);
            d.Tubo(new float[] { 38, 28, 44, 25, 49, 24 }, 3.5f, 3f, VE);
            d.Ell(51, 23, 4.5f, 4, VE);
            d.Poly(new float[] { 55, 21.5f, 62, 23.5f, 55, 25.5f }, OURO);
            foreach (Vector2 p in new[] { V(49, 20), V(47, 20.5f), V(51, 19.5f) }) d.Lin(p.x, p.y, p.x - 6, p.y - 2, OURO);
            d.Set(53, 22, C(255, 245, 160)); d.Set(54, 22, C(40, 10, 10));
        }
        else
        {
            d.Ell(33, 33, 9.5f, 8, VE);
            float hx = bica ? 6 : 0, hy = bica ? 5 : 0;
            d.Tubo(new float[] { 37, 27, 41 + hx * 0.5f, 20 + hy * 0.3f, 44 + hx, 15 + hy }, 3.5f, 3f, VE);
            d.Ell(45 + hx, 13 + hy, 4.5f, 4, VE);
            d.Poly(new float[] { 49 + hx, 12 + hy, bica ? 58 + hx : 55 + hx, 14 + hy, 49 + hx, 16 + hy }, OURO);
            foreach (Vector2 p in new[] { V(43, 10), V(41, 9), V(45, 9) }) d.Lin(p.x + hx, p.y + hy, p.x - 3 + hx, p.y - 7 + hy, OURO);
            d.Set(47 + hx, 12 + hy, C(255, 245, 160)); d.Set(48 + hx, 12 + hy, C(40, 10, 10));
        }

        // Asa da frente com as penas douradas.
        if (rasante)
        {
            d.Poly(new float[] { 32, 28, 4, 22, 12, 27, 2, 31, 14, 32, 24, 35 }, VE);
            d.LinM(30, 29, 8, 24, OURO); d.LinM(28, 31, 6, 30, OURO);
        }
        else if (asaBaixa)
        {
            d.Poly(new float[] { 32, 28, 10, 46, 13, 40, 3, 40, 13, 34, 5, 31, 24, 33 }, VE);
            d.LinM(30, 29, 11, 44, OURO); d.LinM(28, 31, 6, 39, OURO); d.LinM(26, 33, 8, 32, OURO);
        }
        else
        {
            d.Poly(new float[] { 32, 28, 6, 4, 10, 15, 2, 17, 12, 25, 4, 30, 24, 35 }, VE);
            d.LinM(30, 29, 8, 6, OURO); d.LinM(28, 31, 4, 18, OURO); d.LinM(26, 33, 6, 30, OURO);
        }

        d.Contorno();
        d.Brilho(33, 30, 18, FOGO, 35);
        if (bica) d.Brilho(57, 19, 5, FOGO, 110);
        foreach (float[] p in pontas) d.Brilho(p[0], p[1], 4, FOGO, 80);
        return d;
    }

    // Pena de fogo da Chuva de Penas (cai de ponta para baixo).
    private static Desenho PenaDeFogo()
    {
        var d = new Desenho(10, 18, 0, 0);
        Color32 VE = C(212, 52, 42);
        d.Poly(new float[] { 5, 1, 8, 7, 5, 13, 2, 7 }, VE);
        d.LinM(5, 2, 5, 12, C(240, 190, 80));
        d.Ell(5, 14, 2.5f, 2.5f, Lava5, true);
        d.Set(5, 14, Lava5b);
        d.Contorno();
        d.Brilho(5, 14, 4, Lava5, 100);
        return d;
    }

    // ------------------------------------------------------------------
    // Ícones dos materiais (16x16)
    // ------------------------------------------------------------------

    private static Tela IconePincaObsidiana()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Ell(7, 9, 5, 4.5f, Lt(Obsid6, 1.15f));
        d.Poly(new float[] { 9, 6, 15, 2, 12, 7 }, Lt(Obsid6, 1.15f));
        d.Lin(10, 9, 15, 7, C(30, 25, 40));
        d.Lin(3, 12, 1, 14, Obsid6, 2);
        d.Set(5, 7, C(200, 190, 230)); d.Set(8, 11, C(230, 70, 60));
        d.Contorno();
        return d.ParaTela();
    }

    private static Tela IconeCentelhaChama()
    {
        var d = new Desenho(16, 16, 0, 0);
        d.Ell(8, 10, 4, 4, Lava5, true);
        d.Poly(new float[] { 4, 9, 7, 1, 8.5f, 5, 10, 2, 12, 9 }, Lava5);
        d.Ell(8, 11, 2.2f, 2.4f, Lava5b, true);
        d.Set(8, 11, C(255, 250, 220));
        d.Contorno();
        d.Brilho(8, 9, 8, Lava5, 60);
        return d.ParaTela();
    }

    private static Tela IconePenaVermelhao()
    {
        var d = new Desenho(16, 16, 0, 0);
        Color32 VE = C(212, 52, 42);
        d.Poly(new float[] { 13, 1, 15, 4, 8, 12, 4, 13, 6, 9 }, VE);
        d.LinM(13, 2, 5, 12, C(240, 190, 80));
        d.Lin(4, 13, 2, 15, C(240, 190, 80));
        d.Set(14, 2, Lava5b); d.Set(12, 1, Lava5);
        d.Contorno();
        d.Brilho(13, 2, 4, Lava5, 80);
        return d.ParaTela();
    }
}
#endif
