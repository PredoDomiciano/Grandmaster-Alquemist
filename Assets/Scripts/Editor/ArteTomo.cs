#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Desenha o ícone do Tomo de Cultivo Simples (livro chinês costurado: capa
// índigo, etiqueta com escrita e selo vermelho, páginas aparecendo do lado e
// embaixo, em 3/4) e cria o item em Assets/Resources/Itens.
public static class ArteTomo
{
    private const string PastaIcone = "Assets/Sprites/Itens";
    private const string PastaItem = "Assets/Resources/Itens";

    private static readonly string[] Grade =
    {
        "................",
        ".OOOOOOOOOOOO...",
        ".OHHHHHHHHHHdO..",
        ".OTbBBBBBBBBdPO.",
        ".ObbBWWWWBBBdPO.",
        ".OTbBWkkWBBBdPO.",
        ".ObbBWWWWBBBdPO.",
        ".OTbBWkkWBBBdPO.",
        ".ObbBWWWWBBBdPO.",
        ".OTbBWRRWBBBdPO.",
        ".ObbBWRRWBBBdPO.",
        ".OTbBWWWWBBBdPO.",
        ".OdddddddddddPO.",
        ".OOOOOOOOOOOOpO.",
        "..OPPPPPPPPPPpO.",
        "..OOOOOOOOOOOOO.",
    };

    private static readonly Dictionary<char, Color32> Paleta = new Dictionary<char, Color32>
    {
        { 'O', new Color32(42, 26, 30, 255) },    // contorno
        { 'H', new Color32(90, 125, 184, 255) },  // luz na borda de cima
        { 'B', new Color32(52, 80, 138, 255) },   // capa
        { 'b', new Color32(42, 64, 112, 255) },   // lombada
        { 'd', new Color32(30, 46, 82, 255) },    // sombra da capa
        { 'T', new Color32(224, 207, 154, 255) }, // linha da costura
        { 'W', new Color32(240, 230, 204, 255) }, // etiqueta
        { 'k', new Color32(58, 42, 36, 255) },    // escrita
        { 'R', new Color32(184, 56, 42, 255) },   // selo
        { 'P', new Color32(232, 220, 190, 255) }, // páginas
        { 'p', new Color32(182, 166, 132, 255) }, // páginas na sombra
    };

    [MenuItem("Ferramentas/Itens/Criar Tomo de Cultivo")]
    public static void Criar()
    {
        Sprite icone = SalvarIcone();

        if (!AssetDatabase.IsValidFolder(PastaItem)) AssetDatabase.CreateFolder("Assets/Resources", "Itens");
        string caminho = $"{PastaItem}/Tomo de Cultivo Simples.asset";
        var tomo = AssetDatabase.LoadAssetAtPath<ItemTomo>(caminho);
        if (tomo == null)
        {
            tomo = ScriptableObject.CreateInstance<ItemTomo>();
            AssetDatabase.CreateAsset(tomo, caminho);
        }
        tomo.id = "tomo_cultivo_simples";
        tomo.itemName = "Tomo de Cultivo Simples";
        tomo.icon = icone;
        tomo.isStackable = false;
        tomo.maxStack = 1;
        EditorUtility.SetDirty(tomo);
        AssetDatabase.SaveAssets();

        // O save acha os itens pelo registro.
        ConstruirRegistroItens.Construir();
        Debug.Log("[Itens] Tomo de Cultivo Simples criado.");
    }

    private static Sprite SalvarIcone()
    {
        if (!AssetDatabase.IsValidFolder(PastaIcone)) AssetDatabase.CreateFolder("Assets/Sprites", "Itens");

        const int T = 16;
        var tex = new Texture2D(T, T, TextureFormat.RGBA32, false);
        for (int y = 0; y < T; y++)
        {
            for (int x = 0; x < T; x++)
            {
                char c = Grade[T - 1 - y][x];
                tex.SetPixel(x, y, Paleta.TryGetValue(c, out Color32 cor) ? cor : new Color32(0, 0, 0, 0));
            }
        }
        tex.Apply();

        string png = $"{PastaIcone}/Icone_Tomo_Cultivo.png";
        File.WriteAllBytes(png, tex.EncodeToPNG());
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
}
#endif
