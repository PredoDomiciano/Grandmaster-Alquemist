#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using static ArteNaturezaChinesa;

// Plantas espirituais da fazenda, desenhadas do zero: Ginseng Espiritual, Arroz
// de Jade, Lingzhi Púrpura, Lótus Carmesim e Erva da Lua. Cada uma tem o ícone
// da semente (um saquinho de pano), a cova recém-plantada, a planta jovem, a
// madura e o ícone da colheita. O Ginseng mantém os assets antigos (saves
// continuam valendo); as outras são criadas em Assets/Crops.
// Menu: Ferramentas/Itens/Criar Sementes e Plantas.
public static class ArteSementes
{
    private const string Pasta = "Plantas";
    private const string PastaCrops = "Assets/Crops";
    private const string Previa = "Temp/previa_sementes.png";
    private const float DescidaDaBase = 13f;   // pixels entre o objeto da planta e a base do desenho

    private static readonly Color32[] Raiz = { C(112, 74, 40), C(156, 110, 66), C(196, 150, 98), C(226, 190, 140), C(246, 224, 184) };
    private static readonly Color32[] Terra = { C(58, 38, 26), C(84, 56, 38), C(112, 78, 52), C(140, 102, 70), C(170, 130, 94) };
    private static readonly Color32[] Vermelho = { C(104, 18, 24), C(160, 30, 34), C(212, 52, 46), C(244, 100, 80), C(255, 180, 150) };
    private static readonly Color32[] Jade = { C(30, 88, 74), C(48, 128, 104), C(80, 170, 136), C(130, 210, 170), C(196, 240, 210) };
    private static readonly Color32[] Dourado = { C(132, 88, 22), C(186, 132, 34), C(230, 180, 60), C(248, 214, 110), C(255, 240, 180) };
    private static readonly Color32[] Roxo = { C(52, 22, 62), C(86, 36, 96), C(126, 56, 128), C(168, 90, 156), C(214, 150, 196) };
    private static readonly Color32[] Tronco = { C(44, 24, 22), C(74, 42, 34), C(104, 64, 48), C(134, 90, 66), C(164, 120, 90) };
    private static readonly Color32[] Carmesim = { C(112, 14, 44), C(170, 26, 62), C(220, 58, 88), C(246, 118, 136), C(255, 196, 200) };
    private static readonly Color32[] Prata = { C(70, 96, 120), C(106, 138, 164), C(150, 182, 204), C(196, 220, 234), C(240, 250, 255) };

    private class Planta
    {
        public string Pasta, Arquivo, Item, Semente, Nome, NomeSemente;
        public System.Func<Tela> Jovem, Madura, IconeSemente, Colheita;
        public Color32 CorSemente;
        public int DiasJovem, DiasTotal, Minimo, Maximo;
    }

