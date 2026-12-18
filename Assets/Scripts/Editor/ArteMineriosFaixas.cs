#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Minérios por faixa de 20 andares (nenhum se repete em outra faixa) e os
// materiais que os bichos derrubam para vender na loja.
//  - Faixa 1 (1-20):   Carvão, Cobre Azul, Gema Espiritual de Baixo Grau
//  - Faixa 2 (21-40):  Ferro Estelar, Jade, Gema Espiritual de Médio Grau
//  - Faixa 3 (41-60):  Prata Lunar, Rubi de Jade, Gema Espiritual de Alto Grau
//  - Faixa 4 (61-80):  Ouro Espiritual, Jade de Qi, Gema Espiritual de Grau Superior
//  - Faixa 5 (81-100): Meteorito Celeste, Cristal de Relâmpago, Gema Espiritual Celestial
// Desenha os blocos de rocha que faltavam (32x32, 3/4, pivô na base), os ícones
// (16x16), cria os ItemData em Assets/Items/Masmorra, os drops em
// Resources/Drops e monta Resources/TabelaMinerios.
// Menu: Ferramentas/Masmorra/Criar Minérios das Faixas.
public static partial class ArteInimigos
{
    private const string PastaRochas = "Assets/Tiles/Art/Mina Xianxia/Minerios/Faixas";
    private const string PastaIconesMina = "Assets/Tiles/Art/Mina Xianxia/Drops";
    private const string PastaItensMina = "Assets/Items/Masmorra";
    private const string PastaDrops = "Assets/Resources/Drops";
    private const string ModeloDrop = "Assets/Sprites/Drops/Prefab/Masmorra/Seixo_Jade.prefab";
    private const string Minerios = "Assets/Tiles/Art/Mina Xianxia/Minerios";

    // Cores de cada grau de gema: claro, médio, escuro.
    private static readonly Color32[][] CoresGema =
    {
        new[] { C(214, 250, 226), C(120, 214, 160), C(50, 130, 96) },     // baixo: jade claro
        new[] { C(196, 228, 255), C(90, 160, 240), C(36, 80, 170) },      // médio: azul
        new[] { C(236, 206, 255), C(170, 110, 240), C(86, 44, 150) },     // alto: violeta
        new[] { C(255, 240, 190), C(244, 180, 70), C(160, 96, 30) },      // superior: dourado
        new[] { C(255, 255, 255), C(190, 240, 255), C(120, 150, 230) },   // celestial: branco-azulado
    };

