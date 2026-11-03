#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Árvores balançando ao vento: a partir do desenho de cada árvore chinesa,
// gera 6 quadros em que a copa desliza de 0 a 2 px para o lado (mais no
// topo, nada no tronco) e põe um AnimacaoSprite no prefab. Como as cenas usam
// os prefabs, todas as árvores da vila e da fazenda passam a balançar.
// Menu: Ferramentas/Casas Chinesas/Animar Árvores.
public static class ArteBalancoArvores
{
    private static readonly string[] Arvores = { "Pinheiro", "Pinheiro_Jovem", "Ameixeira", "Bambuzal" };
    private const string PastaArte = "Assets/Tiles/Art/Natureza Chinesa";
    private const string PastaQuadros = PastaArte + "/Balanco";

    // Deslocamento do topo da copa em cada quadro (o vento sopra mais para um lado).
    private static readonly int[] Ondas = { 0, 1, 2, 1, 0, -1 };

    [MenuItem("Ferramentas/Casas Chinesas/Animar Árvores")]
    public static void Animar()
    {
        if (!AssetDatabase.IsValidFolder(PastaQuadros)) AssetDatabase.CreateFolder(PastaArte, "Balanco");

        foreach (string nome in Arvores)
        {
            string prefab = $"Assets/Prefab/Chines/{nome}.prefab";
            string png = $"{PastaArte}/{nome}.png";
            if (!File.Exists(png) || AssetDatabase.LoadAssetAtPath<GameObject>(prefab) == null) continue;

            var original = new Texture2D(2, 2);
            original.LoadImage(File.ReadAllBytes(png));
            var impOriginal = (TextureImporter)AssetImporter.GetAtPath(png);
            var config = new TextureImporterSettings();
            impOriginal.ReadTextureSettings(config);

            var quadros = new Sprite[Ondas.Length];
            for (int i = 0; i < Ondas.Length; i++)
            {
                quadros[i] = SalvarQuadro($"{PastaQuadros}/{nome}_{i}.png", Balancar(original, Ondas[i]),
                    original.width, original.height, impOriginal.spritePixelsPerUnit, config);
            }
            Object.DestroyImmediate(original);

            GameObject raiz = PrefabUtility.LoadPrefabContents(prefab);
            SpriteRenderer sr = raiz.GetComponentInChildren<SpriteRenderer>();
            if (sr != null)
            {
                AnimacaoSprite anim = sr.GetComponent<AnimacaoSprite>();
                if (anim == null) anim = sr.gameObject.AddComponent<AnimacaoSprite>();
                anim.Configurar(quadros, nome == "Bambuzal" ? 4f : 2.5f);
            }
            PrefabUtility.SaveAsPrefabAsset(raiz, prefab);
            PrefabUtility.UnloadPrefabContents(raiz);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Árvores] Pinheiros, ameixeira e bambuzal balançando.");
    }

    // Copia o desenho deslocando cada linha da copa: 0 px no tronco (terço de
    // baixo do desenho) até "topo" px na ponta, numa curva suave.
    private static Color32[] Balancar(Texture2D tex, int topo)
    {
        int l = tex.width, a = tex.height;
        Color32[] origem = tex.GetPixels32();
        var saida = new Color32[origem.Length];
        if (topo == 0)
        {
            System.Array.Copy(origem, saida, origem.Length);
            return saida;
        }

        int minY = a, maxY = -1;
        for (int y = 0; y < a; y++)
            for (int x = 0; x < l; x++)
                if (origem[y * l + x].a > 10) { minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y); }
        if (maxY < 0) return origem;

        float baseCopa = minY + (maxY - minY) * 0.35f;
        for (int y = 0; y < a; y++)
        {
            float k = Mathf.Clamp01((y - baseCopa) / Mathf.Max(1f, maxY - baseCopa));
            int desloc = Mathf.RoundToInt(topo * k * k);
            for (int x = 0; x < l; x++)
            {
                int xo = x - desloc;
                saida[y * l + x] = xo >= 0 && xo < l ? origem[y * l + xo] : new Color32(0, 0, 0, 0);
            }
        }
        return saida;
    }

    // Salva o quadro com as mesmas configurações do desenho original (mesmo
    // pivô e pixels por unidade), para trocar de quadro sem a árvore pular.
    private static Sprite SalvarQuadro(string png, Color32[] px, int largura, int altura, float ppu, TextureImporterSettings configOriginal)
    {
        var tex = new Texture2D(largura, altura, TextureFormat.RGBA32, false);
        tex.SetPixels32(px);
        tex.Apply();
        File.WriteAllBytes(png, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(png);

        var imp = (TextureImporter)AssetImporter.GetAtPath(png);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        var config = new TextureImporterSettings();
        imp.ReadTextureSettings(config);
        config.spriteAlignment = configOriginal.spriteAlignment;
        config.spritePivot = configOriginal.spritePivot;
        config.spriteMeshType = configOriginal.spriteMeshType;
        imp.SetTextureSettings(config);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(png);
    }
}
#endif
