#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

// Natureza e objetos de exterior em estilo chinês, desenhados em pixel art
// (16 px por unidade): pinheiros com copas em "nuvens", ameixeira florida,
// bambuzal, arbustos, capim, pedras de jardim, poço com telhado de telhas,
// poste com lanterna de papel, placa com caracteres, jarro e rocha minerável.
// Gera PNGs em Assets/Tiles/Art/Natureza Chinesa e prefabs (com colisão e,
// nas árvores e rochas, os mesmos scripts de corte/mineração) em
// Assets/Prefab/Chines.
public static class ArteNaturezaChinesa
{
    public const string PastaArte = "Assets/Tiles/Art/Natureza Chinesa";
    public const string PastaPrefab = "Assets/Prefab/Chines";

    public const string Pinheiro = PastaPrefab + "/Pinheiro.prefab";
    public const string PinheiroJovem = PastaPrefab + "/Pinheiro_Jovem.prefab";
    public const string Ameixeira = PastaPrefab + "/Ameixeira.prefab";
    public const string Bambuzal = PastaPrefab + "/Bambuzal.prefab";
    public const string Poco = PastaPrefab + "/Poco_Chines.prefab";
    public const string Poste = PastaPrefab + "/Poste_Lanterna.prefab";
    public const string Placa = PastaPrefab + "/Placa_Chinesa.prefab";
    public const string Rocha = PastaPrefab + "/Rocha_Mineravel.prefab";
    public const string Mato = PastaPrefab + "/Mato_Alto.prefab";
    public const string MatoFlorido = PastaPrefab + "/Mato_Florido.prefab";

    // Sprites soltos (arbustos, capim, pedras, jarro).
    public const string ArbustoRedondo = PastaArte + "/Arbusto_Redondo.png";
    public const string Azaleia = PastaArte + "/Azaleia.png";
    public const string BambuBaixo = PastaArte + "/Bambu_Baixo.png";
    public const string Capim = PastaArte + "/Capim.png";
    public const string PedraJardim = PastaArte + "/Pedra_Jardim.png";
    public const string Pedrinhas = PastaArte + "/Pedrinhas.png";
    public const string Jarro = PastaArte + "/Jarro.png";

    private const string ArvoreBase = "Assets/Prefab/Props/Tree_Emerald_1_0 (3).prefab";
    private const string RochaBase = "Assets/Prefab/Props/Rock_Brown_6_0 (120).prefab";

    // Paleta.
    private static readonly Color32 Contorno = C(30, 24, 22);
    internal static readonly Color32[] Folha = { C(26, 58, 44), C(40, 86, 58), C(62, 118, 72), C(98, 154, 88), C(146, 192, 116) };
    private static readonly Color32[] FolhaBambu = { C(46, 92, 48), C(76, 134, 62), C(118, 172, 78), C(170, 208, 110) };
    private static readonly Color32[] Tronco = { C(48, 32, 26), C(78, 52, 38), C(110, 76, 54), C(140, 102, 74) };
    internal static readonly Color32[] Flor = { C(132, 48, 84), C(184, 78, 112), C(226, 124, 154), C(246, 174, 194), C(255, 226, 234) };
    private static readonly Color32[] Pedra = { C(70, 72, 80), C(104, 108, 116), C(140, 144, 150), C(178, 182, 186) };
    private static readonly Color32[] Telha = { C(34, 38, 46), C(58, 66, 78), C(82, 92, 106), C(116, 128, 142) };
    private static readonly Color32[] Madeira = { C(58, 36, 22), C(96, 60, 34), C(136, 88, 50), C(176, 122, 74) };
    private static readonly Color32 Vermelho = C(196, 44, 36);
    private static readonly Color32 VermelhoLuz = C(240, 104, 70);
    private static readonly Color32 Ouro = C(224, 180, 82);
    private static readonly Color32 Agua = C(40, 66, 96);
    private static readonly Color32 Ferro = C(58, 58, 64);
    // Paletas de 5 tons (escuro -> claro) para os volumes sombreados.
    private static readonly Color32[] PedraV = { C(58, 60, 68), C(90, 94, 102), C(126, 130, 136), C(162, 166, 170), C(198, 200, 202) };
    private static readonly Color32[] CeramicaV = { C(62, 34, 24), C(100, 58, 36), C(140, 86, 52), C(178, 120, 76), C(210, 156, 106) };
    private static readonly Color32[] VermelhoV = { C(104, 20, 18), C(150, 32, 28), C(196, 48, 38), C(232, 92, 66), C(255, 150, 110) };

    // Vento do quadro que está sendo desenhado (ArteBalancoArvores). Fora da
    // animação fica desligado e os desenhos saem parados. Cada parte (camada,
    // bolha, colmo, lâmina) mexe com a sua própria fase; "altura" vai de 0 na
    // base a 1 no topo, e a sequência de sorteios não muda entre os quadros.
    internal static bool ComVento;
    internal static float FaseVento;

    internal static float VentoExato(float altura, int parte, float forca)
    {
        return ComVento ? Mathf.Sin(FaseVento + parte * 0.85f) * forca * (0.3f + altura * 0.7f) : 0f;
    }

    internal static int Vento(float altura, int parte, float forca) => Mathf.RoundToInt(VentoExato(altura, parte, forca));