    [MenuItem("Ferramentas/Masmorra/Criar Minérios das Faixas")]
    public static void CriarMineriosDasFaixas()
    {
        Pasta("Assets/Tiles/Art/Mina Xianxia/Minerios", "Faixas");
        if (!AssetDatabase.IsValidFolder(PastaItensMina)) AssetDatabase.CreateFolder("Assets/Items", "Masmorra");
        if (!AssetDatabase.IsValidFolder(PastaDrops)) AssetDatabase.CreateFolder("Assets/Resources", "Drops");

        string[] grau = { "Baixo", "Medio", "Alto", "Superior", "Celestial" };
        string[] nomeGrau = { "de Baixo Grau", "de Médio Grau", "de Alto Grau", "de Grau Superior", "Celestial" };
        var gemas = new GameObject[5];
        var rochasGema = new Sprite[5];
        for (int g = 0; g < 5; g++)
        {
            rochasGema[g] = SalvarEm(PastaRochas, $"Minerio_Gema_{grau[g]}", RochaGema(g), 0.5f, 0f);
            Sprite icone = SalvarEm(PastaIconesMina, $"Gema_{grau[g]}", IconeGema(g), 0.5f, 0.5f);
            string nome = g == 4 ? "Gema Espiritual Celestial" : $"Gema Espiritual {nomeGrau[g]}";
            gemas[g] = DropMina($"Gema_{grau[g]}", $"gema_{grau[g].ToLower()}", nome, icone);
        }

        Sprite rochaPrata = SalvarEm(PastaRochas, "Minerio_Prata_Lunar", RochaPrata(), 0.5f, 0f);
        Sprite rochaMeteoro = SalvarEm(PastaRochas, "Minerio_Meteorito", RochaMeteorito(), 0.5f, 0f);

        GameObject ferro = DropMina("Ferro_Estelar", "ferro_estelar", "Minério de Ferro Estelar", SalvarEm(PastaIconesMina, "Ferro_Estelar", IconeFerro(), 0.5f, 0.5f));
        GameObject prata = DropMina("Prata_Lunar", "prata_lunar", "Prata Lunar", SalvarEm(PastaIconesMina, "Prata_Lunar", IconePrata(), 0.5f, 0.5f));
        GameObject rubi = DropMina("Rubi_Jade", "rubi_jade", "Rubi de Jade", SalvarEm(PastaIconesMina, "Rubi_Jade", IconeRubi(), 0.5f, 0.5f));
        GameObject ouro = DropMina("Ouro_Espiritual", "ouro_espiritual", "Ouro Espiritual", SalvarEm(PastaIconesMina, "Ouro_Espiritual", IconeOuro(), 0.5f, 0.5f));
        GameObject meteoro = DropMina("Meteorito_Celeste", "meteorito_celeste", "Meteorito Celeste", SalvarEm(PastaIconesMina, "Meteorito_Celeste", IconeMeteorito(), 0.5f, 0.5f));

        // Drops que já existiam.
        GameObject carvao = AssetDatabase.LoadAssetAtPath<GameObject>($"{PastaDrops}/Carvao.prefab");
        GameObject cobre = AssetDatabase.LoadAssetAtPath<GameObject>($"{PastaDrops}/Cobre_Azul.prefab");
        GameObject seixoJade = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sprites/Drops/Prefab/Masmorra/Seixo_Jade.prefab");
        GameObject blocoJade = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sprites/Drops/Prefab/Masmorra/Bloco_Jade.prefab");
        GameObject cristalRoxo = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Sprites/Drops/Prefab/Masmorra/Cristal_Roxo.prefab");

        Sprite R(string caminho) => AssetDatabase.LoadAllAssetsAtPath($"{Minerios}/{caminho}.png") is Object[] tudo
            ? System.Array.Find(tudo, o => o is Sprite) as Sprite : null;

        var tabela = AssetDatabase.LoadAssetAtPath<TabelaMinerios>("Assets/Resources/TabelaMinerios.asset");
        if (tabela == null)
        {
            tabela = ScriptableObject.CreateInstance<TabelaMinerios>();
            AssetDatabase.CreateAsset(tabela, "Assets/Resources/TabelaMinerios.asset");
        }
        Color verde = new Color(0.45f, 1f, 0.65f), azul = new Color(0.45f, 0.7f, 1f), roxo = new Color(0.75f, 0.45f, 1f);
        Color ouroLuz = new Color(1f, 0.85f, 0.4f), prataLuz = new Color(0.85f, 0.9f, 1f), ciano = new Color(0.5f, 0.95f, 1f);
        Color[] luzGema = { verde, azul, roxo, ouroLuz, new Color(0.9f, 0.97f, 1f) };

        TabelaMinerios.Minerio M(string nome, Sprite[] sprites, GameObject drop, int peso, bool brilha = false, Color luz = default)
            => new TabelaMinerios.Minerio { nome = nome, sprites = sprites, drop = drop, peso = peso, brilha = brilha, luz = luz };
        TabelaMinerios.Minerio Gema(int g) => M(gemas[g].name, new[] { rochasGema[g] }, gemas[g], 15, true, luzGema[g]);

        tabela.faixas = new[]
        {
            new TabelaMinerios.Faixa { ateAndar = 20, minerios = new[]
            {
                M("Carvao", new[] { R("Raso/Minerio_Carvao") }, carvao, 50),   // um desenho por minério: outro desenho parecia outro minério
                M("Cobre_Azul", new[] { R("Raso/Minerio_Veio_Azul") }, cobre, 35),
                Gema(0),
            } },
            new TabelaMinerios.Faixa { ateAndar = 40, minerios = new[]
            {
                M("Ferro_Estelar", new[] { R("Medio/Minerio_Ferro_Estelar") }, ferro, 50, true, azul),
                M("Jade", new[] { R("Medio/Minerio_Jade") }, seixoJade, 35, true, verde),
                Gema(1),
            } },
            new TabelaMinerios.Faixa { ateAndar = 60, minerios = new[]
            {
                M("Prata_Lunar", new[] { rochaPrata }, prata, 50, true, prataLuz),
                M("Rubi_Jade", new[] { R("Medio/Minerio_Rubi_Jade") }, rubi, 35, true, new Color(1f, 0.45f, 0.4f)),
                Gema(2),
            } },
            new TabelaMinerios.Faixa { ateAndar = 80, minerios = new[]
            {
                M("Ouro_Espiritual", new[] { R("Fundo/Minerio_Ouro") }, ouro, 50, true, ouroLuz),
                M("Jade_Qi", new[] { R("Fundo/Minerio_Jade_Qi") }, blocoJade, 35, true, verde),
                Gema(3),
            } },
            new TabelaMinerios.Faixa { ateAndar = 100, minerios = new[]
            {
                M("Meteorito_Celeste", new[] { rochaMeteoro }, meteoro, 50, true, ciano),
                M("Cristal_Relampago", new[] { R("Fundo/Minerio_Relampago") }, cristalRoxo, 35, true, azul),
                Gema(4),
            } },
        };
        EditorUtility.SetDirty(tabela);

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        Debug.Log("[Minérios] 5 faixas de 20 andares montadas em Resources/TabelaMinerios.");
    }

