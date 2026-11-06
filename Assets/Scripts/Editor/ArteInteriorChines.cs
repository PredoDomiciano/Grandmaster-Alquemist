#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Mobília de interior em estilo chinês (16 px por unidade): cama com dossel,
// biombo pintado, mesa baixa com almofadas, pergaminhos, altar com incenso,
// lanterna de papel, armário de laca vermelha, fogão de barro, estante de
// pergaminhos e janela de treliça. PNGs em Assets/Tiles/Art/Interior Chines.
//
// Tudo em vista 3/4: frente iluminada, topo visto de cima (mais claro),
// lateral direita na sombra, sombra de contato no chão e contorno na cor
// escura do próprio objeto (como os tiles do pacote).
public static class ArteInteriorChines
{
    public const string Pasta = "Assets/Tiles/Art/Interior Chines";

    // Paletas de 5 tons (escuro -> claro).
    internal static readonly Color32[] Laca = { C(70, 14, 14), C(112, 24, 22), C(156, 38, 32), C(196, 64, 50), C(230, 110, 84) };
    internal static readonly Color32[] Madeira = { C(46, 28, 18), C(80, 50, 30), C(116, 76, 46), C(152, 106, 66), C(186, 140, 92) };
    internal static readonly Color32[] Seda = { C(40, 64, 92), C(58, 92, 128), C(82, 126, 164), C(118, 162, 196), C(172, 206, 228) };
    internal static readonly Color32[] PapelV = { C(170, 150, 112), C(200, 182, 144), C(224, 210, 174), C(240, 230, 200), C(252, 246, 226) };
    internal static readonly Color32[] Jade = { C(28, 74, 60), C(44, 108, 86), C(66, 146, 114), C(104, 182, 146), C(160, 218, 186) };
    internal static readonly Color32[] Barro = { C(80, 44, 30), C(118, 70, 46), C(156, 100, 66), C(190, 134, 92), C(218, 168, 122) };
    internal static readonly Color32[] Ferro = { C(30, 30, 36), C(48, 48, 56), C(70, 70, 80), C(98, 98, 110), C(136, 136, 150) };
    internal static readonly Color32[] Bronze = { C(70, 48, 22), C(110, 78, 34), C(156, 116, 52), C(200, 160, 76), C(236, 204, 118) };
    internal static readonly Color32 Ouro = C(224, 180, 82);
    internal static readonly Color32 OuroEscuro = C(160, 118, 46);
    internal static readonly Color32 Tinta = C(40, 36, 40);
    private static readonly Color32 TintaClara = C(110, 116, 120);
    internal static readonly Color32 Fogo = C(250, 160, 60);
    internal static readonly Color32 FogoAmarelo = C(255, 218, 110);
    private static readonly Color32 SombraChaoCor = new Color32(20, 12, 8, 80);