    [MenuItem("Ferramentas/Casas Chinesas/Desenhar Natureza e Objetos")]
    public static void CriarTudo()
    {
        Directory.CreateDirectory(PastaArte);
        Directory.CreateDirectory(PastaPrefab);

        string pinheiro = Salvar("Pinheiro", DesenharPinheiro(64, 88, 4));
        string pinheiroJovem = Salvar("Pinheiro_Jovem", DesenharPinheiro(48, 64, 3));
        string ameixeira = Salvar("Ameixeira", DesenharAmeixeira());
        string bambuzal = Salvar("Bambuzal", DesenharBambu(40, 96, 5));

        Salvar("Arbusto_Redondo", DesenharArbusto(false));
        Salvar("Azaleia", DesenharArbusto(true));
        Salvar("Bambu_Baixo", DesenharBambu(24, 36, 3));
        Salvar("Capim", DesenharCapim());
        Salvar("Pedra_Jardim", DesenharPedraJardim());
        Salvar("Pedrinhas", DesenharPedrinhas());
        Salvar("Jarro", DesenharJarro());

        string poco = Salvar("Poco_Chines", DesenharPoco());
        string poste = Salvar("Poste_Lanterna", DesenharPoste());
        string placa = Salvar("Placa_Chinesa", DesenharPlaca());
        string rocha = Salvar("Rocha_Mineravel", DesenharRocha());

        PrefabArvore(pinheiro, Pinheiro, 0.9f);
        PrefabArvore(pinheiroJovem, PinheiroJovem, 0.7f);
        PrefabArvore(ameixeira, Ameixeira, 0.8f);
        PrefabArvore(bambuzal, Bambuzal, 1.4f);
        PrefabSolido(poco, Poco, 0.85f, 1.3f);
        PrefabSolido(poste, Poste, 0.5f, 0.5f);
        PrefabSolido(placa, Placa, 0.8f, 0.5f);
        PrefabRocha(rocha);
        PrefabMato(Salvar("Mato_Alto", DesenharMato(false)), Mato);
        PrefabMato(Salvar("Mato_Florido", DesenharMato(true)), MatoFlorido);

        AssetDatabase.SaveAssets();
        Debug.Log("[Natureza Chinesa] Árvores, arbustos e objetos desenhados em " + PastaArte);
    }

    // ------------------------------------------------------------------
    // Árvores
    // ------------------------------------------------------------------

    // Pinheiro chinês: tronco cilíndrico torto e copas achatadas em camadas.
    // Cada camada é feita de várias "bolhas" de folhagem iluminadas pela
    // esquerda/cima (como as árvores do pacote), com o topo da camada mais claro
    // (visto de cima, em 3/4) e uma faixa de sombra embaixo.
    internal static Tela DesenharPinheiro(int l, int a, int camadas)
    {
        var t = new Tela(l, a);
        var rnd = new System.Random(l * 7 + a);
        int meio = l / 2;
        int altTronco = (int)(a * 0.70f);

        SombraChao(t, meio, 2, l / 3, 3);
        Tronco3D(t, meio, altTronco, 4.5f, 1.5f, 2f);

        for (int i = 0; i < camadas; i++)
        {
            float k = i / (float)(camadas - 1);
            int cy = (int)Mathf.Lerp(a * 0.42f, a - 10, k);
            int lado = i % 2 == 0 ? -1 : 1;
            int cx = meio + (i == camadas - 1 ? 0 : lado * (int)(l * 0.12f)) + Vento(k, i, 2f);
            int rx = (int)Mathf.Lerp(l * 0.36f, l * 0.25f, k);
            int ry = Mathf.Max(5, (int)(a * 0.08f));

            // Galho cilíndrico do tronco até a camada.
            Galho(t, meio, cy - 6, cx, cy - 2, 3);
            CamadaDeFolhas(t, cx, cy, rx, ry, Folha, rnd);
        }

        ContornarCor(t);
        return t;
    }

    // Camada achatada de folhagem: sombra por baixo, fileira de trás mais
    // escura e fileira da frente com bolhas iluminadas.
    private static void CamadaDeFolhas(Tela t, int cx, int cy, int rx, int ry, Color32[] cor, System.Random rnd)
    {
        // Sombra que a camada faz no próprio tronco/galhos (parte de baixo).
        Elipse(t, cx, cy - ry / 2, rx - 2, Mathf.Max(2, ry / 2), cor[0]);

        int n = Mathf.Max(3, rx / 5);
        // Fileira de trás (mais alta e um pouco mais escura: fica mais longe).
        for (int i = 0; i < n; i++)
        {
            float u = n == 1 ? 0 : i / (float)(n - 1);
            int bx = cx + Mathf.RoundToInt(Mathf.Lerp(-rx + ry, rx - ry, u)) + Vento(0.5f, i + 3, 1.2f);
            Bolha(t, bx, cy + ry / 2 + rnd.Next(0, 2), ry + 1, Mathf.Max(3, ry - 1), cor, rnd, -1);
        }
        // Fileira da frente (mais baixa, mais larga, com luz).
        for (int i = 0; i < n; i++)
        {
            float u = n == 1 ? 0 : (i + 0.5f) / n;
            int bx = cx + Mathf.RoundToInt(Mathf.Lerp(-rx + ry / 2, rx - ry / 2, u)) + Vento(0.7f, i + 6, 1.4f);
            Bolha(t, bx, cy - rnd.Next(0, 2), ry + 2, ry, cor, rnd, 0);
        }
    }

    // Ameixeira (meihua) florida: tronco e galhos cilíndricos e copa feita de
    // tufos de flores iluminados (luz em cima à esquerda, sombra embaixo).
    private static Tela DesenharAmeixeira()
    {
        var t = new Tela(64, 76);
        var rnd = new System.Random(7);

        SombraChao(t, 32, 2, 18, 3);
        Tronco3D(t, 32, 28, 4f, 2.5f, 1.5f);
        Galho(t, 31, 26, 18, 46, 4);
        Galho(t, 31, 26, 45, 44, 4);
        Galho(t, 18, 46, 10, 58, 3);
        Galho(t, 18, 46, 26, 62, 3);
        Galho(t, 45, 44, 53, 58, 3);
        Galho(t, 45, 44, 38, 64, 3);
        Galho(t, 31, 26, 32, 54, 3);

        // Tufos de trás primeiro (mais escuros), depois os da frente.
        int[,] tras = { { 22, 62, 9 }, { 40, 64, 9 }, { 32, 66, 8 } };
        int[,] frente = { { 11, 56, 9 }, { 52, 56, 9 }, { 21, 48, 9 }, { 44, 47, 9 }, { 32, 54, 10 }, { 26, 60, 7 }, { 39, 59, 7 } };
        for (int g = 0; g < tras.GetLength(0); g++) Bolha(t, tras[g, 0], tras[g, 1], tras[g, 2], tras[g, 2] - 2, Flor, rnd, -1);
        for (int g = 0; g < frente.GetLength(0); g++) Bolha(t, frente[g, 0], frente[g, 1], frente[g, 2], frente[g, 2] - 2, Flor, rnd, 0);

        // Pontas de galho aparecendo entre as flores e pétalas soltas.
        for (int n = 0; n < 40; n++)
        {
            int x = 4 + rnd.Next(56), y = 40 + rnd.Next(32);
            if (t.Pegar(x, y).a > 128 && rnd.NextDouble() < 0.5) t.P(x, y, Flor[4]);
        }
        for (int n = 0; n < 10; n++)
        {
            t.P(16 + rnd.Next(32), rnd.Next(4), Flor[rnd.Next(2, 4)]);
        }

        ContornarCor(t);
        return t;
    }