    private static readonly Planta[] Plantas =
    {
        new Planta { Pasta = "Ginseng", Arquivo = "Crop_Ginseng", Item = "Item_Ginseng", Semente = "seed_ginseng", Nome = "Ginseng Espiritual", NomeSemente = "Semente de Ginseng",
            Jovem = GinsengJovem, Madura = GinsengMaduro, IconeSemente = () => Saco(Raiz, Vermelho[2]), Colheita = GinsengColhido,
            CorSemente = Raiz[3], DiasJovem = 1, DiasTotal = 3, Minimo = 1, Maximo = 2 },
        new Planta { Pasta = "ArrozJade", Arquivo = "Crop_ArrozJade", Item = "Item_ArrozJade", Semente = "seed_arroz_jade", Nome = "Arroz de Jade", NomeSemente = "Semente de Arroz de Jade",
            Jovem = ArrozJovem, Madura = ArrozMaduro, IconeSemente = () => Saco(Jade, Dourado[3]), Colheita = ArrozColhido,
            CorSemente = Dourado[3], DiasJovem = 1, DiasTotal = 2, Minimo = 2, Maximo = 4 },
        new Planta { Pasta = "LingzhiPurpura", Arquivo = "Crop_LingzhiPurpura", Item = "Item_LingzhiPurpura", Semente = "seed_lingzhi_purpura", Nome = "Lingzhi Púrpura", NomeSemente = "Esporos de Lingzhi",
            Jovem = LingzhiJovem, Madura = LingzhiMaduro, IconeSemente = () => Saco(Roxo, Roxo[4]), Colheita = LingzhiColhido,
            CorSemente = Roxo[3], DiasJovem = 2, DiasTotal = 5, Minimo = 3, Maximo = 3 },
        new Planta { Pasta = "LotusCarmesim", Arquivo = "Crop_LotusCarmesim", Item = "Item_LotusCarmesim", Semente = "seed_lotus_carmesim", Nome = "Lótus Carmesim", NomeSemente = "Semente de Lótus",
            Jovem = LotusJovem, Madura = LotusMaduro, IconeSemente = () => Saco(Carmesim, Tronco[1]), Colheita = LotusColhido,
            CorSemente = Tronco[1], DiasJovem = 2, DiasTotal = 4, Minimo = 1, Maximo = 2 },
        new Planta { Pasta = "ErvaLua", Arquivo = "Crop_ErvaLua", Item = "Item_ErvaLua", Semente = "seed_erva_lua", Nome = "Erva da Lua", NomeSemente = "Semente da Erva da Lua",
            Jovem = ErvaJovem, Madura = ErvaMadura, IconeSemente = () => Saco(Prata, Prata[4]), Colheita = ErvaColhida,
            CorSemente = Prata[4], DiasJovem = 2, DiasTotal = 4, Minimo = 1, Maximo = 3 },
    };

    [MenuItem("Ferramentas/Itens/Criar Sementes e Plantas")]
    public static void CriarTudo()
    {
        if (!AssetDatabase.IsValidFolder($"{PastaArte}/{Pasta}")) AssetDatabase.CreateFolder(PastaArte, Pasta);

        foreach (Planta p in Plantas)
        {
            if (!AssetDatabase.IsValidFolder($"{PastaCrops}/{p.Pasta}")) AssetDatabase.CreateFolder(PastaCrops, p.Pasta);

            Sprite cova = SalvarPlanta($"{p.Pasta}_Cova", Cova(p.CorSemente));
            Sprite jovem = SalvarPlanta($"{p.Pasta}_Jovem", p.Jovem());
            Sprite madura = SalvarPlanta($"{p.Pasta}_Madura", p.Madura());
            Sprite iconeSemente = AssetDatabase.LoadAssetAtPath<Sprite>(Salvar($"{Pasta}/{p.Pasta}_Icone_Semente", p.IconeSemente()));
            Sprite iconeColheita = AssetDatabase.LoadAssetAtPath<Sprite>(Salvar($"{Pasta}/{p.Pasta}_Icone_Colheita", p.Colheita()));

            ItemData semente = Item($"{PastaCrops}/{p.Pasta}/{p.Semente}.asset", p.Semente, p.NomeSemente, iconeSemente);
            ItemData colheita = Item($"{PastaCrops}/{p.Pasta}/{p.Item}.asset", p.Item.ToLowerInvariant(), p.Nome, iconeColheita);
            Cultura($"{PastaCrops}/{p.Pasta}/{p.Arquivo}.asset", p, semente, colheita, cova, jovem, madura);
        }

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        SalvarPrevia();
        Debug.Log("[Sementes] Cinco plantas desenhadas. Prévia em " + Previa);
    }

    // O objeto da planta nasce 0,3 acima do centro da célula (e em
    // escala 0,7, ver CropPrefab): o desenho desce até os pés ficarem na terra.
    private static Sprite SalvarPlanta(string nome, Tela t)
    {
        string png = Salvar($"{Pasta}/{nome}", t);
        var importador = (TextureImporter)AssetImporter.GetAtPath(png);
        var config = new TextureImporterSettings();
        importador.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.Custom;
        config.spritePivot = new Vector2(0.5f, DescidaDaBase / t.A);
        importador.SetTextureSettings(config);
        importador.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(png);
    }