    public static void CriarTudo()
    {
        Directory.CreateDirectory(Pasta);
        Salvar("Cama_Dossel", CamaEstrutura());
        Salvar("Cama_Dossel_Frente", CamaFrente());
        Salvar("Biombo", Biombo());
        Salvar("Mesa_Baixa", MesaBaixa());
        Salvar("Almofada", Almofada());
        Salvar("Pergaminho_Paisagem", Pergaminho(false));
        Salvar("Pergaminho_Caligrafia", Pergaminho(true));
        Salvar("Altar", Altar());
        Salvar("Lanterna_Papel", LanternaPapel());
        Salvar("Armario_Laca", ArmarioLaca());
        Salvar("Fogao_Barro", FogaoBarro());
        Salvar("Estante_Pergaminhos", EstantePergaminhos());
        Salvar("Janela_Trelica", JanelaTrelica());
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------
    // Cama com dossel (duas partes: a de trás fica atrás da jogadora e a da
    // frente, com as colunas e o cobertor, por cima dela)
    // ------------------------------------------------------------------

    // Medidas da cama (56x76): a base fica embaixo, o dossel no alto.
    private const int CamaL = 56, CamaA = 76;

    private static Tela CamaEstrutura()
    {
        var t = new Tela(CamaL, CamaA);
        SombraChao(t, 1, 0, 54, 4);

        // Colunas de trás (mais escuras, deslocadas para a direita = fundo).
        Coluna(t, 6, 22, 48, Laca, -1);
        Coluna(t, 50, 22, 48, Laca, -1);

        // Cabeceira de treliça entre as colunas, com moldura.
        Bloco(t, 9, 40, 41, 26, 0, 0, Madeira, 1);
        t.Moldura(9, 40, 41, 26, Madeira[0]);
        for (int x = 12; x < 48; x += 5) { t.LinhaV(x, 42, 22, Madeira[2]); t.LinhaV(x + 1, 42, 22, Madeira[0]); }
        for (int y = 44; y < 64; y += 5) { t.LinhaH(10, y, 39, Madeira[2]); t.LinhaH(10, y - 1, 39, Madeira[0]); }
        Esfera(t, 29, 53, 4, 4, Jade);                                     // medalhão de jade no meio

        // Cortinas de seda presas nas laterais (dobras) com cordão dourado.
        Cortina(t, 9, 26, 68, 7, false);
        Cortina(t, 41, 26, 68, 7, true);
        foreach (int x in new[] { 10, 44 }) { t.Ret(x, 40, 6, 2, Ouro); t.P(x + 2, 38, Ouro); t.P(x + 3, 37, OuroEscuro); }

        // Base: frente esculpida com cravos, borda de cima e lateral direita.
        foreach (int x in new[] { 2, 45 }) { t.Ret(x, 0, 4, 6, Laca[0]); t.LinhaV(x, 0, 6, Laca[1]); }
        Bloco(t, 1, 5, 48, 10, 6, 6, Laca, 2);
        t.Ret(5, 7, 40, 5, Laca[1]);                                        // painel rebaixado
        t.Moldura(5, 7, 40, 5, Ouro);
        for (int x = 9; x < 44; x += 6) t.P(x, 9, Ouro);                    // cravos dourados

        // Colchão (frente fina) e lençol visto de cima, recuando para o fundo.
        Bloco(t, 4, 14, 42, 4, 5, 22, PapelV, 2);

        // Travesseiro cilíndrico chinês, com as pontas bordadas.
        for (int x = 14; x <= 40; x++)
        {
            t.P(x, 37, PapelV[1]); t.P(x, 38, PapelV[3]); t.P(x, 39, PapelV[4]); t.P(x, 40, PapelV[3]); t.P(x, 41, PapelV[2]);
        }
        foreach (int x in new[] { 13, 41 }) { Elipse(t, x, 39, 1, 2, Laca[2]); t.P(x, 39, Ouro); }

        // Dossel: faixa da frente com friso dourado, topo visto de cima e borlas.
        Bloco(t, 0, 68, 50, 6, 6, 2, Laca, 2);
        for (int x = 3; x < 48; x += 7) { t.Ret(x, 70, 4, 2, Ouro); t.P(x + 3, 70, OuroEscuro); }
        t.LinhaH(0, 68, 50, Laca[0]);
        foreach (int x in new[] { 2, 25, 47 }) { t.LinhaV(x, 64, 4, Ouro); t.P(x, 63, Laca[3]); t.P(x, 62, Laca[2]); }
        ContornarCor(t);
        return t;
    }

    private static Tela CamaFrente()
    {
        var t = new Tela(CamaL, CamaA);
        // Colcha bordada sobre a metade da frente do colchão: azul com nuvens
        // douradas, barra vermelha na beirada e dobra clara em cima.
        Bloco(t, 4, 13, 42, 6, 5, 12, Seda, 2);
        for (int x = 4; x < 51; x++)
            for (int y = 13; y < 31; y++)
                if (t.Pegar(x, y).a > 128 && (y == 13 || y == 14)) t.P(x, y, Laca[2]);   // barra vermelha
        for (int x = 9; x < 44; x += 9)                                    // nuvens bordadas
        {
            int y = 24;
            t.Ret(x + 1, y, 5, 2, Ouro);
            t.Ret(x + 2, y + 2, 3, 1, Ouro);
            t.P(x + 5, y, OuroEscuro); t.P(x, y + 1, Ouro);
        }
        t.LinhaH(4, 18, 42, Seda[4]);                                       // dobra da colcha
        // Colunas da frente, cilíndricas, até o dossel.
        Coluna(t, 0, 0, 69, Laca, 0);
        Coluna(t, 47, 0, 69, Laca, 0);
        ContornarCor(t);
        return t;
    }


    // Biombo de quatro folhas em zigue-zague: folhas viradas para a luz claras,
    // as viradas para o outro lado na sombra; topo e base acompanham o ângulo.
    private static Tela Biombo()
    {
        var t = new Tela(48, 40);
        SombraChao(t, 1, 0, 47, 3);
        int[] picos = { 12, 20, 16, 24, 14, 22, 18, 13 };
        for (int f = 0; f < 4; f++)
        {
            int x0 = f * 12;
            bool luz = f % 2 == 0;
            for (int i = 0; i < 12; i++)
            {
                // Folhas pares recuam da esquerda para a direita; ímpares avançam.
                int desloc = luz ? i / 4 : (11 - i) / 4;
                int baseY = 2 + desloc, topoY = 37 + desloc;
                for (int y = baseY; y <= topoY; y++)
                {
                    bool moldura = i < 2 || i > 9 || y < baseY + 4 || y > topoY - 4;
                    Color32 cor;
                    if (moldura) cor = luz ? Laca[i < 2 ? 4 : 3] : Laca[i < 2 ? 2 : 1];
                    else
                    {
                        int px = x0 + i;
                        int alt = picos[(px / 6) % picos.Length] - Mathf.Abs(px % 6 - 3);
                        bool montanha = y < baseY + 4 + alt;
                        bool cume = y > baseY + 4 + alt - 3;
                        cor = montanha ? (cume ? Tinta : TintaClara) : PapelV[luz ? 3 : 1];
                        if (!luz && montanha) cor = cume ? C(30, 26, 30) : C(86, 90, 96);
                        if (i >= 5 && i <= 7 && y >= topoY - 10 && y <= topoY - 8) cor = C(196, 60, 50); // sol
                    }
                    t.P(x0 + i, y, cor);
                }
            }
            t.Ret(x0 + 1, 0, 2, 3, Laca[0]);                               // pezinhos
            t.Ret(x0 + 9, 0, 2, 3, Laca[0]);
        }
        ContornarCor(t);
        return t;
    }

    // Mesa baixa: tampo com grossura e topo veiado, pernas da frente curvas e
    // as de trás (na sombra) aparecendo embaixo; jogo de chá em cima.
    private static Tela MesaBaixa()
    {
        var t = new Tela(40, 22);
        SombraChao(t, 2, 0, 38, 3);
        // Pernas de trás (escuras, mais à direita/acima).
        t.Ret(7, 3, 3, 8, Laca[0]);
        t.Ret(35, 3, 3, 8, Laca[0]);
        // Tampo.
        Bloco(t, 0, 10, 35, 3, 4, 6, Laca, 2);
        for (int y = 13; y < 19; y += 2) for (int x = 2 + (y - 13) * 4 / 6; x < 33 + (y - 13) * 4 / 6; x += 5) t.LinhaH(x, y, 3, Laca[4]);
        // Pernas da frente com pé curvo para fora.
        foreach (int x in new[] { 2, 29 })
        {
            t.Ret(x, 1, 4, 9, Laca[2]);
            t.LinhaV(x, 1, 9, Laca[3]);
            t.LinhaV(x + 3, 1, 9, Laca[1]);
        }
        t.P(1, 1, Laca[2]); t.P(1, 0, Laca[1]); t.P(34, 1, Laca[1]); t.P(34, 0, Laca[0]);
        // Bule de jade (redondo, com tampa e bico) e xícaras vistas de cima.
        Esfera(t, 15, 17, 4, 3, Jade);
        t.Ret(14, 20, 3, 1, Jade[1]); t.P(15, 21, Jade[3]);
        t.P(20, 18, Jade[1]); t.P(21, 19, Jade[2]);
        foreach (int x in new[] { 25, 30 })
        {
            Elipse(t, x, 15, 2, 1, PapelV[3]);
            Elipse(t, x, 16, 2, 1, PapelV[4]);
            t.P(x, 16, C(150, 120, 60));                                   // chá
        }
        ContornarCor(t);
        return t;
    }

    // Almofada fofa: frente estreita, topo inchado com luz e pingentes dourados.
    private static Tela Almofada()
    {
        var t = new Tela(16, 8);
        SombraChao(t, 1, 0, 15, 1);
        Bloco(t, 1, 1, 12, 2, 2, 3, Laca, 2);
        Elipse(t, 7, 4, 4, 1, Laca[4]);                                    // volume do estofado
        t.P(8, 4, Ouro); t.P(7, 4, OuroEscuro);                           // botão
        t.P(0, 1, Ouro); t.P(14, 4, Ouro);                                 // pingentes
        ContornarCor(t);
        return t;
    }

    // Pergaminho de parede: papel na parede, rolos cilíndricos em cima e
    // embaixo e sombra projetada na parede (mostra que ele está à frente dela).
    private static Tela Pergaminho(bool caligrafia)
    {
        var t = new Tela(14, 34);
        for (int y = 2; y < 30; y++) t.P(12, y - 1, new Color32(20, 10, 6, 70));  // sombra na parede
        t.Ret(2, 3, 9, 28, PapelV[3]);
        t.LinhaV(2, 3, 28, PapelV[4]);
        t.LinhaV(10, 3, 28, PapelV[1]);
        if (caligrafia)
        {
            for (int k = 0; k < 4; k++)
            {
                int y = 25 - k * 6;
                t.LinhaH(4, y, 4, Tinta);
                t.LinhaV(6, y - 3, 4, Tinta);
                t.P(4, y - 2, Tinta); t.P(8, y - 1, Tinta);
            }
            t.Ret(8, 5, 2, 2, C(196, 50, 40));                             // carimbo vermelho
        }
        else
        {
            for (int x = 3; x < 10; x++)
            {
                int alt = 9 - Mathf.Abs(x - 6) * 2;
                for (int y = 8; y < 8 + Mathf.Max(1, alt); y++) t.P(x, y, y > 8 + alt - 2 ? Tinta : TintaClara);
            }
            t.LinhaV(8, 18, 6, Tinta);                                     // pinheiro
            t.LinhaH(6, 22, 5, Jade[1]);
            t.LinhaH(7, 24, 3, Jade[2]);
            t.Ret(4, 25, 2, 2, C(196, 60, 50));                            // sol
        }
        // Rolos: cilindros deitados (luz em cima, sombra embaixo) com pontas.
        foreach (int y0 in new[] { 0, 31 })
        {
            t.LinhaH(1, y0 + 2, 11, Madeira[3]);
            t.LinhaH(1, y0 + 1, 11, Madeira[2]);
            t.LinhaH(1, y0, 11, Madeira[1]);
            t.Ret(0, y0, 1, 3, Madeira[0]); t.Ret(12, y0, 1, 3, Madeira[0]);
        }
        t.LinhaV(6, 33, 1, Ouro);                                          // cordão
        ContornarCor(t);
        return t;
    }

    // Altar: móvel com tampo sobressalente de pontas viradas, painel dourado
    // na frente e, em cima, incensário de bronze, velas e pratos de frutas.
    private static Tela Altar()
    {
        var t = new Tela(36, 34);
        SombraChao(t, 1, 0, 35, 3);
        Bloco(t, 2, 0, 28, 17, 4, 4, Laca, 2);
        t.Ret(5, 3, 22, 10, Laca[1]);                                      // painel rebaixado
        t.Moldura(5, 3, 22, 10, Ouro);
        t.LinhaH(6, 11, 20, Laca[0]);                                      // sombra interna em cima
        t.LinhaV(6, 4, 8, Laca[0]);
        for (int x = 9; x < 24; x += 5) { t.P(x, 7, Ouro); t.P(x + 1, 8, OuroEscuro); }
        // Tampo largo, com as pontas levantadas (estilo chinês).
        Bloco(t, 0, 17, 31, 2, 4, 5, Laca, 3);
        t.P(0, 19, Laca[3]); t.P(0, 20, Laca[4]); t.P(34, 24, Laca[2]);
        // Incensário: tripé de bronze redondo com varetas e fumaça.
        Esfera(t, 17, 23, 4, 3, Bronze);
        Elipse(t, 17, 25, 3, 1, Bronze[0]);
        for (int i = 0; i < 3; i++) t.LinhaV(15 + i * 2, 25, 5, Madeira[3]);
        t.P(15, 30, C(220, 220, 220)); t.P(18, 32, C(200, 200, 200)); t.P(16, 33, C(190, 190, 190));
        // Velas (cilindros) e pratos com frutas redondas.
        foreach (int x in new[] { 5, 29 })
        {
            t.Ret(x, 21, 2, 6, C(210, 48, 38)); t.LinhaV(x, 21, 6, C(240, 100, 80));
            t.P(x, 27, Fogo); t.P(x, 28, FogoAmarelo);
        }
        foreach (int x in new[] { 10, 24 })
        {
            Elipse(t, x, 21, 3, 1, PapelV[3]);
            Esfera(t, x - 1, 22, 1, 1, new[] { C(170, 80, 30), C(200, 110, 40), C(230, 140, 60), C(250, 180, 90), C(255, 220, 140) });
            Esfera(t, x + 1, 22, 1, 1, new[] { C(170, 80, 30), C(200, 110, 40), C(230, 140, 60), C(250, 180, 90), C(255, 220, 140) });
            Esfera(t, x, 23, 1, 1, new[] { C(170, 80, 30), C(200, 110, 40), C(230, 140, 60), C(250, 180, 90), C(255, 220, 140) });
        }
        ContornarCor(t);
        return t;
    }

    // Lanterna de chão: caixa de papel com luz por dentro (frente clara,
    // lateral mais escura), tampa e base de laca, haste cilíndrica.
    private static Tela LanternaPapel()
    {
        var t = new Tela(14, 40);
        SombraChao(t, 1, 0, 12, 2);
        Bloco(t, 2, 0, 8, 2, 2, 2, Laca, 1);                               // pé
        for (int y = 2; y < 18; y++) { t.P(5, y, Madeira[3]); t.P(6, y, Madeira[2]); t.P(7, y, Madeira[1]); }
        Bloco(t, 1, 18, 10, 17, 2, 2, PapelV, 3);                          // corpo de papel
        t.Ret(3, 21, 6, 11, C(255, 240, 196));                             // brilho da chama
        t.Ret(4, 24, 4, 5, C(255, 250, 220));
        for (int y = 22; y < 35; y += 4) t.LinhaH(1, y, 10, Madeira[2]);   // varetas
        t.LinhaV(1, 18, 17, Madeira[1]); t.LinhaV(10, 18, 17, Madeira[1]);
        Bloco(t, 0, 35, 12, 2, 2, 2, Laca, 2);                             // tampa
        Bloco(t, 0, 16, 12, 2, 2, 0, Laca, 1);                             // aro de baixo
        ContornarCor(t);
        return t;
    }

    // Armário de laca: caixa em 3/4 com cornija, portas com painéis
    // rebaixados (sombra em cima/esquerda, luz embaixo/direita) e ferragens.
    private static Tela ArmarioLaca()
    {
        var t = new Tela(32, 48);
        SombraChao(t, 1, 0, 31, 3);
        t.Ret(3, 0, 3, 3, Laca[0]); t.Ret(23, 0, 3, 3, Laca[0]);          // pés
        Bloco(t, 1, 2, 27, 40, 3, 3, Laca, 2);
        Bloco(t, 0, 42, 29, 3, 3, 3, Laca, 3);                             // cornija
        t.LinhaH(0, 42, 29, Laca[1]);
        foreach (int x0 in new[] { 3, 15 })
        {
            t.Ret(x0, 5, 11, 34, Laca[2]);
            t.LinhaH(x0, 38, 11, Laca[0]); t.LinhaV(x0, 5, 34, Laca[0]);  // borda interna na sombra
            t.LinhaH(x0, 5, 11, Laca[4]); t.LinhaV(x0 + 10, 5, 34, Laca[3]);
            t.Ret(x0 + 2, 8, 7, 12, Laca[1]);                              // almofadas da porta
            t.Ret(x0 + 2, 23, 7, 12, Laca[1]);
            t.LinhaH(x0 + 2, 19, 7, Laca[0]); t.LinhaH(x0 + 2, 34, 7, Laca[0]);
            t.LinhaH(x0 + 2, 8, 7, Laca[3]); t.LinhaH(x0 + 2, 23, 7, Laca[3]);
        }
        t.Ret(11, 17, 8, 11, Ouro);                                        // espelho da fechadura
        t.Ret(12, 18, 6, 9, OuroEscuro);
        t.Ret(14, 21, 2, 4, Ouro);
        t.LinhaV(18, 17, 11, C(130, 92, 36));
        foreach (int y in new[] { 9, 34 })                                 // dobradiças
        {
            t.Ret(3, y, 3, 2, Ouro); t.P(3, y, C(255, 230, 150));
            t.Ret(23, y, 3, 2, Ouro);
        }
        ContornarCor(t);
        return t;
    }

    // Fogão de barro: bloco de tijolos com topo e lateral, panela de ferro
    // redonda sobre a boca, fornalha acesa na frente e chaminé.
    private static Tela FogaoBarro()
    {
        var t = new Tela(36, 40);
        SombraChao(t, 1, 0, 35, 3);
        Bloco(t, 0, 0, 29, 19, 5, 6, Barro, 2);
        for (int y = 0; y < 19; y += 4)                                    // tijolos da frente
        {
            t.LinhaH(0, y + 3, 29, Barro[1]);
            for (int x = (y / 4 % 2) * 4; x < 29; x += 8) t.LinhaV(x, y, 3, Barro[1]);
        }
        for (int i = 1; i <= 5; i++) for (int y = 0; y < 19; y += 4) t.P(28 + i, y + 3 + i * 6 / 5, Barro[0]); // juntas na lateral
        // Fornalha: boca em arco, escura, com fogo.
        Elipse(t, 12, 7, 5, 4, C(36, 18, 14));
        t.Ret(7, 3, 11, 4, C(36, 18, 14));
        Elipse(t, 12, 5, 3, 2, Fogo);
        t.P(12, 6, FogoAmarelo); t.P(11, 5, FogoAmarelo);
        t.LinhaH(7, 11, 11, Barro[3]);                                     // arco iluminado
        // Panela sobre o topo e chaminé atrás à direita.
        Elipse(t, 14, 23, 9, 3, Barro[0]);                                 // boca no topo
        Esfera(t, 14, 25, 8, 5, Ferro);
        Elipse(t, 14, 29, 5, 1, Ferro[1]);
        t.LinhaH(5, 25, 2, Ferro[3]);
        Bloco(t, 24, 22, 5, 14, 2, 2, Barro, 2);
        Bloco(t, 23, 34, 7, 2, 2, 2, Barro, 1);
        t.P(14, 32, C(230, 230, 230)); t.P(12, 34, C(210, 210, 210)); t.P(15, 36, C(200, 200, 200));
        ContornarCor(t);
        return t;
    }

    // Estante: caixa aberta em 3/4 (fundo escuro), prateleiras com topo, rolos
    // de pergaminho deitados (pontas redondas) e vaso de jade redondo.
    private static Tela EstantePergaminhos()
    {
        var t = new Tela(32, 48);
        SombraChao(t, 1, 0, 31, 3);
        Bloco(t, 1, 0, 27, 44, 3, 3, Madeira, 2);
        t.Ret(4, 3, 21, 38, Madeira[0]);                                   // fundo
        t.LinhaV(4, 3, 38, C(30, 18, 12));                                 // sombra da lateral interna
        foreach (int y0 in new[] { 3, 16, 29 })
        {
            Bloco(t, 3, y0 - 2, 23, 2, 0, 1, Madeira, 3);                  // prateleira com topo
            for (int x = 6; x < 24; x += 4)
            {
                if (y0 == 29 && x > 14) break;
                for (int k = 0; k < 2; k++)
                {
                    int yy = y0 + 2 + k * 3;
                    Elipse(t, x, yy, 1, 1, PapelV[2]);
                    t.P(x - 1, yy + 1, PapelV[4]);
                    t.P(x, yy, PapelV[1]);                                 // miolo enrolado
                    t.P(x + 2, yy, (x + k) % 8 == 2 ? Laca[2] : Seda[2]);  // fita
                }
            }
        }
        Esfera(t, 21, 34, 3, 4, Jade);                                     // vaso
        t.Ret(20, 38, 3, 2, Jade[1]); t.LinhaH(20, 39, 3, Jade[3]);
        Bloco(t, 0, 44, 29, 1, 3, 3, Madeira, 3);                          // tampo de cima
        ContornarCor(t);
        return t;
    }

    // Janela de treliça embutida na parede: vão com sombra em cima e à
    // esquerda (profundidade), papel de arroz claro e peitoril com topo.
    private static Tela JanelaTrelica()
    {
        var t = new Tela(32, 24);
        t.Ret(1, 3, 30, 21, Madeira[2]);
        t.LinhaH(1, 23, 30, Madeira[3]);
        t.Ret(3, 5, 26, 17, PapelV[3]);
        t.LinhaH(3, 21, 26, Madeira[0]);                                   // sombra do vão em cima
        t.LinhaH(3, 20, 26, PapelV[1]);
        t.LinhaV(3, 5, 17, Madeira[0]);
        t.LinhaV(4, 5, 16, PapelV[1]);
        for (int x = 7; x < 29; x += 4) { t.LinhaV(x, 5, 15, Madeira[2]); t.LinhaV(x + 1, 5, 15, Madeira[1]); }
        for (int y = 8; y < 20; y += 4) { t.LinhaH(5, y, 24, Madeira[2]); t.LinhaH(5, y - 1, 24, Madeira[1]); }
        t.Ret(13, 9, 6, 7, PapelV[4]);
        t.Moldura(12, 8, 8, 9, Madeira[1]);
        Bloco(t, 0, 0, 30, 2, 2, 2, Madeira, 2);                           // peitoril
        ContornarCor(t);
        return t;
    }

    // ------------------------------------------------------------------
    // Primitivas
    // ------------------------------------------------------------------

    // Bloco em 3/4: frente (l x a) no tom "tom", topo recuando (dx, dy) um tom
    // acima e lateral direita um tom abaixo; arestas da frente realçadas.
    internal static void Bloco(Tela t, int x, int y, int l, int a, int dx, int dy, Color32[] cor, int tom)
    {
        int claro = Mathf.Min(cor.Length - 1, tom + 1), maisClaro = Mathf.Min(cor.Length - 1, tom + 2), escuro = Mathf.Max(0, tom - 1);
        for (int i = 1; i <= dx; i++)
        {
            int desloc = dy == 0 ? 0 : i * dy / Mathf.Max(1, dx);
            for (int j = 0; j < a; j++) t.P(x + l - 1 + i, y + j + desloc, cor[escuro]);
        }
        for (int j = 0; j < dy; j++)
        {
            int desloc = dx == 0 ? 0 : (j + 1) * dx / Mathf.Max(1, dy);
            for (int i = 0; i < l; i++) t.P(x + i + desloc, y + a + j, cor[claro]);
        }
        t.Ret(x, y, l, a, cor[tom]);
        if (dy > 0) t.LinhaH(x, y + a - 1, l, cor[maisClaro]);              // aresta de cima pegando luz
        t.LinhaV(x, y, a, cor[claro]);
        if (a > 2) t.LinhaH(x, y, l, cor[escuro]);
    }

    // Coluna cilíndrica vertical (3 px): luz na esquerda, sombra na direita.
    internal static void Coluna(Tela t, int x, int y0, int altura, Color32[] cor, int desloc)
    {
        for (int y = y0; y < y0 + altura; y++)
        {
            t.P(x, y, cor[Mathf.Clamp(4 + desloc, 0, 4)]);
            t.P(x + 1, y, cor[Mathf.Clamp(2 + desloc, 0, 4)]);
            t.P(x + 2, y, cor[Mathf.Clamp(1 + desloc, 0, 4)]);
        }
    }

    // Cortina de seda presa: mais larga embaixo, com dobras verticais.
    private static void Cortina(Tela t, int x, int yBaixo, int yAlto, int largura, bool espelhar)
    {
        for (int y = yBaixo; y < yAlto; y++)
        {
            int l = largura + (yAlto - y) / 10;
            for (int i = 0; i < l; i++)
            {
                int k = (i + (y / 6)) % 3;
                int tom = k == 0 ? 3 : k == 1 ? 2 : 1;
                int px = espelhar ? x + largura - 1 - i : x + i;
                t.P(px, y, Seda[tom]);
            }
        }
        int ny = yBaixo + 8;
        t.Ret(espelhar ? x : x, ny, largura, 1, Ouro);                     // laço
    }

    // Volume redondo sombreado como esfera (luz de cima à esquerda).
    internal static void Esfera(Tela t, int cx, int cy, int rx, int ry, Color32[] cor)
    {
        var luz = new Vector3(-0.55f, 0.6f, 0.58f).normalized;
        for (int x = cx - rx; x <= cx + rx; x++)
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                float dx = (x - cx) / (float)Mathf.Max(1, rx), dy = (y - cy) / (float)Mathf.Max(1, ry);
                float d2 = dx * dx + dy * dy;
                if (d2 > 0.95f) continue;
                float l = dx * luz.x + dy * luz.y + Mathf.Sqrt(1 - d2) * luz.z;
                int tom = l > 0.88f ? 4 : l > 0.62f ? 3 : l > 0.32f ? 2 : l > 0.02f ? 1 : 0;
                t.P(x, y, cor[tom]);
            }
    }