    // Bambu: colmos cilíndricos com nós, uma fileira de trás mais escura (dá
    // profundidade), touceira na base com sombra e folhas finas em leque.
    internal static Tela DesenharBambu(int l, int a, int colmos)
    {
        var t = new Tela(l, a);
        var rnd = new System.Random(l * 31 + a);
        SombraChao(t, l / 2, 2, l / 2 - 2, 3);

        // Colmos de trás: mais finos e escuros, entre os da frente.
        var escuro = new[] { C(30, 64, 36), C(46, 92, 48), C(64, 116, 56), C(86, 140, 66) };
        for (int i = 0; i < colmos - 1; i++)
        {
            int x = 3 + i * (l - 8) / Mathf.Max(1, colmos - 1) + (l - 8) / Mathf.Max(1, colmos - 1) / 2;
            int altura = a - rnd.Next(a / 6, a / 3);
            Colmo(t, x, 3, altura, escuro, 2, i + 5);
        }

        var alturas = new int[colmos];
        for (int i = 0; i < colmos; i++)
        {
            int x = 3 + i * (l - 8) / Mathf.Max(1, colmos - 1);
            alturas[i] = a - rnd.Next(0, a / 4) - 4;
            Colmo(t, x, 1, alturas[i], FolhaBambu, 3, i);
        }

        // Touceira: brotos e folhas secas na base.
        for (int x = 1; x < l - 1; x++)
        {
            int h = 1 + (int)(Mathf.Abs(Mathf.Sin(x * 1.7f)) * 3);
            for (int y = 0; y < h; y++) if (t.Pegar(x, y).a < 128) t.P(x, y, y == h - 1 ? FolhaBambu[2] : FolhaBambu[0]);
        }

        // Contorno só nos colmos; as folhas vêm depois, finas e sem contorno
        // (com contorno elas viravam "quadradinhos").
        ContornarCor(t);

        for (int i = 0; i < colmos; i++)
        {
            int x = 3 + i * (l - 8) / Mathf.Max(1, colmos - 1);
            int altura = alturas[i];
            for (int y = altura / 2; y < altura; y += 7)
            {
                for (int lado = -1; lado <= 1; lado += 2)
                {
                    if ((y / 7 + i + (lado > 0 ? 1 : 0)) % 3 == 0) continue; // nem todo nó tem folha dos dois lados
                    // Folhas do lado direito ficam na sombra.
                    Color32 luz = lado < 0 ? FolhaBambu[3] : FolhaBambu[2];
                    Color32 sombra = lado < 0 ? FolhaBambu[1] : FolhaBambu[0];
                    for (int folha = 0; folha < 3; folha++)
                    {
                        float angulo = (20f + folha * 22f + (y % 5) * 2f + VentoExato(1f, y + folha, 14f)) * Mathf.Deg2Rad;
                        int comprimento = 8 - folha;
                        for (int s = 1; s <= comprimento; s++)
                        {
                            int fx = x + 1 + CurvaColmo(y, altura, i) + Mathf.RoundToInt(lado * Mathf.Cos(angulo) * s);
                            int fy = y - Mathf.RoundToInt(Mathf.Sin(angulo) * s);
                            bool meioDaFolha = s > 1 && s < comprimento - 1;
                            t.P(fx, fy, meioDaFolha ? luz : sombra);
                            if (meioDaFolha) t.P(fx, fy - 1, sombra);
                        }
                    }
                }
            }
        }
        return t;
    }

    // O colmo só enverga no alto: a base fica presa na touceira.
    private static int CurvaColmo(int y, int altura, int parte)
    {
        float k = y / (float)Mathf.Max(1, altura);
        return Mathf.RoundToInt(VentoExato(1f, parte, 3f) * k * k);
    }

    // Colmo cilíndrico: luz na esquerda, sombra na direita, nós marcados.
    private static void Colmo(Tela t, int x, int y0, int altura, Color32[] cor, int largura, int parte)
    {
        for (int y = y0; y < altura; y++)
        {
            bool no = (y - y0) % 12 == 11;
            int curva = CurvaColmo(y, altura, parte);
            for (int i = 0; i < largura; i++)
            {
                int tom = largura == 2 ? (i == 0 ? 2 : 1) : (i == 0 ? 3 : i == 1 ? 2 : 1);
                t.P(x + i + curva, y, no ? cor[0] : cor[tom]);
            }
            if (no) t.P(x - 1 + curva, y, cor[0]);
        }
    }

    // ------------------------------------------------------------------
    // Arbustos, capim e pedras
    // ------------------------------------------------------------------

    // Arbusto: bolhas de folhagem (trás mais escuro, frente iluminada) e,
    // na azaleia, flores com luz e sombra.
    internal static Tela DesenharArbusto(bool florido)
    {
        var t = new Tela(32, 22);
        var rnd = new System.Random(florido ? 5 : 3);
        SombraChao(t, 16, 2, 14, 2);
        Bolha(t, 10 + Vento(0.7f, 0, 1.3f), 12, 7, 6, Folha, rnd, -1);
        Bolha(t, 21 + Vento(0.7f, 2, 1.3f), 13, 7, 6, Folha, rnd, -1);
        Bolha(t, 7 + Vento(0.4f, 4, 1.3f), 7, 6, 5, Folha, rnd, 0);
        Bolha(t, 16 + Vento(0.6f, 6, 1.3f), 9, 8, 6, Folha, rnd, 0);
        Bolha(t, 25 + Vento(0.4f, 1, 1.3f), 7, 6, 5, Folha, rnd, 0);
        if (florido)
        {
            for (int n = 0; n < 14; n++)
            {
                int x = 4 + rnd.Next(24) + Vento(0.6f, n, 1.3f), y = 5 + rnd.Next(12);
                if (t.Pegar(x, y).a < 128) continue;
                t.P(x, y, Flor[3]);
                t.P(x + 1, y, Flor[2]);
                t.P(x, y - 1, Flor[1]);
                t.P(x + 1, y - 1, Flor[0]);
            }
        }
        ContornarCor(t);
        return t;
    }


