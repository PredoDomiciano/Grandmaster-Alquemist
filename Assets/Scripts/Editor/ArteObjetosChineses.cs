#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Objetos de praça, genéricos e de acampamento em estilo chinês, em vista
// 3/4 (tampo/topo visto de cima mais claro, frente iluminada pela esquerda,
// lateral direita na sombra, contorno escuro e sombra de contato no chão).
// Os PNGs vão para Assets/Tiles/Art/Props com prefixo "Chines_", para os
// geradores trocarem os objetos antigos só mudando o nome do arquivo.
public static class ArteObjetosChineses
{
    public const string Pasta = "Assets/Tiles/Art/Props";
    public const string PastaPrefab = "Assets/Prefab/Chines";
    public const string PrefabCaixote = PastaPrefab + "/Caixote.prefab";
    public const string PrefabFeixe = PastaPrefab + "/Feixe_Arroz.prefab";
    public const string PrefabTonel = PastaPrefab + "/Tonel.prefab";

    private static readonly Color32 Contorno = C(34, 22, 18);
    private static readonly Color32 SombraChao = new Color32(20, 28, 18, 90);
    private static readonly Color32[] Madeira = { C(70, 42, 26), C(104, 66, 40), C(140, 92, 56), C(176, 126, 80), C(204, 160, 108) };
    private static readonly Color32[] Pedra = { C(84, 84, 86), C(118, 116, 114), C(150, 148, 142), C(184, 180, 172), C(208, 204, 196) };
    private static readonly Color32[] Vermelho = { C(110, 22, 20), C(160, 34, 30), C(204, 56, 44), C(236, 102, 76) };
    private static readonly Color32[] Palha = { C(132, 96, 40), C(176, 134, 58), C(212, 172, 84), C(236, 206, 120) };
    private static readonly Color32[] Bambu = { C(98, 92, 44), C(140, 128, 62), C(176, 162, 86), C(204, 192, 118) };
    private static readonly Color32[] Ceramica = { C(64, 36, 26), C(102, 58, 36), C(140, 86, 52), C(176, 120, 74) };
    private static readonly Color32[] Folha = { C(30, 66, 46), C(48, 98, 62), C(76, 132, 76), C(120, 172, 98) };
    private static readonly Color32 Ouro = C(226, 182, 84);
    private static readonly Color32 Saco = C(214, 196, 158);
    private static readonly Color32 SacoSombra = C(176, 156, 118);
    private static readonly Color32 Branco = C(236, 230, 214);
    private static readonly Color32[] Fogo = { C(196, 58, 30), C(242, 128, 44), C(255, 196, 84), C(255, 236, 160) };

    [MenuItem("Ferramentas/Casas Chinesas/Desenhar Objetos da Praça e Acampamento")]
    public static void CriarTudo()
    {
        Directory.CreateDirectory(PastaPrefab);
        Salvar("Chines_Banco_Pedra", BancoPedra());
        Salvar("Chines_Mesa_Pedra", MesaPedra());
        Salvar("Chines_Barraca", Barraca());
        Salvar("Chines_Estandarte", Estandarte());
        Salvar("Chines_Vaso_Bonsai", VasoBonsai());
        Salvar("Chines_Caixote", Caixote(false));
        Salvar("Chines_Caixote_Aberto", Caixote(true));
        Salvar("Chines_Tonel", Tonel());
        Salvar("Chines_Saco_Arroz", SacoArroz());
        Salvar("Chines_Cesto_Bambu", CestoBambu());
        Salvar("Chines_Feixe_Arroz", FeixeArroz());
        Salvar("Chines_Tronco_Assento", TroncoAssento());
        SalvarFolha("Chines_Fogueira", new[] { Fogueira(0), Fogueira(1), Fogueira(2) });

        Prefab(PrefabCaixote, "Chines_Caixote", 0.95f, 0.85f);
        Prefab(PrefabFeixe, "Chines_Feixe_Arroz", 0.85f, 0.85f);
        Prefab(PrefabTonel, "Chines_Tonel", 0.95f, 0.75f);
        AssetDatabase.SaveAssets();
        Debug.Log("[Objetos Chineses] Objetos desenhados em " + Pasta);
    }

    // ------------------------------------------------------------------
    // Praça
    // ------------------------------------------------------------------