    private static ItemData Item(string caminho, string id, string nome, Sprite icone)
    {
        ItemData item = AssetDatabase.LoadAssetAtPath<ItemData>(caminho);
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

    private static void Cultura(string caminho, Planta p, ItemData semente, ItemData colheita, Sprite cova, Sprite jovem, Sprite madura)
    {
        CropData cultura = AssetDatabase.LoadAssetAtPath<CropData>(caminho);
        if (cultura == null)
        {
            cultura = ScriptableObject.CreateInstance<CropData>();
            AssetDatabase.CreateAsset(cultura, caminho);
        }

        var so = new SerializedObject(cultura);
        so.FindProperty("cropName").stringValue = p.Nome;
        so.FindProperty("seedItem").objectReferenceValue = semente;
        so.FindProperty("harvestedItem").objectReferenceValue = colheita;
        so.FindProperty("seedSprite").objectReferenceValue = cova;
        so.FindProperty("youngSprite").objectReferenceValue = jovem;
        so.FindProperty("matureSprite").objectReferenceValue = madura;
        so.FindProperty("wateredDaysToYoung").intValue = p.DiasJovem;
        so.FindProperty("wateredDaysToMature").intValue = p.DiasTotal;
        so.FindProperty("minimumHarvestAmount").intValue = p.Minimo;
        so.FindProperty("maximumHarvestAmount").intValue = p.Maximo;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Folha com todos os desenhos ampliados, para conferir sem abrir o jogo.
    private static void SalvarPrevia()
    {
        const int Celula = 34, Zoom = 5;
        int largura = Celula * 5 * Zoom, altura = Celula * Plantas.Length * Zoom;
        var px = new Color32[largura * altura];
        for (int i = 0; i < px.Length; i++) px[i] = C(96, 140, 74);

        for (int linha = 0; linha < Plantas.Length; linha++)
        {
            Planta p = Plantas[linha];
            Tela[] telas = { p.IconeSemente(), Cova(p.CorSemente), p.Jovem(), p.Madura(), p.Colheita() };
            for (int coluna = 0; coluna < telas.Length; coluna++)
            {
                Tela t = telas[coluna];
                int x0 = (coluna * Celula + (Celula - t.L) / 2) * Zoom;
                int y0 = ((Plantas.Length - 1 - linha) * Celula + 2) * Zoom;
                for (int x = 0; x < t.L * Zoom; x++)
                {
                    for (int y = 0; y < t.A * Zoom; y++)
                    {
                        Color32 c = t.Pegar(x / Zoom, y / Zoom);
                        int i = (y0 + y) * largura + x0 + x;
                        if (c.a > 0) px[i] = Color32.Lerp(px[i], new Color32(c.r, c.g, c.b, 255), c.a / 255f);
                    }
                }
            }
        }

        var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(Previa, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // ------------------------------------------------------------------
    // Peças de desenho
    // ------------------------------------------------------------------

    private static void Linha(Tela t, int x0, int y0, int x1, int y1, Color32 c)
    {
        int dx = Mathf.Abs(x1 - x0), dy = -Mathf.Abs(y1 - y0);
        int sx = x0 < x1 ? 1 : -1, sy = y0 < y1 ? 1 : -1, erro = dx + dy;
        while (true)
        {
            t.P(x0, y0, c);
            if (x0 == x1 && y0 == y1) break;
            int e2 = 2 * erro;
            if (e2 >= dy) { erro += dy; x0 += sx; }
            if (e2 <= dx) { erro += dx; y0 += sy; }
        }
    }

    private static void Caule(Tela t, int x0, int y0, int x1, int y1, Color32[] cor)
    {
        Linha(t, x0 + 1, y0, x1 + 1, y1, cor[1]);
        Linha(t, x0, y0, x1, y1, cor[3]);
    }

    private static void Baga(Tela t, int x, int y, Color32[] cor)
    {
        t.P(x, y, cor[1]); t.P(x + 1, y, cor[1]);
        t.P(x, y + 1, cor[3]); t.P(x + 1, y + 1, cor[2]);
    }

    // Pétala ou folha pontuda: sai de (cx, cy) no ângulo dado e afina na ponta.
    private static void Petala(Tela t, float cx, float cy, float graus, float comprimento, float largura, Color32[] cor, int tom)
    {
        float a = graus * Mathf.Deg2Rad;
        var ao = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        var lado = new Vector2(-ao.y, ao.x);
        for (float s = 0f; s <= comprimento; s += 0.5f)
        {
            float meia = largura * Mathf.Sin(s / comprimento * Mathf.PI);
            for (float w = -meia; w <= meia; w += 0.5f)
            {
                Vector2 p = new Vector2(cx, cy) + ao * s + lado * w;
                int claro = w * lado.y + s * 0.1f > 0f ? 1 : 0;
                t.P(Mathf.RoundToInt(p.x), Mathf.RoundToInt(p.y), cor[Mathf.Min(tom + claro, cor.Length - 1)]);
            }
        }
    }

    // Folha de cinco lóbulos do ginseng.
    private static void Palma(Tela t, int cx, int cy, float escala)
    {
        foreach (float graus in new[] { 18f, 54f, 90f, 126f, 162f })
        {
            Petala(t, cx, cy, graus, 6f * escala, 1.8f * escala, Folha, graus == 90f ? 3 : 2);
        }
    }

    // Terra revolvida com a semente aparecendo.
    private static Tela Cova(Color32 semente)
    {
        var t = new Tela(16, 10);
        SombraChao(t, 8, 1, 6, 1);
        Bolha(t, 8, 3, 6, 3, Terra, null, 0);
        t.P(5, 4, Terra[4]); t.P(11, 3, Terra[1]); t.P(9, 5, Terra[3]);
        ContornarCor(t);
        t.P(7, 4, semente); t.P(8, 4, semente); t.P(8, 5, semente);
        t.P(8, 6, Folha[3]); t.P(9, 7, Folha[4]);
        return t;
    }

    // Saquinho de pano amarrado, com as sementes aparecendo na boca.
    private static Tela Saco(Color32[] pano, Color32 semente)
    {
        var t = new Tela(16, 16);
        Bolha(t, 8, 6, 6, 5, pano, null, 0);
        t.Ret(6, 10, 5, 2, pano[1]);
        for (int x = 5; x <= 11; x++) t.P(x, 13, pano[3]);
        t.Ret(5, 12, 7, 1, Dourado[2]);
        t.P(11, 12, Dourado[0]);
        for (int x = 6; x <= 10; x += 2) t.P(x, 14, pano[2]);
        ContornarCor(t);
        t.P(7, 14, semente); t.P(9, 14, semente); t.P(8, 15, semente);
        t.P(5, 7, pano[4]); t.P(4, 6, pano[4]);
        return t;
    }

    // ------------------------------------------------------------------
    // Ginseng Espiritual: folhas de cinco lóbulos e bagas vermelhas
    // ------------------------------------------------------------------

    private static Tela GinsengJovem()
    {
        var t = new Tela(20, 18);
        SombraChao(t, 10, 1, 6, 1);
        Bolha(t, 10, 2, 3, 2, Raiz, null, 0);
        Caule(t, 10, 3, 10, 8, Folha);
        Palma(t, 10, 8, 0.9f);
        ContornarCor(t);
        return t;
    }

    private static Tela GinsengMaduro()
    {
        var t = new Tela(28, 30);
        SombraChao(t, 14, 1, 10, 2);
        Bolha(t, 14, 3, 4, 3, Raiz, null, 0);
        Caule(t, 14, 5, 14, 22, Folha);
        Caule(t, 14, 10, 8, 14, Folha);
        Caule(t, 14, 10, 20, 14, Folha);
        Palma(t, 7, 14, 1f);
        Palma(t, 21, 14, 1f);
        Palma(t, 14, 16, 0.8f);
        foreach (Vector2Int p in new[] { new Vector2Int(13, 23), new Vector2Int(15, 23), new Vector2Int(11, 25), new Vector2Int(14, 25), new Vector2Int(17, 25), new Vector2Int(13, 27) })
        {
            Baga(t, p.x, p.y, Vermelho);
        }
        ContornarCor(t);
        t.P(14, 26, Vermelho[4]); t.P(12, 26, Vermelho[4]);
        return t;
    }

    // A raiz com jeito de gente que dá fama ao ginseng: ombros, duas pernas,
    // anéis no pescoço, raizinhas finas e as bagas vermelhas no topo.
    private static Tela GinsengColhido()
    {
        var t = new Tela(16, 16);
        Bolha(t, 8, 8, 4, 4, Raiz, null, 0);
        Linha(t, 6, 5, 4, 1, Raiz[2]); Linha(t, 7, 5, 5, 1, Raiz[1]);
        Linha(t, 9, 5, 11, 1, Raiz[2]); Linha(t, 10, 5, 12, 2, Raiz[1]);
        Linha(t, 4, 9, 2, 7, Raiz[2]); Linha(t, 12, 9, 14, 8, Raiz[1]);
        t.Ret(7, 12, 3, 2, Raiz[2]);
        ContornarCor(t);
        t.LinhaH(6, 10, 4, Raiz[1]); t.LinhaH(6, 7, 5, Raiz[1]);
        t.P(6, 9, Raiz[4]); t.P(7, 8, Raiz[4]);
        t.P(7, 13, Raiz[0]); t.P(9, 12, Raiz[0]);
        Baga(t, 6, 14, Vermelho); Baga(t, 9, 14, Vermelho);
        return t;
    }

    // ------------------------------------------------------------------
    // Arroz de Jade: touceira com cachos dourados que pendem
    // ------------------------------------------------------------------

    private static Tela ArrozJovem()
    {
        var t = new Tela(18, 16);
        SombraChao(t, 9, 1, 6, 1);
        for (int i = 0; i < 6; i++)
        {
            int x = 5 + i * 2;
            Linha(t, x, 2, x + (i - 3) * 2 / 2, 8 + (i * 5) % 4, i % 2 == 0 ? Folha[3] : Folha[2]);
        }
        return t;
    }

    // Madura, a touceira amarela: hastes verdes e cachos cheios de grãos
    // dourados que pesam para fora, com um brilho de jade aqui e ali.
    private static Tela ArrozMaduro()
    {
        var t = new Tela(30, 30);
        SombraChao(t, 15, 1, 10, 2);
        for (int i = 0; i < 5; i++) Linha(t, 10 + i * 2, 2, 8 + i * 3, 8 + i % 2 * 2, Folha[2]);
        for (int i = 0; i < 7; i++)
        {
            int lado = i < 3 ? -1 : i > 3 ? 1 : (i % 2 == 0 ? 1 : -1);
            int x0 = 9 + i * 2, topo = 16 + (i * 3) % 5;
            int xTopo = x0 + lado * (1 + Mathf.Abs(i - 3));
            Linha(t, x0, 2, xTopo, topo, i % 2 == 0 ? Folha[3] : Folha[2]);

            for (int k = 0; k < 8; k++)
            {
                int gx = xTopo + lado * (k * 2 / 3 + 1), gy = topo + 2 - k * k / 5;
                t.P(gx, gy - 1, Dourado[0]);
                t.P(gx, gy, Dourado[3]);
                t.P(gx + lado, gy, Dourado[2]);
                if (k % 3 == 2) t.P(gx, gy + 1, Jade[4]);
            }
        }
        return t;
    }

    // Uma espiga inteira, curvada, com os grãos gordos nos dois lados.
    private static Tela ArrozColhido()
    {
        var t = new Tela(20, 20);
        Linha(t, 2, 1, 6, 6, Folha[3]);
        Linha(t, 3, 1, 7, 6, Folha[1]);
        for (int k = 0; k < 5; k++)
        {
            int x = 6 + k * 2, y = 6 + (k < 3 ? k * 2 : 4 + (k - 2));
            Grao(t, x - 2, y + 1);
            Grao(t, x + 1, y - 2);
        }
        Grao(t, 13, 12);
        ContornarCor(t);
        t.P(8, 9, Jade[4]); t.P(11, 10, Jade[4]);
        return t;
    }

    private static void Grao(Tela t, int x, int y)
    {
        t.Ret(x, y, 2, 3, Dourado[2]);
        t.P(x, y + 2, Dourado[4]); t.P(x + 1, y + 2, Dourado[3]);
        t.P(x + 1, y, Dourado[1]);
    }

    // ------------------------------------------------------------------
    // Lingzhi Púrpura: cogumelo da longevidade, chapéus em leque com borda clara
    // ------------------------------------------------------------------

    private static void Chapeu(Tela t, int cx, int cy, int rx, int ry)
    {
        Bolha(t, cx, cy, rx, ry, Roxo, null, 0);
        for (int x = -rx + 1; x <= rx - 1; x++)
        {
            float k = x / (float)rx;
            int y = Mathf.RoundToInt(ry * Mathf.Sqrt(1f - k * k) * 0.9f);
            t.P(cx + x, cy - y, Dourado[3]);
            if (x % 3 == 0) t.P(cx + x, cy - y + 2, Roxo[1]);
        }
    }

    private static Tela LingzhiJovem()
    {
        var t = new Tela(18, 16);
        SombraChao(t, 9, 1, 6, 1);
        Caule(t, 9, 2, 9, 6, Tronco);
        Chapeu(t, 9, 8, 4, 2);
        ContornarCor(t);
        return t;
    }

    private static Tela LingzhiMaduro()
    {
        var t = new Tela(28, 26);
        SombraChao(t, 14, 1, 11, 2);
        Caule(t, 14, 2, 19, 13, Tronco);
        Caule(t, 13, 2, 8, 11, Tronco);
        Caule(t, 14, 2, 14, 6, Tronco);
        Chapeu(t, 20, 16, 7, 4);
        Chapeu(t, 8, 13, 7, 4);
        Chapeu(t, 14, 8, 6, 3);
        ContornarCor(t);
        return t;
    }

    private static Tela LingzhiColhido()
    {
        var t = new Tela(16, 16);
        Caule(t, 8, 1, 8, 7, Tronco);
        Chapeu(t, 8, 10, 7, 4);
        ContornarCor(t);
        return t;
    }

    // ------------------------------------------------------------------
    // Lótus Carmesim: rente ao chão, flor em camadas sobre folhas largas
    // ------------------------------------------------------------------

    private static void Flor(Tela t, int cx, int cy, float escala)
    {
        foreach (float graus in new[] { 10f, 50f, 130f, 170f, 90f }) Petala(t, cx, cy, graus, 8f * escala, 2.6f * escala, Carmesim, 1);
        foreach (float graus in new[] { 30f, 150f, 70f, 110f }) Petala(t, cx, cy, graus, 6.5f * escala, 2.2f * escala, Carmesim, 2);
        foreach (float graus in new[] { 60f, 120f, 90f }) Petala(t, cx, cy, graus, 4.5f * escala, 1.8f * escala, Carmesim, 3);
        t.Ret(cx - 1, cy, 3, 2, Dourado[3]);
        t.P(cx, cy + 1, Dourado[4]);
    }

    // O lótus fica rente ao chão: folha larga deitada e o botão saindo dela.
    private static Tela LotusJovem()
    {
        var t = new Tela(24, 16);
        SombraChao(t, 12, 1, 9, 1);
        Folhas(t, 12, 4, 9, 3);
        Petala(t, 12, 5, 90f, 7f, 2.4f, Carmesim, 1);
        Petala(t, 12, 5, 90f, 5f, 1.2f, Carmesim, 3);
        ContornarCor(t);
        return t;
    }

    // Folha redonda vista de cima, com o corte típico e as nervuras.
    private static void Folhas(Tela t, int cx, int cy, int rx, int ry)
    {
        Bolha(t, cx, cy, rx, ry, Folha, null, 0);
        for (int i = 1; i < ry; i++) t.P(cx + rx / 2 + i, cy - i, Folha[0]);
        foreach (int dx in new[] { -rx / 2, 0, rx / 2 })
        {
            Linha(t, cx, cy, cx + dx, cy + ry - 1, Folha[4]);
        }
    }

    private static Tela LotusMaduro()
    {
        var t = new Tela(32, 24);
        SombraChao(t, 16, 1, 13, 2);
        Folhas(t, 8, 4, 7, 3);
        Folhas(t, 24, 5, 7, 3);
        Folhas(t, 16, 4, 11, 4);
        Flor(t, 16, 7, 1.2f);
        ContornarCor(t);
        return t;
    }

    private static Tela LotusColhido()
    {
        var t = new Tela(20, 20);
        Folhas(t, 10, 4, 8, 3);
        Flor(t, 10, 6, 1.1f);
        ContornarCor(t);
        return t;
    }

    // ------------------------------------------------------------------
    // Erva da Lua: folhas prateadas e sininhos claros que pendem das hastes
    // ------------------------------------------------------------------

    private static void Sino(Tela t, int x, int y)
    {
        t.Ret(x - 1, y - 2, 3, 3, Prata[3]);
        t.P(x - 1, y, Prata[4]); t.P(x, y, Prata[4]);
        t.P(x + 1, y - 2, Prata[1]);
        t.P(x - 2, y - 2, Prata[2]); t.P(x + 2, y - 2, Prata[2]);
    }

    private static Tela ErvaJovem()
    {
        var t = new Tela(20, 16);
        SombraChao(t, 10, 1, 7, 1);
        foreach (float graus in new[] { 25f, 60f, 90f, 120f, 155f }) Petala(t, 10, 2, graus, 9f, 1.6f, Prata, 1);
        ContornarCor(t);
        return t;
    }

    private static Tela ErvaMadura()
    {
        var t = new Tela(28, 30);
        SombraChao(t, 14, 1, 10, 2);
        foreach (float graus in new[] { 20f, 50f, 130f, 160f }) Petala(t, 14, 2, graus, 11f, 1.8f, Prata, 1);
        Caule(t, 14, 2, 14, 24, Prata);
        Linha(t, 14, 24, 21, 25, Prata[2]);
        Linha(t, 14, 20, 7, 21, Prata[2]);
        Linha(t, 14, 16, 20, 17, Prata[2]);
        ContornarCor(t);
        foreach (Vector2Int p in new[] { new Vector2Int(21, 23), new Vector2Int(17, 23), new Vector2Int(7, 19), new Vector2Int(11, 18), new Vector2Int(20, 15) }) Sino(t, p.x, p.y);
        t.P(14, 26, Prata[4]); t.P(13, 27, Prata[4]); t.P(15, 27, Prata[3]); t.P(14, 28, Prata[4]);
        return t;
    }

    // A gota branca que pende dos galhos: redonda embaixo, fina em cima, com
    // um brilho de luar dentro.
    private static Tela ErvaColhida()
    {
        var t = new Tela(16, 16);
        Bolha(t, 8, 6, 5, 5, Prata, null, 1);
        for (int y = 10; y <= 14; y++)
        {
            int meia = (14 - y) / 2 + 1;
            t.Ret(8 - meia, y, meia * 2 + 1, 1, y > 12 ? Prata[3] : Prata[2]);
        }
        ContornarCor(t);
        t.P(8, 15, Prata[4]);
        t.Ret(5, 5, 2, 4, Prata[4]);
        t.P(6, 9, Prata[4]);
        t.P(10, 3, Prata[1]); t.P(11, 4, Prata[1]);
        return t;
    }
}
#endif
