#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Itens dos minérios rasos, que antes soltavam só pedra comum:
//  - Carvão (Minerio_Carvao e Minerio_Carvao_Verde);
//  - Minério de Cobre Azul (Minerio_Veio_Azul).
// Desenha os ícones (16x16), cria os ItemData em Assets/Items/Masmorra e os
// prefabs de drop em Assets/Resources/Drops (cópias do Seixo_Jade com outro
// item e desenho). O GerenciadorMasmorra carrega os drops por nome.
// Menu: Ferramentas/Masmorra/Criar Drops de Minério.
public static class ArteDrops
{
    private const string PastaIcones = "Assets/Tiles/Art/Mina Xianxia/Drops";
    private const string PastaItens = "Assets/Items/Masmorra";
    private const string PastaPrefabs = "Assets/Resources/Drops";
    private const string Modelo = "Assets/Sprites/Drops/Prefab/Masmorra/Seixo_Jade.prefab";

    private static Color32 C(int r, int g, int b, int a = 255) => new Color32((byte)r, (byte)g, (byte)b, (byte)a);

    [MenuItem("Ferramentas/Masmorra/Criar Drops de Minério")]
    public static void Criar()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources/Drops")) AssetDatabase.CreateFolder("Assets/Resources", "Drops");

        Sprite carvao = SalvarIcone("Carvao", Carvao());
        Sprite cobre = SalvarIcone("Cobre_Azul", CobreAzul());

        ItemData itemCarvao = Item("Carvao", "carvao", "Carvão", carvao);
        ItemData itemCobre = Item("Cobre_Azul", "cobre_azul", "Minério de Cobre Azul", cobre);

        Drop("Carvao", itemCarvao, carvao);
        Drop("Cobre_Azul", itemCobre, cobre);

        AssetDatabase.SaveAssets();
        ConstruirRegistroItens.Construir();
        Debug.Log("[Drops] Carvão e Minério de Cobre Azul criados.");
    }

    // Pedaços de carvão: blocos escuros com faces mais claras e brilho azulado.
    private static Color32[] Carvao()
    {
        string[] g =
        {
            "................",
            "................",
            "................",
            "......OOO.......",
            ".....OlmmO......",
            "....OlmmdmOO....",
            "...OlmmddOlmO...",
            "...OmmddOlmmdO..",
            "..OOmdddOmmddO..",
            ".OlmOdddOmddddO.",
            ".OmmdOOOOdddddO.",
            ".OmddddO.OOdddO.",
            "..OOddO....OOO..",
            "....OO..........",
            "................",
            "................",
        };
        return Grade(g, c => c switch
        {
            'O' => C(14, 12, 16),
            'l' => C(96, 104, 124),
            'm' => C(58, 60, 72),
            'd' => C(32, 32, 40),
            _ => C(0, 0, 0, 0),
        });
    }

    // Pedra cinza com cristais de cobre azul (azurita) saindo.
    private static Color32[] CobreAzul()
    {
        string[] g =
        {
            "................",
            "................",
            "........O.......",
            ".......OaO..O...",
            "......OabO.OaO..",
            "...O..OabOOabO..",
            "..OaO.OabbOabO..",
            "..OabOOOOOOOO...",
            ".OOOOlllmmmmO...",
            ".OlllmmmmmdmmO..",
            "OllmmmammmdddO..",
            "OlmmmdabmdddddO.",
            "OmmmddddddddddO.",
            ".OOdddddddddOO..",
            "...OOOOOOOOO....",
            "................",
        };
        return Grade(g, c => c switch
        {
            'O' => C(24, 20, 26),
            'a' => C(120, 190, 255),
            'b' => C(50, 110, 200),
            'l' => C(150, 146, 140),
            'm' => C(110, 106, 102),
            'd' => C(72, 68, 66),
            _ => C(0, 0, 0, 0),
        });
    }

    private static Color32[] Grade(string[] g, System.Func<char, Color32> cor)
    {
        var px = new Color32[16 * 16];
        for (int y = 0; y < 16; y++)
            for (int x = 0; x < 16; x++)
                px[y * 16 + x] = cor(g[15 - y][x]);
        return px;
    }

    private static Sprite SalvarIcone(string nome, Color32[] px)
    {
        string png = $"{PastaIcones}/{nome}.png";
        var tex = new Texture2D(16, 16, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        if (!ArteItens.Nova(png)) File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(png);

        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 16;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(png);
    }

    private static ItemData Item(string arquivo, string id, string nome, Sprite icone)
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

    private static void Drop(string nome, ItemData item, Sprite sprite)
    {
        string caminho = $"{PastaPrefabs}/{nome}.prefab";
        if (AssetDatabase.LoadAssetAtPath<GameObject>(caminho) == null)
        {
            AssetDatabase.CopyAsset(Modelo, caminho);
        }

        GameObject raiz = PrefabUtility.LoadPrefabContents(caminho);
        raiz.name = nome;
        SpriteRenderer sr = raiz.GetComponentInChildren<SpriteRenderer>();
        if (sr != null) sr.sprite = sprite;
        CollectibleItem coletavel = raiz.GetComponentInChildren<CollectibleItem>();
        if (coletavel != null) coletavel.Configurar(item, 1);
        PrefabUtility.SaveAsPrefabAsset(raiz, caminho);
        PrefabUtility.UnloadPrefabContents(raiz);
    }
}
#endif