    // Moita de mato alto: lâminas de trás escuras, da frente claras com ponta
    // iluminada, abrindo em leque a partir da base, e sombra no chão.
    internal static Tela DesenharMato(bool florido)
    {
        var t = new Tela(22, 20);
        var rnd = new System.Random(florido ? 41 : 17);
        SombraChao(t, 11, 2, 9, 2);
        for (int i = 0; i < 9; i++)                                       // fundo
        {
            int x0 = 4 + i * 14 / 8;
            Lamina(t, x0, 11 + rnd.Next(6), (x0 - 11) * 0.5f + rnd.Next(-1, 2) + VentoExato(1f, i, 3f), Folha[1], Folha[0]);
        }
        for (int i = 0; i < 7; i++)                                       // frente
        {
            int x0 = 5 + i * 12 / 6;
            Lamina(t, x0, 7 + rnd.Next(5), (x0 - 11) * 0.7f + rnd.Next(-1, 2) + VentoExato(1f, i + 4, 3.5f), Folha[3], Folha[2]);
        }
        for (int x = 4; x < 18; x++) if (t.Pegar(x, 2).a > 128) t.P(x, 2, Folha[0]);   // base sombreada
        if (florido)
        {
            for (int n = 0; n < 5; n++)
            {
                int x = 5 + rnd.Next(12) + Vento(1f, n, 2f), y = 9 + rnd.Next(7);
                if (t.Pegar(x, y).a < 128) continue;
                Color32 cor = n % 2 == 0 ? C(246, 240, 222) : C(250, 214, 104);
                t.P(x, y, cor); t.P(x + 1, y, cor); t.P(x, y + 1, cor); t.P(x, y - 1, Folha[0]);
            }
        }
        ContornarCor(t);
        return t;
    }

    // Lâmina de capim: sai da base e curva para o lado, afinando na ponta.
    private static void Lamina(Tela t, int x0, int altura, float curva, Color32 luz, Color32 sombra)
    {
        for (int s = 0; s < altura; s++)
        {
            float k = s / (float)altura;
            int x = x0 + Mathf.RoundToInt(curva * k * k);
            int y = 2 + s;
            t.P(x, y, k > 0.85f ? Folha[4] : luz);
            if (k < 0.55f) t.P(x + 1, y, sombra);
        }
    }
    internal static Tela DesenharCapim()
    {
        var t = new Tela(16, 12);
        int[] base_ = { 2, 4, 6, 8, 10, 12, 13 };
        int[] alt = { 7, 10, 8, 11, 9, 7, 5 };
        for (int i = 0; i < base_.Length; i++)
        {
            int inclina = i < 3 ? -1 : i > 4 ? 1 : 0;
            for (int y = 0; y < alt[i]; y++)
            {
                int x = base_[i] + (inclina * y) / 4 + Vento(y / (float)alt[i], i, 2.2f);
                t.P(x, y, y > alt[i] - 3 ? Folha[4] : y > alt[i] / 2 ? Folha[3] : Folha[2]);
            }
        }
        return t;
    }

    // Pedra de jardim (estilo Taihu): volumes arredondados empilhados, cada um
    // sombreado como esfera, com furos fundos (escuros, com a borda de baixo
    // pegando luz, o que mostra a espessura da pedra).
    private static Tela DesenharPedraJardim()
    {
        var t = new Tela(24, 34);
        SombraChao(t, 12, 2, 10, 2);
        int[,] volumes = { { 12, 9, 10, 8 }, { 10, 18, 8, 7 }, { 14, 25, 7, 6 }, { 11, 30, 5, 4 } };
        for (int v = 0; v < volumes.GetLength(0); v++)
        {
            Bolha(t, volumes[v, 0], volumes[v, 1], volumes[v, 2], volumes[v, 3], PedraV, null, 0);
        }
        int[,] furos = { { 15, 12, 2 }, { 8, 19, 2 }, { 15, 25, 1 }, { 10, 7, 1 } };
        for (int f = 0; f < furos.GetLength(0); f++)
        {
            Furo(t, furos[f, 0], furos[f, 1], furos[f, 2]);
        }
        ContornarCor(t);
        return t;
    }

    private static Tela DesenharPedrinhas()
    {
        var t = new Tela(16, 10);
        SombraChao(t, 8, 1, 7, 1);
        Bolha(t, 5, 4, 4, 3, PedraV, null, 0);
        Bolha(t, 11, 3, 3, 2, PedraV, null, -1);
        Bolha(t, 8, 6, 2, 2, PedraV, null, 0);
        ContornarCor(t);
        return t;
    }

    // Rocha minerável: matacão com um volume principal, um bloco menor na
    // frente, base achatada no chão e rachaduras.
    private static Tela DesenharRocha()
    {
        var t = new Tela(24, 20);
        SombraChao(t, 12, 2, 11, 2);
        Bolha(t, 13, 9, 10, 8, PedraV, null, 0);
        Bolha(t, 7, 6, 6, 5, PedraV, null, 0);
        for (int x = 0; x < t.L; x++) if (t.Pegar(x, 1).a > 128) { t.P(x, 1, PedraV[0]); t.P(x, 2, PedraV[1]); }  // apoio no chão
        t.LinhaGrossa(15, 5, 18, 11, PedraV[0], 1);
        t.LinhaGrossa(16, 5, 19, 11, PedraV[3], 1);   // borda clara da rachadura
        t.LinhaGrossa(6, 7, 8, 9, PedraV[0], 1);
        ContornarCor(t);
        return t;
    }