    internal static void SombraChao(Tela t, int x0, int y0, int x1, int altura)
    {
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y < y0 + altura; y++)
                if (t.Pegar(x, y).a == 0) t.P(x, y, SombraChaoCor);
    }

    internal static void Elipse(Tela t, int cx, int cy, int rx, int ry, Color32 c)
    {
        for (int x = cx - rx; x <= cx + rx; x++)
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                float dx = (x - cx) / (float)Mathf.Max(1, rx), dy = (y - cy) / (float)Mathf.Max(1, ry);
                if (dx * dx + dy * dy <= 1f) t.P(x, y, c);
            }
    }

    // Contorno na cor escura do próprio objeto (laca -> vinho escuro, madeira
    // -> marrom escuro), como nos tiles do pacote.
    internal static void ContornarCor(Tela t)
    {
        var copia = (Color32[])t.Px.Clone();
        for (int x = 0; x < t.L; x++)
            for (int y = 0; y < t.A; y++)
            {
                if (copia[y * t.L + x].a > 128) continue;
                Color32? escolhido = null;
                int menor = int.MaxValue;
                foreach (var (vx, vy) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (vx < 0 || vy < 0 || vx >= t.L || vy >= t.A) continue;
                    Color32 v = copia[vy * t.L + vx];
                    if (v.a <= 128) continue;
                    int brilho = v.r + v.g + v.b;
                    if (brilho < menor) { menor = brilho; escolhido = v; }
                }
                if (escolhido is Color32 c)
                    t.P(x, y, new Color32((byte)(c.r * 0.32f + 6), (byte)(c.g * 0.32f + 6), (byte)(c.b * 0.34f + 10), 255));
            }
    }

    internal static void Salvar(string nome, Tela t)
    {
        string png = $"{Pasta}/{nome}.png";
        var tex = new Texture2D(t.L, t.A, TextureFormat.RGBA32, false);
        tex.SetPixels32(t.Px);
        tex.Apply();
        File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(png);
        var importador = (TextureImporter)AssetImporter.GetAtPath(png);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.spritePixelsPerUnit = 16;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
        var config = new TextureImporterSettings();
        importador.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        importador.SetTextureSettings(config);
        importador.SaveAndReimport();
    }

    internal static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    internal class Tela
    {
        public readonly int L, A;
        public readonly Color32[] Px;
        public Tela(int l, int a) { L = l; A = a; Px = new Color32[l * a]; }
        public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < L && y < A) Px[y * L + x] = c; }
        public Color32 Pegar(int x, int y) => x >= 0 && y >= 0 && x < L && y < A ? Px[y * L + x] : new Color32(0, 0, 0, 0);
        public void Ret(int x, int y, int l, int a, Color32 c) { for (int i = x; i < x + l; i++) for (int j = y; j < y + a; j++) P(i, j, c); }
        public void Moldura(int x, int y, int l, int a, Color32 c)
        {
            for (int i = x; i < x + l; i++) { P(i, y, c); P(i, y + a - 1, c); }
            for (int j = y; j < y + a; j++) { P(x, j, c); P(x + l - 1, j, c); }
        }
        public void LinhaH(int x, int y, int l, Color32 c) => Ret(x, y, l, 1, c);
        public void LinhaV(int x, int y, int a, Color32 c) => Ret(x, y, 1, a, c);
    }
}
#endif
