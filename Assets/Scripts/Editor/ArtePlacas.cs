#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

// Prefab do quadro de avisos da praça. O desenho vem de Docs/Props/quadro_avisos.js
// (node Docs/Props/quadro_avisos.js --assets); aqui só importa e monta a colisão.
public static class ArtePlacas
{
    public const string Quadro = ArteNaturezaChinesa.PastaPrefab + "/Quadro_Avisos.prefab";
    private const string Desenho = "Assets/Tiles/Art/Props/Chines_Quadro_Avisos.png";

    internal static void CriarQuadro()
    {
        AssetDatabase.ImportAsset(Desenho, ImportAssetOptions.ForceUpdate);
        var importador = (TextureImporter)AssetImporter.GetAtPath(Desenho);
        importador.textureType = TextureImporterType.Sprite;
        importador.spriteImportMode = SpriteImportMode.Single;
        importador.spritePixelsPerUnit = 16;
        importador.filterMode = FilterMode.Point;
        importador.textureCompression = TextureImporterCompression.Uncompressed;
        importador.mipmapEnabled = false;
        var config = new TextureImporterSettings();
        importador.ReadTextureSettings(config);
        config.spriteAlignment = (int)SpriteAlignment.BottomCenter;
        config.spriteMeshType = SpriteMeshType.FullRect;
        importador.SetTextureSettings(config);
        importador.SaveAndReimport();

        var go = new GameObject(Path.GetFileNameWithoutExtension(Quadro));
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Desenho);
        sr.sortingOrder = 5;
        Material material = GeradorVilaPrincipal.BuscarMaterialSprites();
        if (material != null) sr.sharedMaterial = material;
        var caixa = go.AddComponent<BoxCollider2D>();
        caixa.size = new Vector2(3.1f, 0.7f);
        caixa.offset = new Vector2(0f, 0.5f);
        PrefabUtility.SaveAsPrefabAsset(go, Quadro);
        Object.DestroyImmediate(go);
    }
}
#endif