    // ------------------------------------------------------------------
    // Materiais dos bichos (vendáveis na loja). Chamado pelo Criar Inimigos.
    // ------------------------------------------------------------------

    private static Dictionary<string, ItemData> MateriaisDosBichos()
    {
        if (!AssetDatabase.IsValidFolder(PastaItensMina)) AssetDatabase.CreateFolder("Assets/Items", "Masmorra");
        return new Dictionary<string, ItemData>
        {
            { "Javali", ItemMaterial("Presa_Javali", "presa_javali", "Presa de Javali", IconePresa()) },
            { "Morcego", ItemMaterial("Asa_Morcego", "asa_morcego", "Asa de Morcego de Jade", IconeAsa()) },
            { "Pangolim", ItemMaterial("Escama_Bronze", "escama_bronze", "Escama de Bronze", IconeEscama()) },
            { "Lobo", ItemMaterial("Pelo_Nevoa", "pelo_nevoa", "Pelo da Névoa", IconePelo()) },
            { "Escorpiao", ItemMaterial("Ferrao_Jade", "ferrao_jade", "Ferrão de Jade", IconeFerrao()) },
            { "Lebre", ItemMaterial("Pele_Lebre", "pele_lebre", "Pele de Lebre", IconePele()) },
            { "Cervo", ItemMaterial("Chifre_Cervo", "chifre_cervo", "Chifre de Cervo", IconeChifre()) },
            { "Golem", ItemMaterial("Coracao_Jade", "coracao_jade", "Coração de Jade", IconeCoracaoJade()) },
            { "Lesma", ItemMaterial("Muco_Cristal", "muco_cristal", "Muco de Cristal", IconeMucoCristal()) },
            { "Tigre", ItemMaterial("Garra_Tigre", "garra_tigre", "Garra do Tigre Branco", IconeGarraTigre()) },
            { "LouvaDeus", ItemMaterial("Foice_Louva", "foice_louva", "Foice de Louva-a-deus", IconeFoiceLouva()) },
            { "Vespa", ItemMaterial("Asa_Vespa", "asa_vespa", "Asa de Vespa Esmeralda", IconeAsaVespa()) },
            { "Tartaruga", ItemMaterial("Placa_Casco", "placa_casco", "Placa do Casco Negro", IconePlacaCasco()) },
            { "Salamandra", ItemMaterial("Escama_Salamandra", "escama_salamandra", "Escama de Salamandra", IconeEscamaSalamandra()) },
            { "RatoBrasa", ItemMaterial("Cauda_Brasa", "cauda_brasa", "Cauda de Brasa", IconeCaudaBrasa()) },
            { "Taotie", ItemMaterial("Chifre_Taotie", "chifre_taotie", "Chifre do Taotie", IconeChifreTaotie()) },
            { "Caranguejo", ItemMaterial("Pinca_Obsidiana", "pinca_obsidiana", "Pinça de Obsidiana", IconePincaObsidiana()) },
            { "EspiritoChama", ItemMaterial("Centelha_Chama", "centelha_chama", "Centelha de Chama", IconeCentelhaChama()) },
            { "PassaroVermelhao", ItemMaterial("Pena_Vermelhao", "pena_vermelhao", "Pena do Vermelhão", IconePenaVermelhao()) },
            { "Sapo", ItemMaterial("Pele_Sapo", "pele_sapo", "Pele de Sapo Venenoso", IconePeleSapo()) },
            { "Aranha", ItemMaterial("Seda_Pantano", "seda_pantano", "Seda do Pântano", IconeSedaPantano()) },
            { "Centopeia", ItemMaterial("Mandibula_Centopeia", "mandibula_centopeia", "Mandíbula de Centopeia", IconeMandibulaCentopeia()) },
            { "Afogado", ItemMaterial("Alga_Afogado", "alga_afogado", "Alga do Afogado", IconeAlgaAfogado()) },
            { "FogoFatuo", ItemMaterial("Essencia_Fatuo", "essencia_fatuo", "Essência de Fogo-fátuo", IconeEssenciaFatuo()) },
            { "Serpente", ItemMaterial("Presa_Serpente", "presa_serpente", "Presa da Serpente de Nove Cabeças", IconePresaSerpente()) },
            { "Raposa", ItemMaterial("Cauda_Raposa", "cauda_raposa", "Cauda da Raposa Ilusória", IconeCaudaRaposa()) },
            { "Pardal", ItemMaterial("Pena_Trovao", "pena_trovao", "Pena do Trovão", IconePenaTrovao()) },
            { "Qilin", ItemMaterial("Chifre_Qilin", "chifre_qilin", "Chifre do Qilin", IconeChifreQilin()) },
            { "Grou", ItemMaterial("Pena_Grou", "pena_grou", "Pena do Grou Celeste", IconePenaGrou()) },
            { "Jiangshi", ItemMaterial("Talisma_Jiangshi", "talisma_jiangshi", "Talismã Rasgado", IconeTalismaRasgado()) },
            { "Dragao", ItemMaterial("Escama_Dragao", "escama_dragao", "Escama do Dragão Azul", IconeEscamaDragao()) },
        };
    }