    // Banco de pedra: tampo (visto de cima), frente, lateral e dois pés.
    private static Tela BancoPedra()
    {
        var t = new Tela(34, 20);
        SombraOval(t, 17, 2, 15, 2);
        Caixa(t, 3, 2, 26, 5, 4, 3, Pedra, 1);                // pés (como um bloco), depois vazamos o meio
        t.Ret(9, 2, 14, 5, new Color32(0, 0, 0, 0));
        SombraOval(t, 16, 3, 7, 1);
        Caixa(t, 1, 7, 28, 4, 4, 3, Pedra, 2);                // tampo
        Contornar(t);
        return t;
    }

    // Mesa de pedra redonda sobre pé cilíndrico.
    private static Tela MesaPedra()
    {
        var t = new Tela(30, 26);
        SombraOval(t, 15, 3, 12, 3);
        Cilindro(t, 15, 2, 4, 2, 10, Pedra);                  // pé
        Cilindro(t, 15, 12, 13, 5, 3, Pedra);                 // tampo grosso
        Elipse(t, 15, 15, 9, 3, Pedra[4]);                    // reflexo no tampo
        Elipse(t, 15, 15, 7, 2, Pedra[3]);
        Contornar(t);
        return t;
    }

    // Barraca de feira: balcão com mercadorias e toldo listrado vermelho e branco.
    private static Tela Barraca()
    {
        var t = new Tela(56, 58);
        SombraOval(t, 28, 3, 25, 3);
        // Postes de trás (na sombra) e da frente.
        foreach (int x in new[] { 10, 50 }) Poste(t, x, 14, 40, Madeira[1]);
        // Balcão: tampo com mercadorias, frente de tábuas, lateral escura.
        Caixa(t, 4, 2, 42, 14, 8, 5, Madeira, 2);
        for (int x = 6; x < 46; x += 6) t.LinhaV(x, 3, 12, Madeira[1]);  // tábuas da frente
        t.Ret(4, 8, 42, 2, Vermelho[1]);                                 // faixa vermelha
        // Mercadorias em cima: repolhos, jarros e um cesto.
        Elipse(t, 12, 19, 3, 2, Folha[2]); t.P(11, 20, Folha[3]);
        Elipse(t, 18, 19, 3, 2, Folha[2]); t.P(17, 20, Folha[3]);
        Cilindro(t, 26, 17, 3, 1, 5, Ceramica);
        Cilindro(t, 33, 17, 3, 1, 4, Ceramica);
        Elipse(t, 41, 19, 4, 2, Bambu[2]); Elipse(t, 41, 20, 3, 1, C(220, 120, 60)); // cesto com laranjas
        foreach (int x in new[] { 4, 44 }) Poste(t, x, 2, 44, Madeira[2]);
        // Toldo inclinado (visto de cima, descendo para a frente) com listras.
        for (int y = 40; y < 54; y++)
        {
            float k = (y - 40) / 13f;
            int recuo = Mathf.RoundToInt(k * 8);
            for (int x = 1 + recuo; x < 55 - (8 - recuo) / 3; x++)
            {
                bool listra = ((x - recuo) / 5) % 2 == 0;
                Color32 cor = listra ? Vermelho[2] : Branco;
                if (k > 0.75f) cor = listra ? Vermelho[3] : C(250, 246, 236);   // parte de cima pega luz
                if (x > 47 + recuo / 2) cor = listra ? Vermelho[1] : C(200, 194, 180); // lado direito na sombra
                t.P(x, y, cor);
            }
        }
        // Barra franjada na frente do toldo.
        for (int x = 1; x < 55; x++)
        {
            t.P(x, 39, ((x / 5) % 2 == 0) ? Vermelho[1] : C(210, 204, 190));
            if (x % 3 == 0) t.P(x, 38, Vermelho[0]);
        }
        Contornar(t);
        return t;
    }