    // Jarro de cerâmica torneado: cada fatia é sombreada como um cilindro e a
    // boca aparece vista de cima (elipse), com tampa de pano vermelho amarrada.
    private static Tela DesenharJarro()
    {
        var t = new Tela(18, 24);
        int cx = 9;
        SombraChao(t, cx, 1, 8, 1);
        // Vidrado marrom-escuro (5 tons) com reflexo forte à esquerda.
        var vidrado = new[] { C(42, 24, 18), C(74, 40, 26), C(110, 62, 36), C(150, 92, 54), C(214, 170, 120) };
        for (int y = 1; y <= 15; y++)
        {
            // Perfil: base estreita, barriga larga, ombro e pescoço.
            float k = (y - 1) / 14f;
            float meia = y <= 2 ? 4.5f : 3.5f + Mathf.Sin(Mathf.Clamp01((k - 0.05f) / 0.9f) * Mathf.PI) * 4.3f;
            if (y >= 13) meia = Mathf.Lerp(5.5f, 3.5f, (y - 13) / 2f);
            for (int x = Mathf.RoundToInt(cx - meia); x <= Mathf.RoundToInt(cx + meia - 1); x++)
            {
                float u = (x - cx + 0.5f) / meia;
                int tom = u < -0.6f ? 2 : u < 0.1f ? 3 : u < 0.6f ? 2 : 1;
                if (u > 0.82f) tom = 0;
                t.P(x, y, vidrado[tom]);
            }
        }
        for (int y = 4; y <= 11; y++) t.P(cx - 4, y, vidrado[4]);            // reflexo do vidrado
        t.P(cx - 3, 12, vidrado[4]); t.P(cx - 3, 3, vidrado[4]);
        t.LinhaH(cx - 5, 12, 10, vidrado[1]);                                 // linha do ombro
        // Etiqueta de papel com caractere.
        t.Ret(cx - 1, 6, 4, 5, C(236, 222, 186));
        t.LinhaV(cx + 2, 6, 5, C(196, 176, 136));
        t.LinhaH(cx - 1, 9, 3, C(40, 30, 30)); t.LinhaV(cx, 7, 3, C(40, 30, 30));
        // Boca larga e tampa de pano vermelho amarrada com barbante.
        t.Ret(cx - 3, 16, 6, 1, vidrado[1]);
        Elipse(t, cx, 18, 5, 2, Vermelho);
        Elipse(t, cx - 1, 19, 3, 1, VermelhoLuz);
        t.LinhaH(cx - 4, 17, 8, C(120, 24, 20));
        for (int x = cx - 5; x <= cx + 4; x += 3) t.P(x, 16, Vermelho);       // pontas do pano
        t.LinhaH(cx - 4, 16, 8, C(200, 180, 130));                            // barbante
        ContornarCor(t);
        return t;
    }


    // ------------------------------------------------------------------
    // Poço, poste e placa
    // ------------------------------------------------------------------

    // Poço em 3/4: mureta cilíndrica de tijolos de pedra (luz na esquerda,
    // sombra na direita), boca oval vista de cima com água, postes, sarilho
    // com corda e balde, e telhadinho com a água da frente grande, a de trás
    // estreita e a ponta direita na sombra.
    private static Tela DesenharPoco()
    {
        var t = new Tela(48, 60);
        int cx = 24, rx = 15, ry = 5, alt = 13, y0 = 2;
        SombraChao(t, cx + 2, 3, 20, 3);

        // Corpo do cilindro.
        for (int x = cx - rx; x <= cx + rx; x++)
        {
            float u = (x - cx) / (float)rx;
            int baseY = y0 + ry - Mathf.RoundToInt(Mathf.Sqrt(Mathf.Max(0, 1 - u * u)) * ry);
            int tom = u < -0.55f ? 3 : u < 0.1f ? 2 : u < 0.6f ? 1 : 0;
            for (int y = baseY; y < baseY + alt; y++)
            {
                int fila = (y - baseY) / 4;
                bool junta = (y - baseY) % 4 == 3 || ((x + fila * 3) % 7 == 0);
                t.P(x, y, junta ? PedraV[Mathf.Max(0, tom - 1)] : PedraV[tom]);
            }
        }
        // Borda de cima (anel) e a água.
        int cy = y0 + ry + alt;
        Elipse(t, cx, cy, rx, ry, PedraV[3]);
        Elipse(t, cx - 1, cy + 1, rx - 1, ry - 1, PedraV[4]);
        Elipse(t, cx, cy, rx - 3, ry - 2, PedraV[1]);                   // parede interna
        Elipse(t, cx, cy - 1, rx - 4, ry - 3, Agua);
        t.LinhaH(cx - 6, cy - 1, 4, C(90, 130, 170));                   // reflexo

        // Postes (cilíndricos) e sarilho com corda e balde.
        foreach (int px in new[] { cx - rx + 2, cx + rx - 4 })
        {
            for (int y = cy - 2; y < 46; y++)
            {
                t.P(px, y, Madeira[3]); t.P(px + 1, y, Madeira[2]); t.P(px + 2, y, Madeira[1]);
            }
        }
        t.Ret(cx - rx + 2, 38, rx * 2 - 3, 3, Madeira[2]);               // sarilho (frente)
        t.LinhaH(cx - rx + 2, 41, rx * 2 - 3, Madeira[3]);               // topo do sarilho
        t.LinhaH(cx - rx + 2, 38, rx * 2 - 3, Madeira[1]);
        t.Ret(cx - 3, 37, 6, 5, Madeira[1]);                            // corda enrolada
        for (int y = 37; y < 42; y += 2) t.LinhaH(cx - 3, y, 6, C(196, 170, 120));
        t.LinhaV(cx, 26, 11, C(160, 136, 96));                           // corda
        t.Ret(cx - 3, 22, 7, 4, Madeira[2]);                            // balde
        t.LinhaV(cx - 3, 22, 4, Madeira[3]);
        t.LinhaV(cx + 3, 22, 4, Madeira[0]);
        Elipse(t, cx, 26, 3, 1, Madeira[1]);
        t.LinhaH(cx - 3, 24, 7, Ferro);

        // Telhadinho.
        int beiral = 44, cume = 54;
        for (int x = 2; x < 46; x++)
        {
            float d = Mathf.Abs(x - 23.5f) / 22f;
            int levante = Mathf.RoundToInt(Mathf.Pow(d, 3f) * 4f);
            bool pontaDireita = x > 38;
            // Água da frente (telhas em colunas, mais claras no alto).
            for (int y = beiral + levante; y <= cume - (int)(d * 6); y++)
            {
                int k = x % 4;
                int tom = k == 0 ? 3 : k == 3 ? 0 : (y > cume - 4 ? 3 : 2);
                if (pontaDireita) tom = Mathf.Max(0, tom - 1);
                t.P(x, y, Telha[tom]);
            }
            t.P(x, beiral + levante - 1, Telha[0]);                     // espessura do beiral
            t.P(x, beiral + levante - 2, C(24, 26, 32));
        }
        // Água de trás (vista por cima da cumeeira, estreita e clara).
        for (int x = 10; x < 38; x++)
            for (int y = cume + 1; y <= cume + 3; y++)
                t.P(x, y, Telha[(x % 4 == 0) ? 2 : 3]);
        t.Ret(9, cume - 1, 30, 2, Telha[0]);                            // cumeeira
        t.LinhaH(9, cume + 1, 30, Telha[3]);
        t.P(8, cume + 1, Telha[1]); t.P(39, cume + 1, Telha[1]);
        t.P(7, cume + 2, Telha[1]); t.P(40, cume + 2, Telha[1]);        // pontas viradas
        t.Ret(22, cume + 2, 4, 3, Ouro);
        t.P(22, cume + 4, C(255, 230, 150));

        ContornarCor(t);
        return t;
    }