    private static ItemData ItemMaterial(string arquivo, string id, string nome, Tela icone)
    {
        Sprite s = SalvarEm(PastaIconesMina, arquivo, icone, 0.5f, 0.5f);
        string caminho = $"{PastaItensMina}/{arquivo}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(caminho);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, caminho);
        }
        item.id = id;
        item.itemName = nome;
        item.icon = s;
        item.isStackable = true;
        item.maxStack = 99;
        EditorUtility.SetDirty(item);
        return item;
    }

    // Item de minério + o prefab que cai da rocha (cópia do Seixo de Jade).
    private static GameObject DropMina(string arquivo, string id, string nome, Sprite icone)
    {
        string caminhoItem = $"{PastaItensMina}/{arquivo}.asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(caminhoItem);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            AssetDatabase.CreateAsset(item, caminhoItem);
        }
        item.id = id;
        item.itemName = nome;
        item.icon = icone;
        item.isStackable = true;
        item.maxStack = 99;
        EditorUtility.SetDirty(item);

        string caminho = $"{PastaDrops}/{arquivo}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(caminho) == null) AssetDatabase.CopyAsset(ModeloDrop, caminho);
        GameObject raiz = PrefabUtility.LoadPrefabContents(caminho);
        raiz.name = arquivo;
        SpriteRenderer sr = raiz.GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.sprite = icone;
        CollectibleItem coletavel = raiz.GetComponentInChildren<CollectibleItem>();
        if (coletavel != null) coletavel.Configurar(item, 1);
        PrefabUtility.SaveAsPrefabAsset(raiz, caminho);
        PrefabUtility.UnloadPrefabContents(raiz);
        return AssetDatabase.LoadAssetAtPath<GameObject>(caminho);
    }

    private static Sprite SalvarEm(string pasta, string nome, Tela t, float pivoX, float pivoY)
    {
        string png = $"{pasta}/{nome}.png";
        var tex = new Texture2D(t.L, t.A, TextureFormat.RGBA32, false);
        tex.SetPixels32(t.Px);
        tex.Apply();
        if (!ArteItens.Nova(png)) File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(png);

        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PPU;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        var config = new TextureImporterSettings();
        imp.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.Custom;
        config.spritePivot = new Vector2(pivoX, pivoY);
        imp.SetTextureSettings(config);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(png);
    }

    // ------------------------------------------------------------------
    // Blocos de rocha (32x32)
    // ------------------------------------------------------------------

    // Rocha de caverna em 3/4: bloco largo com topo claro e face de baixo escura.
    private static void Rocha(Tela t, Color32 claro, Color32 medio, Color32 escuro)
    {
        t.Volume(16f, 11f, 14f, 9.5f, claro, medio, escuro);
        t.Volume(10.5f, 16f, 8.5f, 8.5f, claro, medio, escuro);
        t.Volume(21.5f, 15.5f, 8f, 8f, claro, medio, escuro);
        t.Volume(15.5f, 20f, 6.5f, 5.5f, claro, medio, escuro);
        t.Linha(8, 8, 12, 13, escuro);
        t.Linha(21, 7, 24, 12, escuro);
        t.Linha(14, 18, 17, 22, escuro);
    }

    // Grupo de cristais: face esquerda clara, direita escura, aresta brilhando.
    private static void Cristal(Tela t, float x, float baseY, float alto, float largo, Color32 claro, Color32 medio, Color32 escuro)
    {
        Vector2 topo = V(x, baseY + alto), esq = V(x - largo, baseY + alto * 0.3f), dir = V(x + largo, baseY + alto * 0.3f), fundo = V(x, baseY);
        t.Triangulo(topo, esq, fundo, claro);
        t.Triangulo(topo, dir, fundo, escuro);
        t.Triangulo(V(x, baseY + alto * 0.85f), V(x + largo * 0.5f, baseY + alto * 0.35f), fundo, medio);
        t.Linha(Mathf.RoundToInt(x), Mathf.RoundToInt(baseY + 1), Mathf.RoundToInt(x), Mathf.RoundToInt(baseY + alto - 1), claro);
    }

    private static Tela RochaGema(int grau)
    {
        var t = new Tela(32, 32);
        Rocha(t, C(132, 124, 116), C(98, 92, 86), C(64, 58, 54));
        Color32[] c = CoresGema[grau];
        int extra = grau;   // gemas mais altas têm cristais maiores
        Cristal(t, 8.5f, 12f, 9f + extra * 0.5f, 3f, c[0], c[1], c[2]);
        Cristal(t, 23f, 11f, 8f + extra * 0.5f, 2.8f, c[0], c[1], c[2]);
        Cristal(t, 15.5f, 14f, 12f + extra * 0.6f, 3.8f, c[0], c[1], c[2]);
        t.Contorno(C(22, 18, 24));
        // Brilhos (fora do contorno, pequenos).
        t.P(17, 25, C(255, 255, 255)); t.P(9, 20, C(255, 255, 255));
        if (grau >= 3) { t.P(25, 20, c[0]); t.P(5, 16, c[0]); }
        t.Sombra(16f, 2f, 13f, 2f);
        return t;
    }

    private static Tela RochaPrata()
    {
        var t = new Tela(32, 32);
        Rocha(t, C(112, 118, 136), C(80, 86, 104), C(50, 54, 70));
        Color32 prata = C(226, 232, 244), prataMedia = C(168, 178, 200);
        // Veios de prata e pepitas.
        t.Linha(6, 12, 13, 17, prataMedia); t.Linha(13, 17, 19, 15, prataMedia); t.Linha(19, 15, 26, 18, prataMedia);
        t.Linha(7, 12, 13, 16, prata); t.Linha(15, 20, 18, 23, prataMedia);
        t.Volume(12f, 18.5f, 2.4f, 2f, prata, prataMedia, C(110, 118, 140));
        t.Volume(22f, 16f, 2f, 1.8f, prata, prataMedia, C(110, 118, 140));
        // Meia-lua de brilho (prata "lunar").
        t.P(17, 21, prata); t.P(18, 21, prata); t.P(19, 20, prata); t.P(19, 19, prata); t.P(18, 18, prata);
        t.Contorno(C(24, 24, 36));
        t.Sombra(16f, 2f, 13f, 2f);
        return t;
    }

    private static Tela RochaMeteorito()
    {
        var t = new Tela(32, 32);
        Rocha(t, C(74, 64, 86), C(50, 42, 62), C(30, 24, 40));
        Color32 brasa = C(140, 240, 255), brasaEscura = C(60, 150, 210);
        // Rachaduras brilhando e pontos de estrela.
        t.Linha(7, 11, 12, 15, brasaEscura); t.Linha(12, 15, 16, 13, brasa); t.Linha(16, 13, 21, 17, brasaEscura);
        t.Linha(21, 17, 25, 14, brasa); t.Linha(13, 19, 15, 22, brasa);
        foreach (var (x, y) in new[] { (9, 18), (19, 20), (24, 11), (6, 14), (17, 9) }) t.P(x, y, C(220, 250, 255));
        t.Contorno(C(16, 12, 24));
        t.Sombra(16f, 2f, 13f, 2f);
        return t;
    }

    // ------------------------------------------------------------------
    // Ícones 16x16
    // ------------------------------------------------------------------

    private static Tela IconeGema(int grau)
    {
        var t = new Tela(16, 16);
        Color32[] c = CoresGema[grau];
        // Gema lapidada: coroa em cima, pavilhão em ponta embaixo.
        t.Triangulo(V(2, 10), V(14, 10), V(8, 1.5f), c[1]);
        t.Triangulo(V(2, 10), V(8, 10), V(8, 1.5f), c[0]);
        t.Ret(4, 10, 11, 13, c[1]);
        t.Ret(4, 10, 6, 13, c[0]);
        t.Ret(10, 10, 11, 13, c[2]);
        t.Triangulo(V(2, 10.5f), V(4.5f, 13.5f), V(4.5f, 10.5f), c[0]);
        t.Triangulo(V(14, 10.5f), V(11.5f, 13.5f), V(11.5f, 10.5f), c[2]);
        t.Linha(8, 3, 8, 9, c[2]);
        t.P(5, 12, C(255, 255, 255)); t.P(6, 12, C(255, 255, 255));
        t.Contorno(Escurecer(c[2], 0.45f));
        return t;
    }

    private static Tela IconePepita(Color32 claro, Color32 medio, Color32 escuro, Color32 contorno)
    {
        var t = new Tela(16, 16);
        t.Volume(8f, 7f, 5.5f, 4.2f, claro, medio, escuro);
        t.Volume(5.5f, 9f, 3f, 2.6f, claro, medio, escuro);
        t.Volume(10.5f, 9.5f, 2.8f, 2.4f, claro, medio, escuro);
        t.P(5, 10, C(255, 255, 255));
        t.Contorno(contorno);
        return t;
    }

    private static Tela IconeFerro()
    {
        var t = IconePepita(C(130, 140, 170), C(84, 92, 120), C(50, 56, 80), C(18, 20, 32));
        t.P(7, 7, C(170, 210, 255)); t.P(10, 9, C(170, 210, 255)); t.P(6, 5, C(120, 170, 255));
        return t;
    }

    private static Tela IconePrata()
    {
        var t = IconePepita(C(240, 244, 252), C(186, 194, 214), C(120, 128, 152), C(36, 38, 56));
        t.P(9, 8, C(255, 255, 255)); t.P(10, 7, C(255, 255, 255)); t.P(10, 6, C(255, 255, 255));
        return t;
    }

    private static Tela IconeOuro() => IconePepita(C(255, 236, 150), C(236, 186, 70), C(160, 110, 30), C(60, 36, 10));

    private static Tela IconeMeteorito()
    {
        var t = IconePepita(C(96, 84, 112), C(62, 52, 78), C(36, 30, 48), C(14, 10, 20));
        t.Linha(4, 7, 8, 9, C(140, 240, 255)); t.Linha(8, 9, 11, 7, C(80, 180, 230));
        t.P(10, 10, C(220, 250, 255));
        return t;
    }

    private static Tela IconeRubi()
    {
        var t = new Tela(16, 16);
        t.Volume(8f, 6f, 6f, 3.5f, C(140, 220, 170), C(80, 170, 120), C(40, 110, 76));   // base de jade
        t.Triangulo(V(4, 7), V(12, 7), V(8, 14), C(220, 60, 70));
        t.Triangulo(V(4, 7), V(8, 7), V(8, 14), C(255, 130, 130));
        t.P(7, 11, C(255, 230, 230));
        t.Contorno(C(50, 16, 20));
        return t;
    }

    private static Tela IconePresa()
    {
        var t = new Tela(16, 16);
        for (int i = 0; i < 10; i++)
        {
            float a = i / 9f;
            float x = 3f + a * 9f, y = 3f + Mathf.Sin(a * Mathf.PI * 0.8f) * 8f;
            float r = Mathf.Lerp(2f, 0.9f, a);
            t.Volume(x, y, r, r, C(250, 244, 222), C(222, 210, 180), C(170, 152, 120));
        }
        t.Volume(12.5f, 7.5f, 1.4f, 1.4f, C(180, 184, 196), C(120, 124, 140), C(80, 82, 96));   // ponta de ferro
        t.P(12, 8, C(220, 60, 50));
        t.Contorno(C(60, 46, 34));
        return t;
    }

    private static Tela IconeAsa()
    {
        var t = new Tela(16, 16);
        t.Triangulo(V(2, 13), V(14, 11), V(9, 3), C(90, 190, 140, 255));
        t.Triangulo(V(2, 13), V(9, 3), V(5, 4), C(150, 230, 180, 255));
        t.Linha(2, 13, 9, 3, C(36, 84, 64)); t.Linha(2, 13, 14, 11, C(36, 84, 64)); t.Linha(6, 10, 10, 5, C(60, 120, 90));
        t.Contorno(C(20, 50, 38));
        return t;
    }

    private static Tela IconeEscama()
    {
        var t = new Tela(16, 16);
        t.Volume(8f, 8f, 6f, 6f, C(248, 210, 130), C(216, 162, 82), C(140, 92, 36));
        t.Triangulo(V(2, 8), V(14, 8), V(8, 1.5f), C(160, 106, 46));
        t.Linha(8, 3, 8, 13, C(255, 150, 60));   // runa
        t.Linha(5, 9, 11, 9, C(255, 150, 60));
        t.Contorno(C(60, 34, 10));
        return t;
    }

    private static Tela IconePelo()
    {
        var t = new Tela(16, 16);
        t.Volume(8f, 7f, 6f, 4f, C(214, 220, 234), C(156, 166, 190), C(100, 108, 136));
        for (int x = 3; x <= 13; x += 2) t.P(x, 11 + (x % 4 == 1 ? 1 : 0), C(214, 220, 234));
        for (int x = 4; x <= 12; x += 3) t.P(x, 3, C(100, 108, 136));
        t.Linha(5, 8, 11, 6, C(98, 104, 130));
        t.Contorno(C(36, 40, 60));
        t.P(2, 6, C(190, 220, 240, 140)); t.P(14, 9, C(190, 220, 240, 140));   // névoa
        return t;
    }

    private static Tela IconeFerrao()
    {
        var t = new Tela(16, 16);
        t.Volume(5f, 10f, 3.6f, 3.2f, C(255, 244, 190), C(236, 200, 92), C(170, 130, 50));
        t.Triangulo(V(4, 8), V(8, 11), V(14, 2), C(236, 200, 92));
        t.Triangulo(V(4, 8), V(6, 9.5f), V(14, 2), C(255, 244, 190));
        t.Volume(3.5f, 12.5f, 1.8f, 1.6f, C(150, 236, 188), C(64, 176, 124), C(26, 104, 74));   // pedaço de jade
        t.Contorno(C(60, 40, 12));
        return t;
    }

    private static Tela IconePele()
    {
        var t = new Tela(16, 16);
        t.Ret(3, 4, 12, 11, C(186, 148, 104));
        t.Ret(3, 4, 4, 11, C(214, 178, 132));
        t.Ret(11, 4, 12, 11, C(146, 110, 74));
        t.Ret(3, 4, 12, 5, C(146, 110, 74));
        t.Ret(4, 12, 6, 13, C(186, 148, 104)); t.Ret(9, 12, 11, 13, C(186, 148, 104));   // patinhas
        t.Ret(5, 7, 10, 8, C(236, 222, 196));   // barriga clara
        t.Contorno(C(58, 38, 28));
        return t;
    }

    private static Tela IconeChifre()
    {
        var t = new Tela(16, 16);
        Color32 claro = C(236, 214, 170), medio = C(214, 192, 150), escuro = C(150, 126, 92);
        t.Linha(4, 2, 8, 9, medio); t.Linha(5, 2, 9, 9, claro);
        t.Linha(8, 9, 12, 14, medio); t.Linha(9, 9, 13, 14, escuro);
        t.Linha(7, 7, 3, 10, medio); t.Linha(9, 11, 13, 9, medio); t.Linha(10, 12, 7, 14, escuro);
        t.Contorno(C(70, 52, 32));
        return t;
    }

    private static Color32 Escurecer(Color32 c, float k) => new Color32((byte)(c.r * k), (byte)(c.g * k), (byte)(c.b * k), 255);
}
#endif