    // Estandarte vermelho com caracteres dourados em um mastro.
    private static Tela Estandarte()
    {
        var t = new Tela(18, 50);
        SombraOval(t, 5, 1, 4, 1);
        t.Ret(3, 0, 3, 50, Madeira[2]);
        t.LinhaV(3, 0, 50, Madeira[3]);
        t.LinhaV(5, 0, 50, Madeira[1]);
        t.Ret(2, 47, 5, 3, Ouro);                                        // ponteira
        // Pano levemente ondulado, mais escuro na dobra.
        for (int y = 18; y < 44; y++)
        {
            int onda = Mathf.RoundToInt(Mathf.Sin(y * 0.35f) * 1f);
            for (int x = 6; x < 16 + onda; x++)
            {
                Color32 cor = x > 13 + onda ? Vermelho[1] : (x < 8 ? Vermelho[3] : Vermelho[2]);
                t.P(x, y, cor);
            }
        }
        t.LinhaH(6, 43, 10, Ouro);
        for (int k = 0; k < 3; k++)                                      // caracteres
        {
            int y = 38 - k * 7;
            t.LinhaH(9, y, 4, Ouro); t.LinhaV(11, y - 3, 4, Ouro); t.P(9, y - 2, Ouro); t.P(12, y - 1, Ouro);
        }
        for (int x = 7; x < 16; x += 2) t.P(x, 17, Ouro);                // franja
        Contornar(t);
        return t;
    }

    // Vaso de bonsai: vaso de cerâmica (3/4) e copinha em nuvem.
    private static Tela VasoBonsai()
    {
        var t = new Tela(18, 20);
        SombraOval(t, 9, 1, 7, 1);
        Caixa(t, 3, 1, 10, 4, 3, 2, Ceramica, 2);
        t.Ret(7, 6, 2, 5, Madeira[1]);                                   // tronquinho
        t.P(9, 9, Madeira[1]); t.P(10, 10, Madeira[1]);
        Elipse(t, 8, 13, 6, 3, Folha[1]); Elipse(t, 7, 14, 4, 2, Folha[2]); Elipse(t, 6, 15, 2, 1, Folha[3]);
        Elipse(t, 13, 10, 3, 2, Folha[1]); t.P(12, 11, Folha[3]);
        Contornar(t);
        return t;
    }

    // ------------------------------------------------------------------
    // Objetos genéricos
    // ------------------------------------------------------------------

    // Caixote de madeira com corda e etiqueta de papel vermelho.
    private static Tela Caixote(bool aberto)
    {
        var t = new Tela(22, 22);
        SombraOval(t, 10, 1, 9, 1);
        Caixa(t, 1, 1, 15, 12, 5, 4, Madeira, 2);
        for (int y = 4; y < 13; y += 4) t.LinhaH(1, y, 15, Madeira[1]);   // tábuas
        t.LinhaV(8, 1, 12, Madeira[0]);                                   // corda
        if (aberto)
        {
            // Tampa aberta: o topo fica escuro (o interior vazio).
            for (int i = 0; i < 4; i++) t.LinhaH(2 + i + 1, 13 + i, 13, Madeira[0]);
        }
        else
        {
            t.Ret(6, 5, 5, 5, Vermelho[2]);                               // etiqueta
            t.P(8, 8, Ouro); t.P(7, 6, Ouro); t.P(9, 6, Ouro);
        }
        Contornar(t);
        return t;
    }

    // Tonel de vinho: cilindro com aros, tampa de papel vermelho amarrada.
    private static Tela Tonel()
    {
        var t = new Tela(18, 24);
        SombraOval(t, 9, 2, 8, 2);
        Cilindro(t, 9, 2, 7, 3, 15, Madeira);
        foreach (int y in new[] { 5, 13 }) for (int x = 2; x <= 16; x++) if (t.Pegar(x, y).a > 0) t.P(x, y, Madeira[0]); // aros
        Elipse(t, 9, 18, 6, 2, Vermelho[2]);                              // papel na boca
        Elipse(t, 8, 19, 3, 1, Vermelho[3]);
        t.LinhaH(3, 17, 13, Madeira[0]);                                  // amarração
        Contornar(t);
        return t;
    }