    // Poste de madeira em base de pedra (bloco em 3/4) com lanterna de papel
    // redonda sombreada pendurada na travessa.
    private static Tela DesenharPoste()
    {
        var t = new Tela(26, 58);
        SombraChao(t, 13, 2, 9, 2);
        Bloco(t, 6, 1, 10, 4, 3, 2, PedraV, 2);                         // base
        for (int y = 5; y < 50; y++)                                     // poste cilíndrico
        {
            t.P(10, y, Madeira[3]); t.P(11, y, Madeira[2]); t.P(12, y, Madeira[2]); t.P(13, y, Madeira[1]);
            if (y % 9 == 0) t.P(12, y, Madeira[1]);
        }
        Bloco(t, 2, 47, 19, 2, 2, 2, Madeira, 2);                       // travessa com topo e lateral
        t.P(2, 51, Madeira[2]); t.P(20, 51, Madeira[2]);                // pontas levantadas

        // Lanterna: corpo sombreado como esfera achatada, aros dourados e borla.
        t.LinhaV(18, 42, 5, C(40, 28, 22));
        Bolha(t, 18, 35, 5, 6, VermelhoV, null, 0);
        for (int y = 30; y <= 40; y += 3) for (int x = 13; x <= 23; x++) if (t.Pegar(x, y).a > 128 && (x - 18) % 3 == 0) t.P(x, y, VermelhoV[1]);
        t.Ret(15, 41, 7, 1, Ouro); t.LinhaH(16, 42, 5, C(160, 118, 46));
        t.Ret(15, 28, 7, 1, Ouro); t.LinhaH(16, 27, 5, C(160, 118, 46));
        t.LinhaV(18, 23, 4, Ouro);
        t.P(17, 23, C(160, 118, 46));

        ContornarCor(t);
        return t;
    }

    // Placa de madeira em 3/4: quadro com espessura (lateral direita e topo
    // aparecendo), moldura vermelha, telhadinho com topo visível e postes.
    private static Tela DesenharPlaca()
    {
        var t = new Tela(32, 34);
        SombraChao(t, 15, 2, 12, 2);
        foreach (int px in new[] { 5, 22 })
        {
            for (int y = 1; y < 20; y++) { t.P(px, y, Madeira[3]); t.P(px + 1, y, Madeira[1]); }
        }
        // Lateral (espessura) do quadro, à direita e em cima.
        for (int i = 1; i <= 2; i++)
        {
            t.LinhaV(26 + i, 12 + i, 16, C(110, 26, 22));
        }
        t.Ret(1, 12, 26, 16, Vermelho);
        t.LinhaV(1, 12, 16, VermelhoLuz);
        t.LinhaH(1, 12, 26, C(120, 24, 20));
        t.Ret(3, 14, 22, 12, Madeira[2]);
        t.LinhaH(3, 25, 22, Madeira[1]);                                // sombra da moldura no painel
        t.LinhaV(24, 14, 12, Madeira[1]);
        for (int k = 0; k < 3; k++)
        {
            int cx = 6 + k * 7;
            t.LinhaH(cx, 22, 4, Ouro);
            t.LinhaV(cx + 1, 16, 6, Ouro);
            t.LinhaH(cx, 19, 4, Ouro);
            t.P(cx + 3, 17, Ouro);
            t.P(cx + 2, 16, C(160, 118, 46));                           // sombra do relevo
        }
        // Telhadinho: frente + topo visto de cima + ponta direita na sombra.
        t.Ret(0, 28, 30, 2, Telha[1]);
        t.LinhaH(0, 27, 30, Telha[0]);
        for (int y = 30; y < 33; y++) for (int x = 1 + (y - 30); x < 31 - (y - 30) / 2; x++) t.P(x, y, Telha[x > 27 ? 1 : (x % 4 == 0 ? 2 : 3)]);
        t.P(0, 30, Telha[2]); t.P(29, 30, Telha[1]);

        ContornarCor(t);
        return t;
    }

    // Furo fundo de pedra: buraco escuro e lábio de baixo iluminado.
    private static void Furo(Tela t, int cx, int cy, int r)
    {
        Circulo(t, cx, cy, r, PedraV[0]);
        t.P(cx, cy + r, C(30, 32, 38));
        t.LinhaH(cx - r, cy - r - 1, r * 2 + 1, PedraV[4]);
    }

    // Bloco em 3/4: frente (l x a), topo recuando (dx, dy) mais claro e
    // lateral direita mais escura.
    private static void Bloco(Tela t, int x, int y, int l, int a, int dx, int dy, Color32[] cor, int tom)
    {
        for (int i = 1; i <= dx; i++)
        {
            int desloc = i * dy / Mathf.Max(1, dx);
            for (int j = 0; j < a; j++) t.P(x + l - 1 + i, y + j + desloc, cor[Mathf.Max(0, tom - 1)]);
        }
        for (int j = 0; j < dy; j++)
        {
            int desloc = j * dx / Mathf.Max(1, dy);
            for (int i = 0; i < l; i++) t.P(x + i + desloc, y + a + j, cor[Mathf.Min(cor.Length - 1, tom + 1)]);
        }
        t.Ret(x, y, l, a, cor[tom]);
        t.LinhaV(x, y, a, cor[Mathf.Min(cor.Length - 1, tom + 1)]);
    }