    // Saco de arroz: corpo estufado com dobras, boca amarrada com franja,
    // etiqueta vermelha com caractere dourado e grãos derramados no chão.
    private static Tela SacoArroz()
    {
        var t = new Tela(18, 19);
        int cx = 9;
        SombraOval(t, cx, 1, 8, 1);
        var tons = new[] { C(140, 118, 84), SacoSombra, Saco, C(236, 222, 190) };
        for (int y = 1; y <= 12; y++)
        {
            float meia = 7f - Mathf.Abs(y - 5.5f) * 0.32f;
            if (y == 1) meia -= 1.5f;
            for (int x = Mathf.RoundToInt(cx - meia); x <= Mathf.RoundToInt(cx + meia - 1); x++)
            {
                float u = (x - cx + 0.5f) / meia;
                int tom = u < -0.55f ? 3 : u < 0.25f ? 2 : u < 0.7f ? 1 : 0;
                if ((x == cx - 3 && y > 2 && y < 11) || (x == cx + 2 && y > 3 && y < 10)) tom = Mathf.Max(0, tom - 1); // dobras
                t.P(x, y, tons[tom]);
            }
        }
        for (int y = 13; y <= 14; y++) for (int x = cx - 2; x <= cx + 1; x++) t.P(x, y, x < cx ? tons[2] : tons[1]);   // pescoço
        t.LinhaH(cx - 3, 13, 6, Madeira[1]);                                // corda
        t.P(cx + 3, 12, Madeira[1]); t.P(cx + 4, 11, Madeira[0]);          // ponta da corda
        for (int x = cx - 3; x <= cx + 2; x++) t.P(x, 15 + (x % 2), x < cx ? tons[3] : tons[2]);   // franja
        t.Ret(cx - 2, 5, 4, 4, Vermelho[2]);                                // etiqueta
        t.LinhaH(cx - 2, 8, 4, Vermelho[3]);
        t.LinhaV(cx, 5, 3, Ouro); t.LinhaH(cx - 1, 6, 3, Ouro);
        foreach (var (x, y) in new[] { (15, 1), (16, 2), (14, 0), (17, 1) }) t.P(x, y, Branco);   // grãos
        Contornar(t);
        return t;
    }

    // Cesto de bambu alto: trançado em xadrez, borda grossa clara, alças e
    // verduras saindo por cima (repolho e rabanetes).
    private static Tela CestoBambu()
    {
        var t = new Tela(22, 22);
        int cx = 11;
        SombraOval(t, cx, 1, 10, 2);
        Cilindro(t, cx, 1, 8, 3, 9, Bambu);
        for (int x = cx - 8; x <= cx + 8; x++)                              // trançado
            for (int y = 1; y < 12; y++)
            {
                Color32 c = t.Pegar(x, y);
                if (c.a == 0) continue;
                if (((x + 20) / 2 + y / 2) % 2 == 0) t.P(x, y, Escurecer(c, 0.82f));
            }
        // Borda (anel claro) e interior escuro.
        Elipse(t, cx, 13, 8, 3, Bambu[3]);
        Elipse(t, cx, 13, 6, 2, C(70, 60, 30));
        // Verduras: repolho verde e dois rabanetes vermelhos com folhas.
        Elipse(t, cx - 2, 15, 3, 2, Folha[2]); t.P(cx - 3, 16, Folha[3]); t.P(cx - 2, 16, Folha[3]);
        foreach (int x in new[] { cx + 2, cx + 4 })
        {
            Elipse(t, x, 14, 1, 1, Vermelho[2]); t.P(x - 1, 15, Vermelho[3]);
            t.P(x, 16, Folha[2]); t.P(x + 1, 17, Folha[3]); t.P(x - 1, 17, Folha[1]);
        }
        // Alças.
        foreach (int lado in new[] { -1, 1 })
        {
            t.P(cx + lado * 9, 11, Bambu[1]); t.P(cx + lado * 9, 12, Bambu[1]); t.P(cx + lado * 8, 13, Bambu[2]);
        }
        Contornar(t);
        return t;
    }

    // Três feixes de arroz em pé, amarrados na cintura, com as espigas
    // douradas caindo para os lados (o de trás mais escuro, dá profundidade).
    private static Tela FeixeArroz()
    {
        var t = new Tela(28, 30);
        SombraOval(t, 14, 2, 12, 2);
        Feixe(t, 14, 6, 21, -1);        // de trás, no meio
        Feixe(t, 8, 1, 20, 0);          // esquerda
        Feixe(t, 20, 1, 20, 0);         // direita
        Contornar(t);
        return t;
    }

    private static void Feixe(Tela t, int cx, int baseY, int altura, int desloc)
    {
        int cintura = baseY + altura * 45 / 100, topo = baseY + altura * 72 / 100;
        for (int y = baseY; y <= topo; y++)
        {
            // Mais aberto embaixo, fino na amarra, abre de novo em cima.
            float meia = y < cintura ? Mathf.Lerp(5f, 2.5f, (y - baseY) / (float)(cintura - baseY)) : Mathf.Lerp(2.5f, 4f, (y - cintura) / (float)(topo - cintura));
            for (int x = Mathf.RoundToInt(cx - meia); x <= Mathf.RoundToInt(cx + meia); x++)
            {
                int tom = x < cx - 1 ? 3 : x > cx + 1 ? 1 : 2;
                if ((x + y) % 3 == 0) tom--;                                   // hastes
                t.P(x, y, Palha[Mathf.Clamp(tom + desloc, 0, 3)]);
            }
        }
        t.LinhaH(cx - 3, cintura, 7, Madeira[1]);                             // amarra
        t.LinhaH(cx - 3, cintura + 1, 7, Madeira[2]);
        // Espigas: sobem e caem para os lados, com grãos claros.
        var grao = C(236, 200, 96);
        var graoClaro = C(252, 230, 150);
        for (int k = -2; k <= 2; k++)
        {
            int x = cx + k, y = topo;
            for (int s = 0; s < 6; s++)
            {
                y += s < 3 ? 1 : 0;
                x += s >= 2 ? (k < 0 ? -1 : k > 0 ? 1 : (s % 2 == 0 ? 1 : 0)) : 0;
                if (s >= 3 && k == 0) y--;
                t.P(x, y, s % 2 == 0 ? Escurecer(grao, desloc < 0 ? 0.8f : 1f) : graoClaro);
            }
        }
    }


    // ------------------------------------------------------------------
    // Acampamento
    // ------------------------------------------------------------------

    // Tronco deitado para sentar: anéis da madeira na ponta e casca.
    private static Tela TroncoAssento()
    {
        var t = new Tela(26, 14);
        SombraOval(t, 13, 1, 12, 1);
        t.Ret(4, 2, 19, 8, Madeira[1]);                                   // casca
        t.LinhaH(4, 9, 19, Madeira[2]);
        t.LinhaH(4, 8, 19, Madeira[3]);                                   // luz em cima
        t.LinhaH(4, 3, 19, Madeira[0]);
        for (int x = 7; x < 22; x += 4) t.P(x, 5, Madeira[0]);
        Elipse(t, 4, 6, 3, 4, Madeira[3]);                                // ponta com anéis
        Elipse(t, 4, 6, 2, 3, Madeira[4]);
        Elipse(t, 4, 6, 1, 1, Madeira[2]);
        Contornar(t);
        return t;
    }

    // Fogueira: anel de pedras, lenha, chamas (3 quadros) e tripé com panela.
    private static Tela Fogueira(int quadro)
    {
        var t = new Tela(32, 44);
        SombraOval(t, 16, 3, 13, 3);
        // Tripé atrás do fogo: duas pernas que se encontram no alto.
        for (int i = 0; i <= 34; i++)
        {
            t.P(5 + i * 11 / 34, 2 + i, Madeira[1]);
            t.P(27 - i * 11 / 34, 2 + i, Madeira[2]);
        }
        t.Ret(15, 36, 3, 2, Madeira[0]);                                  // amarração no topo
        for (int i = 0; i < 10; i++)                                      // pedras em volta
        {
            float a = i / 10f * Mathf.PI * 2f;
            int x = 16 + Mathf.RoundToInt(Mathf.Cos(a) * 10f);
            int y = 5 + Mathf.RoundToInt(Mathf.Sin(a) * 3f);
            Elipse(t, x, y, 2, 2, Pedra[y > 5 ? 2 : 3]);
        }
        t.Ret(9, 5, 14, 2, Madeira[1]);                                   // lenha cruzada
        t.Ret(12, 4, 2, 4, Madeira[2]);
        t.Ret(18, 4, 2, 4, Madeira[2]);
        // Chamas que mudam a cada quadro.
        int[] alturas = quadro == 0 ? new[] { 8, 12, 9 } : quadro == 1 ? new[] { 10, 9, 12 } : new[] { 9, 13, 8 };
        for (int k = 0; k < 3; k++)
        {
            int cx = 12 + k * 4;
            for (int y = 0; y < alturas[k]; y++)
            {
                int meia = Mathf.Max(0, 2 - y / 4);
                for (int x = cx - meia; x <= cx + meia; x++)
                {
                    int tom = y > alturas[k] * 0.7f ? 0 : y > alturas[k] * 0.4f ? 1 : (x == cx ? 3 : 2);
                    t.P(x, 6 + y, Fogo[tom]);
                }
            }
        }
        // Panela pendurada acima das chamas, com corrente até o topo do tripé.
        t.LinhaV(16, 29, 7, Contorno);
        Cilindro(t, 16, 21, 5, 2, 4, new[] { C(40, 40, 46), C(62, 62, 70), C(90, 90, 100), C(120, 120, 132) });
        if (quadro != 1) t.P(14, 31, C(220, 220, 220));                   // vapor
        t.P(18, 32 + quadro, C(200, 200, 200));
        Contornar(t);
        return t;
    }