    // ------------------------------------------------------------------
    // Ferramentas de desenho
    // ------------------------------------------------------------------

    // Bolha de folhagem/flores sombreada como uma esfera, luz vindo de cima à
    // esquerda (igual às árvores do pacote): 5 tons, com pontilhado na troca de
    // tom, folhinhas de textura e, quando a bolha fica na frente de outra, uma
    // borda escura separando as duas. "desloc" -1 escurece (bolhas de trás).
    internal static void Bolha(Tela t, int cx, int cy, int rx, int ry, Color32[] cor, System.Random rnd, int desloc)
    {
        var luz = new Vector3(-0.55f, 0.6f, 0.58f).normalized;
        for (int x = cx - rx; x <= cx + rx; x++)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                float dx = (x - cx) / (float)Mathf.Max(1, rx);
                float dy = (y - cy) / (float)Mathf.Max(1, ry);
                float d2 = dx * dx + dy * dy;
                if (d2 > 0.92f) continue;                  // sem o pixel solto no topo da elipse

                bool sobreOutra = t.Pegar(x, y).a > 128;
                float nz = Mathf.Sqrt(1f - d2);
                float l = dx * luz.x + dy * luz.y + nz * luz.z;
                if ((x + y) % 2 == 0) l += 0.05f;          // pontilhado entre os tons
                int tom = l > 0.88f ? 4 : l > 0.62f ? 3 : l > 0.32f ? 2 : l > 0.02f ? 1 : 0;
                tom = Mathf.Clamp(tom + desloc, 0, cor.Length - 1);
                if (sobreOutra && d2 > 0.8f && dy < 0.3f) tom = 0;   // separação da bolha de trás
                t.P(x, y, cor[tom]);
            }
        }

        if (rnd == null) return;                       // pedras e lanternas: sem textura de folha

        // Folhinhas: pares de pixels um tom acima/abaixo, mais na parte iluminada.
        int folhas = rx * ry / 4;
        for (int i = 0; i < folhas; i++)
        {
            int x = cx + rnd.Next(-rx + 2, rx - 1), y = cy + rnd.Next(-ry + 2, ry - 1);
            float dx = (x - cx) / (float)rx, dy = (y - cy) / (float)ry;
            if (dx * dx + dy * dy > 0.7f) continue;
            bool clara = dy - dx > 0.1f;
            int tom = Mathf.Clamp((clara ? 4 : 1) + desloc, 0, cor.Length - 1);
            t.P(x, y, cor[tom]);
            if (clara) t.P(x - 1, y - 1, cor[Mathf.Clamp(2 + desloc, 0, cor.Length - 1)]);
        }
    }

    // Tronco cilíndrico, levemente sinuoso, afinando para cima, com raízes
    // abertas na base, luz na esquerda e marcas de casca.
    internal static void Tronco3D(Tela t, int cx0, int altura, float meiaBase, float meiaTopo, float curva)
    {
        for (int y = 0; y < altura; y++)
        {
            float k = y / (float)altura;
            float cx = cx0 + Mathf.Sin(k * 5f) * curva;
            float meia = Mathf.Lerp(meiaBase, meiaTopo, k) + (y < 3 ? 3 - y : 0);   // raízes
            for (int x = Mathf.RoundToInt(cx - meia); x <= Mathf.RoundToInt(cx + meia); x++)
            {
                float u = (x - cx) / Mathf.Max(1f, meia);
                int tom = u < -0.55f ? 3 : u < 0.15f ? 2 : u < 0.6f ? 1 : 0;
                if ((y * 3 + x * 5) % 11 == 0 && tom > 0) tom--;        // casca
                if (y % 6 == 2 && u > -0.3f && u < 0.4f) tom = 1;        // anéis da casca
                t.P(x, y, Tronco[tom]);
            }
        }
    }

    // Galho cilíndrico: faixa com lado esquerdo claro e direito escuro.
    internal static void Galho(Tela t, int x0, int y0, int x1, int y1, int espessura)
    {
        int passos = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
        for (int i = 0; i <= passos; i++)
        {
            float k = passos == 0 ? 0 : i / (float)passos;
            int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, k));
            int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, k));
            int esp = Mathf.Max(1, Mathf.RoundToInt(Mathf.Lerp(espessura, espessura - 1, k)));
            for (int j = 0; j < esp; j++)
            {
                int tom = esp == 1 ? 1 : j == 0 ? 3 : j == esp - 1 ? 0 : 2;
                t.P(x - esp / 2 + j, y, Tronco[tom]);
                t.P(x - esp / 2 + j, y + 1, Tronco[tom]);
            }
        }
    }

    // Sombra oval de contato no chão (semitransparente).
    internal static void SombraChao(Tela t, int cx, int cy, int rx, int ry)
    {
        for (int x = cx - rx; x <= cx + rx; x++)
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                float dx = (x - cx) / (float)Mathf.Max(1, rx), dy = (y - cy) / (float)Mathf.Max(1, ry);
                if (dx * dx + dy * dy <= 1f && t.Pegar(x, y).a == 0) t.P(x, y, new Color32(18, 30, 20, 90));
            }
    }

    private static void Elipse(Tela t, int cx, int cy, int rx, int ry, Color32 c)
    {
        for (int x = cx - rx; x <= cx + rx; x++)
        {
            for (int y = cy - ry; y <= cy + ry; y++)
            {
                float dx = (x - cx) / (float)Mathf.Max(1, rx);
                float dy = (y - cy) / (float)Mathf.Max(1, ry);
                if (dx * dx + dy * dy <= 1f) t.P(x, y, c);
            }
        }
    }

    private static void Circulo(Tela t, int cx, int cy, int r, Color32 c) => Elipse(t, cx, cy, r, r, c);

    // Contorno de 1 px na cor escura do próprio objeto (como no pacote: folha
    // tem contorno verde-escuro, tronco marrom-escuro), e não preto chapado.
    internal static void ContornarCor(Tela t)
    {
        var copia = (Color32[])t.Px.Clone();
        for (int x = 0; x < t.L; x++)
        {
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
                {
                    t.P(x, y, new Color32((byte)(c.r * 0.32f + 6), (byte)(c.g * 0.32f + 6), (byte)(c.b * 0.34f + 10), 255));
                }
            }
        }
    }


    // ------------------------------------------------------------------
    // Arquivos e prefabs
    // ------------------------------------------------------------------

    internal static string Salvar(string nome, Tela t)
    {
        string png = $"{PastaArte}/{nome}.png";
        var tex = new Texture2D(t.L, t.A, TextureFormat.RGBA32, false);
        tex.SetPixels32(t.Px);
        tex.Apply();
        if (!ArteItens.Nova(png)) File.WriteAllBytes(png, tex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(tex);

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
        return png;
    }

    // Árvore: cópia do prefab de árvore do jogo (mantém o corte com machado e
    // o drop de madeira), com o desenho novo e colisão só no tronco.
    internal static void PrefabArvore(string png, string destino, float larguraTronco)
    {
        // Só copia na primeira vez; depois atualiza o mesmo prefab (mantém o GUID e
        // as referências nas cenas).
        if (AssetDatabase.LoadAssetAtPath<GameObject>(destino) == null) AssetDatabase.CopyAsset(ArvoreBase, destino);
        GameObject conteudo = PrefabUtility.LoadPrefabContents(destino);
        conteudo.name = Path.GetFileNameWithoutExtension(destino);

        SpriteRenderer sr = conteudo.GetComponentInChildren<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        sr.sortingOrder = 5;

        foreach (Collider2D antigo in conteudo.GetComponents<Collider2D>())
        {
            UnityEngine.Object.DestroyImmediate(antigo);
        }
        var caixa = conteudo.AddComponent<BoxCollider2D>();
        caixa.size = new Vector2(larguraTronco, 0.5f);
        caixa.offset = new Vector2(0f, 0.25f);
        // O machado só acerta objetos na camada "Tree".
        int camadaArvore = LayerMask.NameToLayer("Tree");
        foreach (Transform filho in conteudo.GetComponentsInChildren<Transform>(true)) filho.gameObject.layer = camadaArvore;

        PrefabUtility.SaveAsPrefabAsset(conteudo, destino);
        PrefabUtility.UnloadPrefabContents(conteudo);
    }

    private static void PrefabSolido(string png, string destino, float fracaoLargura, float altura)
    {
        var go = new GameObject(Path.GetFileNameWithoutExtension(destino));
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        sr.sortingOrder = 5;
        GameObject referencia = AssetDatabase.LoadAssetAtPath<GameObject>(ArvoreBase);
        SpriteRenderer srRef = referencia != null ? referencia.GetComponentInChildren<SpriteRenderer>() : null;
        if (srRef != null) sr.sharedMaterial = srRef.sharedMaterial;

        var caixa = go.AddComponent<BoxCollider2D>();
        caixa.size = new Vector2(sr.sprite.bounds.size.x * fracaoLargura, altura);
        caixa.offset = new Vector2(0f, altura / 2f);

        PrefabUtility.SaveAsPrefabAsset(go, destino);
        UnityEngine.Object.DestroyImmediate(go);
    }

    // Mato: atravessável (gatilho), cortado com a espada (MatoCortavel).
    private static void PrefabMato(string png, string destino)
    {
        var go = new GameObject(Path.GetFileNameWithoutExtension(destino));
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(png);
        sr.sortingOrder = 5;
        GameObject referencia = AssetDatabase.LoadAssetAtPath<GameObject>(ArvoreBase);
        SpriteRenderer srRef = referencia != null ? referencia.GetComponentInChildren<SpriteRenderer>() : null;
        if (srRef != null) sr.sharedMaterial = srRef.sharedMaterial;

        var caixa = go.AddComponent<BoxCollider2D>();
        caixa.isTrigger = true;
        caixa.size = new Vector2(1f, 0.7f);
        caixa.offset = new Vector2(0f, 0.4f);
        go.AddComponent<MatoCortavel>();

        PrefabUtility.SaveAsPrefabAsset(go, destino);
        UnityEngine.Object.DestroyImmediate(go);
    }
    // Rocha: cópia do prefab de pedra (mantém o Stone e o drop) com o desenho novo.
    private static void PrefabRocha(string png)
    {
        // Só copia na primeira vez (mantém o GUID e as referências nas cenas).
        if (AssetDatabase.LoadAssetAtPath<GameObject>(Rocha) == null) AssetDatabase.CopyAsset(RochaBase, Rocha);
        GameObject conteudo = PrefabUtility.LoadPrefabContents(Rocha);
        conteudo.name = "Rocha_Mineravel";
        GerenciadorMasmorra.PrepararMinerio(conteudo, AssetDatabase.LoadAssetAtPath<Sprite>(png));
        PrefabUtility.SaveAsPrefabAsset(conteudo, Rocha);
        PrefabUtility.UnloadPrefabContents(conteudo);
    }

    internal static Color32 C(byte r, byte g, byte b) => new Color32(r, g, b, 255);

    internal class Tela
    {
        public readonly int L, A;
        public readonly Color32[] Px;

        public Tela(int l, int a)
        {
            L = l;
            A = a;
            Px = new Color32[l * a];
        }

        public void P(int x, int y, Color32 c)
        {
            if (x >= 0 && y >= 0 && x < L && y < A) Px[y * L + x] = c;
        }

        public Color32 Pegar(int x, int y)
        {
            return x >= 0 && y >= 0 && x < L && y < A ? Px[y * L + x] : new Color32(0, 0, 0, 0);
        }

        public void Ret(int x, int y, int l, int a, Color32 c)
        {
            for (int i = x; i < x + l; i++)
                for (int j = y; j < y + a; j++)
                    P(i, j, c);
        }

        public void LinhaH(int x, int y, int l, Color32 c) => Ret(x, y, l, 1, c);
        public void LinhaV(int x, int y, int a, Color32 c) => Ret(x, y, 1, a, c);

        public void LinhaGrossa(int x0, int y0, int x1, int y1, Color32 c, int espessura = 2)
        {
            int passos = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0));
            for (int i = 0; i <= passos; i++)
            {
                float k = passos == 0 ? 0 : i / (float)passos;
                int x = Mathf.RoundToInt(Mathf.Lerp(x0, x1, k));
                int y = Mathf.RoundToInt(Mathf.Lerp(y0, y1, k));
                Ret(x - espessura / 2, y, Mathf.Max(1, espessura), 1, c);
            }
        }
    }
}
#endif