    // ------------------------------------------------------------------
    // Primitivas em 3/4
    // ------------------------------------------------------------------

    // Bloco em 3/4: frente (l x a), topo recuando (dx, dy) e lateral direita.
    // "tom" é o índice da cor da frente; o topo usa tom+1 e a lateral tom-1.
    private static void Caixa(Tela t, int x, int y, int l, int a, int dx, int dy, Color32[] cor, int tom)
    {
        // Lateral direita.
        for (int i = 1; i <= dx; i++)
        {
            int desloc = i * dy / Mathf.Max(1, dx);
            for (int j = 0; j < a; j++) t.P(x + l - 1 + i, y + j + desloc, cor[Mathf.Max(0, tom - 1)]);
        }
        // Topo.
        for (int j = 0; j < dy; j++)
        {
            int desloc = j * dx / Mathf.Max(1, dy);
            for (int i = 0; i < l; i++) t.P(x + i + desloc, y + a + j, cor[Mathf.Min(cor.Length - 1, tom + 1)]);
        }
        // Frente.
        t.Ret(x, y, l, a, cor[tom]);
        t.LinhaV(x, y, a, cor[Mathf.Min(cor.Length - 1, tom + 1)]);        // aresta clara da esquerda
        t.LinhaH(x, y + a - 1, l, cor[Mathf.Min(cor.Length - 1, tom + 1)]);
    }

    // Cilindro em pé: corpo com luz na esquerda e sombra na direita, tampa oval.
    private static void Cilindro(Tela t, int cx, int y, int rx, int ry, int altura, Color32[] cor)
    {
        for (int h = 0; h <= altura; h++)
        {
            for (int x = cx - rx; x <= cx + rx; x++)
            {
                float u = (x - cx) / (float)rx;
                int tom = u < -0.5f ? 3 : u < 0.2f ? 2 : u < 0.7f ? 1 : 0;
                float dy = Mathf.Sqrt(Mathf.Max(0, 1 - u * u)) * ry;
                t.P(x, y + h - Mathf.RoundToInt(dy) + ry, cor[Mathf.Min(cor.Length - 1, tom)]);
            }
        }
        Elipse(t, cx, y + altura + ry, rx, ry, cor[Mathf.Min(cor.Length - 1, 3)]);
        Elipse(t, cx - 1, y + altura + ry, Mathf.Max(1, rx - 2), Mathf.Max(1, ry - 1), cor[Mathf.Min(cor.Length - 1, 2)]);
    }

    private static void Poste(Tela t, int x, int y, int altura, Color32 cor)
    {
        t.Ret(x, y, 2, altura, cor);
        t.LinhaV(x, y, altura, Escurecer(cor, 1.25f));
    }

    private static void SombraOval(Tela t, int cx, int cy, int rx, int ry)
    {
        for (int x = cx - rx; x <= cx + rx; x++)
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                float dx = (x - cx) / (float)Mathf.Max(1, rx), dy = (y - cy) / (float)Mathf.Max(1, ry);
                if (dx * dx + dy * dy <= 1f && t.Pegar(x, y).a == 0) t.P(x, y, SombraChao);
            }
    }

    private static void Elipse(Tela t, int cx, int cy, int rx, int ry, Color32 c)
    {
        for (int x = cx - rx; x <= cx + rx; x++)
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                float dx = (x - cx) / (float)Mathf.Max(1, rx), dy = (y - cy) / (float)Mathf.Max(1, ry);
                if (dx * dx + dy * dy <= 1f) t.P(x, y, c);
            }
    }

    // Contorno escuro em volta das partes sólidas (a sombra do chão não conta).
    private static void Contornar(Tela t)
    {
        var copia = (Color32[])t.Px.Clone();
        for (int x = 0; x < t.L; x++)
            for (int y = 0; y < t.A; y++)
            {
                if (copia[y * t.L + x].a > 128) continue;
                bool vizinho =
                    (x > 0 && copia[y * t.L + x - 1].a > 128) || (x < t.L - 1 && copia[y * t.L + x + 1].a > 128) ||
                    (y > 0 && copia[(y - 1) * t.L + x].a > 128) || (y < t.A - 1 && copia[(y + 1) * t.L + x].a > 128);
                if (vizinho) t.P(x, y, Contorno);
            }
    }

    private static Color32 Escurecer(Color32 c, float f) =>
        new Color32((byte)Mathf.Min(255, c.r * f), (byte)Mathf.Min(255, c.g * f), (byte)Mathf.Min(255, c.b * f), c.a);

    // ------------------------------------------------------------------
    // Arquivos
    // ------------------------------------------------------------------

    private static void Salvar(string nome, Tela t)
    {
        string png = $"{Pasta}/{nome}.png";
        EscreverPng(png, t.L, t.A, t.Px);
        Importar(png, null);
    }

    // Vários quadros lado a lado num PNG só, recortados como sprites separados.
    private static void SalvarFolha(string nome, Tela[] quadros)
    {
        int l = quadros[0].L, a = quadros[0].A;
        var px = new Color32[l * quadros.Length * a];
        for (int q = 0; q < quadros.Length; q++)
            for (int x = 0; x < l; x++)
                for (int y = 0; y < a; y++)
                    px[y * l * quadros.Length + q * l + x] = quadros[q].Px[y * l + x];

        string png = $"{Pasta}/{nome}.png";
        EscreverPng(png, l * quadros.Length, a, px);
        var fatias = new SpriteMetaData[quadros.Length];
        for (int q = 0; q < quadros.Length; q++)
        {
            fatias[q] = new SpriteMetaData
            {
                name = $"{nome}_{q}",
                rect = new Rect(q * l, 0, l, a),
                alignment = (int)SpriteAlignment.BottomCenter,
                pivot = new Vector2(0.5f, 0f),
            };
        }
        Importar(png, fatias);
    }

    private static void EscreverPng(string png, int l, int a, Color32[] px)
    {
        var tex = new Texture2D(l, a, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    private static void Importar(string png, SpriteMetaData[] fatias)
    {
        AssetDatabase.ImportAsset(png);
        var importador = (TextureImporter)AssetImporter.GetAtPath(png);
        importador.textureType = TextureImporterType.Sprite;
        importador.spritePixelsPerUnit = 16;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
        if (fatias != null)
        {
            importador.spriteImportMode = SpriteImportMode.Multiple;
#pragma warning disable 0618
            importador.spritesheet = fatias;
#pragma warning restore 0618
        }
        else
        {
            importador.spriteImportMode = SpriteImportMode.Single;
            var config = new TextureImporterSettings();
            importador.ReadTextureSettings(config);
            config.spriteAlignment = (int)SpriteAlignment.BottomCenter;
            importador.SetTextureSettings(config);
        }
        importador.SaveAndReimport();
    }

    private static void Prefab(string destino, string nomeSprite, float fracaoLargura, float altura)
    {
        var go = new GameObject(Path.GetFileNameWithoutExtension(destino));
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{Pasta}/{nomeSprite}.png");
        sr.sortingOrder = 5;
        GameObject referencia = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefab/Houses/House_Hay_1_0.prefab");
        SpriteRenderer srRef = referencia != null ? referencia.GetComponent<SpriteRenderer>() : null;
        if (srRef != null) sr.sharedMaterial = srRef.sharedMaterial;
        var caixa = go.AddComponent<BoxCollider2D>();
        caixa.size = new Vector2(sr.sprite.bounds.size.x * fracaoLargura, altura);
        caixa.offset = new Vector2(0f, altura / 2f);
        PrefabUtility.SaveAsPrefabAsset(go, destino);
        Object.DestroyImmediate(go);
    }

    private static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    private class Tela
    {
        public readonly int L, A;
        public readonly Color32[] Px;
        public Tela(int l, int a) { L = l; A = a; Px = new Color32[l * a]; }
        public void P(int x, int y, Color32 c) { if (x >= 0 && y >= 0 && x < L && y < A) Px[y * L + x] = c; }
        public Color32 Pegar(int x, int y) => x >= 0 && y >= 0 && x < L && y < A ? Px[y * L + x] : new Color32(0, 0, 0, 0);
        public void Ret(int x, int y, int l, int a, Color32 c) { for (int i = x; i < x + l; i++) for (int j = y; j < y + a; j++) P(i, j, c); }
        public void LinhaH(int x, int y, int l, Color32 c) => Ret(x, y, l, 1, c);
        public void LinhaV(int x, int y, int a, Color32 c) => Ret(x, y, 1, a, c);
    }
}
#endif
